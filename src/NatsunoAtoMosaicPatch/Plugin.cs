using System;
using System.Collections;
using System.IO;
using System.Reflection;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NatsunoAtoMosaicPatch;

[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
public sealed class Plugin : BasePlugin
{
    public const string PluginGuid = "xidrm.natsunoato.mosaicpatch";
    public const string PluginName = "NatsunoAto Mosaic Patch";
    public const string PluginVersion = "0.4.1";

    private Type? _driverType;
    private FieldInfo? _mosaicRenderersField;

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

            _mosaicRenderersField = _driverType.GetField(
                "mosaicRenderers",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

            if (_mosaicRenderersField == null)
            {
                Log.LogError("MosaicDisplayScaleDriver.mosaicRenderers field was not found.");
                return;
            }

            Log.LogInfo($"Resolved driver type '{_driverType.FullName}', field type '{_mosaicRenderersField.FieldType.FullName}'.");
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

    private void ApplyToLoadedObjects(string reason)
    {
        if (_driverType == null || _mosaicRenderersField == null)
            return;

        try
        {
            var drivers = Resources.FindObjectsOfTypeAll(_driverType);
            var driverCount = 0;
            var rendererCount = 0;
            var failedDrivers = 0;

            foreach (var driverObject in drivers)
            {
                if (driverObject == null)
                    continue;

                driverCount++;
                try
                {
                    var rendererArray = _mosaicRenderersField.GetValue(driverObject);
                    if (rendererArray == null)
                    {
                        Log.LogWarning($"Driver #{driverCount}: mosaicRenderers is null.");
                        continue;
                    }

                    if (rendererArray is not IEnumerable renderers)
                    {
                        Log.LogWarning($"Driver #{driverCount}: field value is not IEnumerable; runtime type='{rendererArray.GetType().FullName}'.");
                        continue;
                    }

                    var itemIndex = 0;
                    foreach (var rendererObject in renderers)
                    {
                        itemIndex++;
                        if (rendererObject == null)
                            continue;

                        try
                        {
                            if (rendererObject is Renderer renderer)
                            {
                                renderer.enabled = false;
                                rendererCount++;
                                Log.LogInfo($"Disabled mosaic renderer #{itemIndex} on driver #{driverCount}.");
                            }
                            else
                            {
                                Log.LogWarning($"Driver #{driverCount}, item #{itemIndex}: object is not a Unity Renderer; runtime type='{rendererObject.GetType().FullName}'.");
                            }
                        }
                        catch (Exception rendererEx)
                        {
                            Log.LogWarning($"Driver #{driverCount}, item #{itemIndex} failed: {rendererEx.GetType().Name}: {rendererEx.Message}");
                        }
                    }
                }
                catch (Exception driverEx)
                {
                    failedDrivers++;
                    Log.LogError($"Driver #{driverCount} failed: {driverEx}");
                }
            }

            Log.LogInfo($"Mosaic scan ({reason}): drivers={driverCount}, renderers disabled={rendererCount}, failed drivers={failedDrivers}.");
        }
        catch (Exception ex)
        {
            Log.LogError($"Mosaic scan failed ({reason}): {ex}");
        }
    }
}
