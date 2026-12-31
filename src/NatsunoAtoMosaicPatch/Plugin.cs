using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using Il2CppInterop.Runtime.InteropTypes;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NatsunoAtoMosaicPatch;

[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
public sealed class Plugin : BasePlugin
{
    public const string PluginGuid = "xidrm.natsunoato.mosaicpatch";
    public const string PluginName = "NatsunoAto Mosaic Patch";
    public const string PluginVersion = "0.4.2";

    private Type? _driverType;
    private PropertyInfo? _mosaicRenderersProperty;
    private MethodInfo? _tryCastGenericMethod;

    public override void Load()
    {
        Log.LogInfo($"{PluginName} {PluginVersion} loaded.");

        try
        {
            var interopPath = Path.Combine(Paths.BepInExRootPath, "interop", "Assembly-CSharp.dll");
            if (!File.Exists(interopPath))
            {
                Log.LogError($"Assembly-CSharp interop file not found: {interopPath}");
                return;
            }

            var assembly = Assembly.LoadFrom(interopPath);
            _driverType = assembly.GetType("MosaicDisplayScaleDriver", false);
            if (_driverType == null)
            {
                Log.LogError("MosaicDisplayScaleDriver type was not found.");
                return;
            }

            // Il2CppInterop exposes native IL2CPP fields as managed accessor properties.
            _mosaicRenderersProperty = _driverType.GetProperty(
                "mosaicRenderers",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

            if (_mosaicRenderersProperty == null)
            {
                var members = string.Join(", ", _driverType
                    .GetMembers(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                    .Where(m => m.Name.Contains("mosaic", StringComparison.OrdinalIgnoreCase))
                    .Select(m => $"{m.MemberType}:{m.Name}"));
                Log.LogError($"Generated mosaicRenderers property was not found. Related members: {members}");
                return;
            }

            _tryCastGenericMethod = typeof(Il2CppObjectBase)
                .GetMethods(BindingFlags.Instance | BindingFlags.Public)
                .FirstOrDefault(m => m.Name == "TryCast" &&
                                     m.IsGenericMethodDefinition &&
                                     m.GetGenericArguments().Length == 1 &&
                                     m.GetParameters().Length == 0);

            if (_tryCastGenericMethod == null)
            {
                Log.LogError("Il2CppObjectBase.TryCast<T>() was not found.");
                return;
            }

            Log.LogInfo($"Resolved driver '{_driverType.FullName}', generated property type '{_mosaicRenderersProperty.PropertyType.FullName}'.");
            SceneManager.sceneLoaded += OnSceneLoaded;
            ApplyToLoadedObjects("plugin-load");
        }
        catch (Exception ex)
        {
            Log.LogError($"Initialization failed: {ex}");
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        ApplyToLoadedObjects($"scene-loaded:{scene.name}");
    }

    private object? CastIl2CppObject(object candidate, Type targetType)
    {
        if (candidate is not Il2CppObjectBase il2CppObject || _tryCastGenericMethod == null)
            return null;

        try
        {
            return _tryCastGenericMethod.MakeGenericMethod(targetType).Invoke(il2CppObject, null);
        }
        catch (TargetInvocationException ex) when (ex.InnerException != null)
        {
            Log.LogWarning($"IL2CPP cast to '{targetType.FullName}' failed: {ex.InnerException.GetType().Name}: {ex.InnerException.Message}");
            return null;
        }
    }

    private void ApplyToLoadedObjects(string reason)
    {
        if (_driverType == null || _mosaicRenderersProperty == null)
            return;

        try
        {
            var drivers = Resources.FindObjectsOfTypeAll(_driverType);
            var foundDrivers = 0;
            var typedDrivers = 0;
            var rendererCount = 0;
            var failedDrivers = 0;

            foreach (var candidate in drivers)
            {
                if (candidate == null)
                    continue;

                foundDrivers++;
                var driver = CastIl2CppObject(candidate, _driverType);
                if (driver == null)
                {
                    Log.LogWarning($"Driver candidate #{foundDrivers} could not be wrapped as '{_driverType.FullName}'. Candidate CLR type='{candidate.GetType().FullName}'.");
                    continue;
                }

                typedDrivers++;
                try
                {
                    var rendererArray = _mosaicRenderersProperty.GetValue(driver);
                    if (rendererArray == null)
                    {
                        Log.LogWarning($"Driver #{typedDrivers}: mosaicRenderers returned null.");
                        continue;
                    }

                    if (rendererArray is not IEnumerable renderers)
                    {
                        Log.LogWarning($"Driver #{typedDrivers}: property value is not IEnumerable; runtime type='{rendererArray.GetType().FullName}'.");
                        continue;
                    }

                    var itemIndex = 0;
                    foreach (var item in renderers)
                    {
                        itemIndex++;
                        if (item == null)
                            continue;

                        var rendererObject = CastIl2CppObject(item, typeof(Renderer));
                        if (rendererObject is not Renderer renderer)
                        {
                            Log.LogWarning($"Driver #{typedDrivers}, renderer item #{itemIndex} could not be cast to UnityEngine.Renderer.");
                            continue;
                        }

                        try
                        {
                            if (renderer.enabled)
                            {
                                renderer.enabled = false;
                                rendererCount++;
                                Log.LogInfo($"Disabled mosaic renderer #{itemIndex} on driver #{typedDrivers}.");
                            }
                        }
                        catch (Exception rendererEx)
                        {
                            Log.LogWarning($"Driver #{typedDrivers}, renderer item #{itemIndex} failed: {rendererEx.GetType().Name}: {rendererEx.Message}");
                        }
                    }
                }
                catch (Exception driverEx)
                {
                    failedDrivers++;
                    Log.LogError($"Driver #{typedDrivers} property access failed: {driverEx}");
                }
            }

            Log.LogInfo($"Mosaic scan ({reason}): candidates={foundDrivers}, typed drivers={typedDrivers}, renderers disabled={rendererCount}, failed drivers={failedDrivers}.");
        }
        catch (Exception ex)
        {
            Log.LogError($"Mosaic scan failed ({reason}): {ex}");
        }
    }
}
