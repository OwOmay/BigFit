using BigFit;
using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace BigStyle;

[BepInPlugin(Guid, Name, Version)]
[BepInDependency("owomay.bigfit")]
public class Plugin : BasePlugin
{
    public const string Guid = "owomay.bigstyle";
    public const string Name = "Big Style";
    public const string Version = "1.0.0";

    internal static ManualLogSource Logger;

    public override void Load()
    {
        Logger = Log;

        string pluginDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
        string bundlePath = Path.Combine(pluginDir, "bigstyle");

        AssetBundle bun = NativeBundle.LoadFromFile(bundlePath);

        BigFit.Plugin.RegisterCosmetic(new Cosmetic() { name = "Top Hat", id = "bigstyle.tophat", parent = "head", model = NativeBundle.LoadGameObject(bun, "assets/tophat.fbx") });
        BigFit.Plugin.RegisterCosmetic(new Cosmetic() { name = "Cloak", id = "bigstyle.cloak", parent = "torso", model = NativeBundle.LoadGameObject(bun, "assets/cloak.fbx") });
        BigFit.Plugin.RegisterCosmetic(new Cosmetic() { name = "Alien Antennae", id = "bigstyle.antennae", parent = "head", model = NativeBundle.LoadGameObject(bun, "assets/antennae.fbx") });
        BigFit.Plugin.RegisterCosmetic(new Cosmetic() { name = "Monocle", id = "bigstyle.monocle", parent = "head", model = NativeBundle.LoadGameObject(bun, "assets/monocle.fbx") });
        BigFit.Plugin.RegisterCosmetic(new Cosmetic() { name = "Propeller Cap", id = "bigstyle.prophat", parent = "head", model = NativeBundle.LoadGameObject(bun, "assets/propellercap.fbx") });
        BigFit.Plugin.RegisterCosmetic(new Cosmetic() { name = "Bowtie", id = "bigstyle.bowtie", parent = "torso", model = NativeBundle.LoadGameObject(bun, "assets/bowtie.fbx") });
        BigFit.Plugin.RegisterCosmetic(new Cosmetic() { name = "Glasses", id = "bigstyle.glasses", parent = "head", model = NativeBundle.LoadGameObject(bun, "assets/glasses.fbx") });

        Logger.LogInfo($"{Name} loaded");
    }
}
