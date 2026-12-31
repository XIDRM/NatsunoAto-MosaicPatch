using System;
using System.IO;
using System.Reflection;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NatsunoAtoMosaicPatch;

[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
public sealed class Plugin : BasePlugin
{
    public const string PluginGuid = "xidrm.natsunoato.mosaicpatch";
    public const string PluginName = "NatsunoAto Mosaic Patch";
    public const string PluginVersion = "0.5.0";

    private Type? _driverType;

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
                Log.LogWarning("MosaicDisplayScaleDriver type was not found; shader scan will still run.");
            else
                Log.LogInfo($"Resolved MosaicDisplayScaleDriver type: {_driverType.FullName}");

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
        var driverCount = 0;
        var nativeFieldMatches = 0;
        var driverRenderersDisabled = 0;
        var shaderMatches = 0;
        var shaderRenderersDisabled = 0;

        try
        {
            if (_driverType != null)
            {
                var drivers = Resources.FindObjectsOfTypeAll(_driverType);

                foreach (var candidate in drivers)
                {
                    if (candidate == null)
                        continue;

                    driverCount++;

                    try
                    {
                        // Read the native IL2CPP field directly. This avoids the generated
                        // managed property accessor that caused TargetException previously.
                        var nativeClass = candidate.ObjectClass;
                        var nativeField = IL2CPP.GetIl2CppField(nativeClass, "mosaicRenderers");

                        if (nativeField == IntPtr.Zero)
                        {
                            Log.LogWarning($"Driver #{driverCount}: native field mosaicRenderers was not found.");
                            continue;
                        }

                        var arrayPointer = IL2CPP.il2cpp_field_get_value_object(nativeField, candidate.Pointer);
                        if (arrayPointer == IntPtr.Zero)
                        {
                            Log.LogWarning($"Driver #{driverCount}: native mosaicRenderers array is null.");
                            continue;
                        }

                        var renderers = new Il2CppReferenceArray<Renderer>(arrayPointer);
                        nativeFieldMatches += renderers.Length;

                        Log.LogInfo($"Driver #{driverCount}: native mosaicRenderers array length={renderers.Length}.");

                        for (var i = 0; i < renderers.Length; i++)
                        {
                            try
                            {
                                var renderer = renderers[i];
                                if (renderer == null)
                                    continue;

                                if (DisableRenderer(renderer, $"driver#{driverCount}/item#{i}"))
                                    driverRenderersDisabled++;
                            }
                            catch (Exception rendererEx)
                            {
                                Log.LogWarning($"Driver #{driverCount}, item #{i}: {rendererEx.GetType().Name}: {rendererEx.Message}");
                            }
                        }
                    }
                    catch (Exception driverEx)
                    {
                        Log.LogError($"Native driver read #{driverCount} failed: {driverEx}");
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Log.LogError($"Driver discovery failed: {ex}");
        }

        // Independent fallback: identify renderers by the exact mosaic shader family.
        try
        {
            var allRenderers = Resources.FindObjectsOfTypeAll<Renderer>();
            var rendererTotal = allRenderers.Length;

            for (var i = 0; i < rendererTotal; i++)
            {
                try
                {
                    var renderer = allRenderers[i];
                    if (renderer == null)
                        continue;

                    var materials = renderer.sharedMaterials;
                    if (materials == null)
                        continue;

                    var isMosaicRenderer = false;
                    var matchedShader = "";

                    for (var m = 0; m < materials.Length; m++)
                    {
                        var material = materials[m];
                        if (material == null)
                            continue;

                        var shader = material.shader;
                        var shaderName = shader != null ? shader.name : "";

                        if (shaderName.Contains("MosaicCensorSimple", StringComparison.OrdinalIgnoreCase))
                        {
                            isMosaicRenderer = true;
                            matchedShader = shaderName;
                            break;
                        }

                        var materialName = material.name;
                        if (string.Equals(materialName, "mosaicpenis", StringComparison.OrdinalIgnoreCase) ||
                            string.Equals(materialName, "mosaicdanmen", StringComparison.OrdinalIgnoreCase) ||
                            string.Equals(materialName, "mosaicpussy", StringComparison.OrdinalIgnoreCase))
                        {
                            isMosaicRenderer = true;
                            matchedShader = string.IsNullOrEmpty(shaderName) ? $"material:{materialName}" : shaderName;
                            break;
                        }
                    }

                    if (!isMosaicRenderer)
                        continue;

                    shaderMatches++;
                    if (DisableRenderer(renderer, $"shader-scan/{matchedShader}"))
                        shaderRenderersDisabled++;
                }
                catch (Exception rendererEx)
                {
                    Log.LogWarning($"Shader scan renderer #{i} failed: {rendererEx.GetType().Name}: {rendererEx.Message}");
                }
            }

            Log.LogInfo($"Shader fallback scanned {rendererTotal} renderers and matched {shaderMatches} mosaic renderers.");
        }
        catch (Exception ex)
        {
            Log.LogError($"Shader fallback scan failed: {ex}");
        }

        Log.LogInfo(
            $"Mosaic scan ({reason}): drivers={driverCount}, native array entries={nativeFieldMatches}, " +
            $"driver renderers disabled={driverRenderersDisabled}, shader matches={shaderMatches}, " +
            $"shader renderers disabled={shaderRenderersDisabled}.");
    }

    private bool DisableRenderer(Renderer renderer, string source)
    {
        if (!renderer.enabled)
            return false;

        renderer.enabled = false;
        Log.LogInfo($"Disabled mosaic renderer ({source}).");
        return true;
    }
}
