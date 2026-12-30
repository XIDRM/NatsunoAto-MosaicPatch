using System;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;

namespace NatsunoAtoMosaicPatch;

[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
public sealed class Plugin : BasePlugin
{
    public const string PluginGuid = "xidrm.natsunoato.mosaicpatch";
    public const string PluginName = "NatsunoAto Mosaic Patch";
    public const string PluginVersion = "0.3.0";

    public override void Load()
    {
        Log.LogInfo($"{PluginName} {PluginVersion} loaded.");

        try
        {
            var featureType = AccessTools.TypeByName("MosaicSourceCopyFeature");
            if (featureType == null)
            {
                Log.LogError("MosaicSourceCopyFeature type was not found. No render pipeline changes were made.");
                return;
            }

            var target = AccessTools.Method(featureType, "AddRenderPasses");
            if (target == null)
            {
                Log.LogError("MosaicSourceCopyFeature.AddRenderPasses was not found. No render pipeline changes were made.");
                return;
            }

            var harmony = new Harmony(PluginGuid);
            harmony.Patch(target, prefix: new HarmonyMethod(typeof(Plugin), nameof(SkipMosaicSourceCopyPass)));
            Log.LogInfo("Patched MosaicSourceCopyFeature.AddRenderPasses: mosaic source-copy pass will be skipped.");
        }
        catch (Exception ex)
        {
            Log.LogError($"Failed to patch mosaic render feature: {ex}");
        }
    }

    private static bool SkipMosaicSourceCopyPass()
    {
        return false;
    }
}
