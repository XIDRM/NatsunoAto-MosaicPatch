using System;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using UnityEngine;\nusing UnityEngine.SceneManagement;

namespace NatsunoAtoMosaicPatch;

[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
public sealed class Plugin : BasePlugin
{
    public const string PluginGuid = "xidrm.natsunoato.mosaicpatch";
    public const string PluginName = "NatsunoAto Mosaic Patch";
    public const string PluginVersion = "0.2.0";

    private const string ShaderA = "Custom/MosaicCensorSimple";
    private const string ShaderB = "Custom/MosaicCensorSimpleThroughPenis";
    private const string BlockRatio = "_BlockRatio";

    public override void Load()
    {
        Log.LogInfo($"{PluginName} {PluginVersion} loaded.");
        try
        {
            int rendererCount = 0;
            int materialCount = 0;
            int changedCount = 0;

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

                    rendererCount++;
                    materialCount++;

                    if (material.HasProperty(BlockRatio))
                    {
                        float before = material.GetFloat(BlockRatio);
                        material.SetFloat(BlockRatio, 0.0f);
                        float after = material.GetFloat(BlockRatio);
                        if (Math.Abs(after) < 0.00001f) changedCount++;

                        Log.LogInfo($"Mosaic material: object='{renderer.gameObject.name}', renderer='{renderer.name}', shader='{shaderName}', slot={i}, blockRatio={before} -> {after}");
                    }
                    else
                    {
                        Log.LogWarning($"Matched mosaic shader but material has no {BlockRatio}: {renderer.gameObject.name}");
                    }
                }
            }

            Log.LogInfo($"Mosaic scan ({reason}) complete. Matching renderers/material slots={rendererCount}/{materialCount}; zeroed block ratio={changedCount}.");
            Log.LogInfo("Only materials using the two exact mosaic shader names were modified; renderers and other shaders were left enabled.");
        }
        catch (Exception ex)
        {
            Log.LogError($"Mosaic scan/patch failed: {ex}");
        }
    }
}
