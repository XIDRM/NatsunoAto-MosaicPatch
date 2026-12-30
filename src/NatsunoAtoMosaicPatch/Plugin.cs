using System;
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
    public const string PluginVersion = "0.2.1";

    private const string ShaderA = "Custom/MosaicCensorSimple";
    private const string ShaderB = "Custom/MosaicCensorSimpleThroughPenis";
    private const string BlockRatio = "_BlockRatio";

    public override void Load()
    {
        Log.LogInfo($"{PluginName} {PluginVersion} loaded.");
        SceneManager.sceneLoaded += OnSceneLoaded;
        ScanAndPatch("plugin-load");
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        ScanAndPatch($"scene-loaded:{scene.name}");
    }

    private void ScanAndPatch(string reason)
    {
        try
        {
            int matchingRenderers = 0;
            int matchingMaterials = 0;
            int changedMaterials = 0;

            var renderers = Resources.FindObjectsOfTypeAll<Renderer>();
            foreach (var renderer in renderers)
            {
                if (renderer == null) continue;

                var materials = renderer.sharedMaterials;
                if (materials == null) continue;

                for (int i = 0; i < materials.Length; i++)
                {
                    var material = materials[i];
                    if (material == null || material.shader == null) continue;

                    string shaderName = material.shader.name;
                    if (shaderName != ShaderA && shaderName != ShaderB) continue;

                    matchingRenderers++;
                    matchingMaterials++;

                    if (!material.HasProperty(BlockRatio))
                    {
                        Log.LogWarning($"Matched mosaic material has no {BlockRatio}: object='{renderer.gameObject.name}', shader='{shaderName}'.");
                        continue;
                    }

                    float before = material.GetFloat(BlockRatio);
                    material.SetFloat(BlockRatio, 0.0f);
                    float after = material.GetFloat(BlockRatio);
                    if (Math.Abs(after) < 0.00001f) changedMaterials++;

                    Log.LogInfo($"Mosaic material: object='{renderer.gameObject.name}', renderer='{renderer.name}', shader='{shaderName}', slot={i}, blockRatio={before} -> {after}");
                }
            }

            Log.LogInfo($"Mosaic scan ({reason}) complete. Matching renderers={matchingRenderers}, material slots={matchingMaterials}, zeroed block ratios={changedMaterials}.");
            Log.LogInfo("Only materials using the two exact mosaic shader names were modified; renderers and other shaders were left enabled.");
        }
        catch (Exception ex)
        {
            Log.LogError($"Mosaic scan/patch failed ({reason}): {ex}");
        }
    }
}
