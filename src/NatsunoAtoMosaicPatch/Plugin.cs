using System;
using System.Reflection;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;

namespace NatsunoAtoMosaicPatch;

[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
public sealed class Plugin : BasePlugin
{
    public const string PluginGuid = "xidrm.natsunoato.mosaicpatch";
    public const string PluginName = "NatsunoAto Mosaic Patch";
    public const string PluginVersion = "0.3.1";

    public override void Load()
    {
        Log.LogInfo($"{PluginName} {PluginVersion} loaded.");

        try
        {
            Type? featureType = null;
            string? ownerAssembly = null;

            // Avoid AccessTools.TypeByName: it enumerates Unity assemblies and can
            // fail on unrelated IL2CPP-generated Unity types.
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                try
                {
                    featureType = assembly.GetType("MosaicSourceCopyFeature", false);
                    if (featureType != null)
                    {
                        ownerAssembly = assembly.GetName().Name;
                        break;
                    }
                }
                catch (Exception ex)
                {
                    Log.LogWarning($"Type lookup skipped assembly '{assembly.GetName().Name}': {ex.GetType().Name}");
                }
            }

            if (featureType == null)
            {
                Log.LogError("MosaicSourceCopyFeature was not found by exact lookup in loaded assemblies. No changes were made.");
                foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
                    Log.LogInfo($"Loaded assembly: {assembly.GetName().Name}");
                return;
            }

            Log.LogInfo($"Found MosaicSourceCopyFeature in assembly '{ownerAssembly}', type='{featureType.FullName}'.");

            var target = featureType.GetMethod(
                "AddRenderPasses",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

            if (target == null)
            {
                Log.LogError("MosaicSourceCopyFeature.AddRenderPasses was not found. No changes were made.");
                return;
            }

            var harmony = new Harmony(PluginGuid);
            harmony.Patch(target, prefix: new HarmonyMethod(typeof(Plugin), nameof(SkipMosaicSourceCopyPass)));
            Log.LogInfo($"Patch registration completed for AddRenderPasses; method={target}, assembly={ownerAssembly}.");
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
