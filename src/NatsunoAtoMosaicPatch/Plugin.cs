using System;
using System.IO;
using System.Reflection;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using BepInEx.Logging;
using HarmonyLib;

namespace NatsunoAtoMosaicPatch;

[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
public sealed class Plugin : BasePlugin
{
    public const string PluginGuid = "xidrm.natsunoato.mosaicpatch";
    public const string PluginName = "NatsunoAto Mosaic Patch";
    public const string PluginVersion = "0.3.3";

    private static ManualLogSource? _logger;
    private static int _prefixCalls;

    public override void Load()
    {
        Log.LogInfo($"{PluginName} {PluginVersion} loaded.");
        _logger = Log;

        try
        {
            // BepInEx did not include Assembly-CSharp in the loaded assembly list.
            // Load the generated IL2CPP interop assembly explicitly before lookup.
            var interopPath = Path.Combine(Paths.BepInExRootPath, "interop", "Assembly-CSharp.dll");
            if (File.Exists(interopPath))
            {
                try
                {
                    var loaded = Assembly.LoadFrom(interopPath);
                    Log.LogInfo($"Explicitly loaded interop assembly: {loaded.FullName}");
                }
                catch (Exception ex)
                {
                    Log.LogError($"Could not load '{interopPath}': {ex}");
                }
            }
            else
            {
                Log.LogError($"Assembly-CSharp interop file not found: {interopPath}");
            }

            Type? featureType = null;
            string? ownerAssembly = null;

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
                Log.LogError("MosaicSourceCopyFeature was not found after explicitly loading Assembly-CSharp. No changes were made.");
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
        var count = ++_prefixCalls;
        if (count <= 10)
            _logger?.LogWarning($"DIAGNOSTIC: MosaicSourceCopyFeature.AddRenderPasses was invoked ({count}); suppressing this call.");
        return false;
    }
}
