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
    public const string PluginVersion = "0.4.0";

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
            Log.LogInfo($"Loaded interop assembly: {assembly.FullName}");

            _driverType = assembly.GetType("MosaicDisplayScaleDriver", false);
            if (_driverType == null)
            {
                Log.LogError("MosaicDisplayScaleDriver was not found. No renderers were changed.");
                return;
            }

            _mosaicRenderersField = _driverType.GetField(
                "mosaicRenderers",
                BindingFlags.Instance | BindingFlags.NonPublic);

            if (_mosaicRenderersField == null)
            {
                Log.LogError("MosaicDisplayScaleDriver.mosaicRenderers field was not found. No renderers were changed.");
                return;
            }

            Log.LogInfo("Found MosaicDisplayScaleDriver.mosaicRenderers. Registering scene scan.");
            SceneManager.sceneLoaded += OnSceneLoaded;
            ApplyToLoadedObjects("plugin-load");
        }
        catch (Exception ex)
        {
            Log.LogError($"Failed to initialize targeted mosaic renderer patch: {ex}");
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

            foreach (var driverObject in drivers)
            {
                if (driverObject == null)
                    continue;

                driverCount++;
                var rendererArray = _mosaicRenderersField.GetValue(driverObject);
                if (rendererArray is not IEnumerable renderers)
                {
                    Log.LogWarning($"Mosaic driver '{driverObject.name}' has no enumerable renderer array.");
                    continue;
                }

                foreach (var rendererObject in renderers)
                {
                    if (rendererObject is not Renderer renderer)
                        continue;

                    if (renderer.enabled)
                    {
                        renderer.enabled = false;
                        rendererCount++;
                        Log.LogInfo($"Disabled mosaic renderer: '{renderer.name}' (driver='{driverObject.name}').");
                    }
                }
            }

            Log.LogInfo($"Targeted mosaic scan ({reason}): drivers={driverCount}, renderers disabled={rendererCount}.");
        }
        catch (Exception ex)
        {
            Log.LogError($"Targeted mosaic scan failed ({reason}): {ex}");
        }
    }
}
