using BepInEx;
using BepInEx.Unity.IL2CPP;

namespace NatsunoAtoMosaicPatch;

[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
public sealed class Plugin : BasePlugin
{
    public const string PluginGuid = "xidrm.natsunoato.mosaicpatch";
    public const string PluginName = "NatsunoAto Mosaic Patch";
    public const string PluginVersion = "0.1.0";

    public override void Load()
    {
        Log.LogInfo($"{PluginName} {PluginVersion} loaded.");
        Log.LogInfo("Diagnostic bootstrap build: no game objects or rendering components are modified.");
        Log.LogInfo("Game target: Unity 2022.3.22f1 / BepInEx IL2CPP.");
    }
}
