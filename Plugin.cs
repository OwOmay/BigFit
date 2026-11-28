using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;

namespace BigFit;

[BepInPlugin(Guid, Name, Version)]
public class Plugin : BasePlugin
{
    public const string Guid = "bigfit";
    public const string Name = "Big Fit";
    public const string Version = "1.0.0";
    
    internal static ManualLogSource Logger;

    public override void Load()
    {
        Logger = Log;
        Logger.LogInfo($"{Name} loaded");
    }
}
