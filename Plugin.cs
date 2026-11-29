using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using Il2CppInterop.Runtime.Injection;
using Il2CppInterop.Runtime;
using UnityEngine;
using HarmonyLib;
using System.Collections.Generic;

namespace BigFit;

[BepInPlugin(Guid, Name, Version)]
public class Plugin : BasePlugin
{
    public const string Guid = "owomay.bigfit";
    public const string Name = "Big Fit";
    public const string Version = "1.0.0";

    internal static ManualLogSource Logger;

    public static List<Cosmetic> cosmetics = [];

    public override void Load()
    {
        Logger = Log;

        string pluginDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
        string bundlePath = Path.Combine(pluginDir, "bigfit");

        AssetBundle bun = NativeBundle.LoadFromFile(bundlePath);

        RegisterCosmetic(new Cosmetic() { name = "Top Hat", id = "bigfit.tophat", parent = "head", model = NativeBundle.LoadGameObject(bun, "assets/tophat.fbx") });
        RegisterCosmetic(new Cosmetic() { name = "Cloak", id = "bigfit.cloak", parent = "torso", model = NativeBundle.LoadGameObject(bun, "assets/cloak.fbx") });
        RegisterCosmetic(new Cosmetic() { name = "Alien Antennae", id = "bigfit.antennae", parent = "head", model = NativeBundle.LoadGameObject(bun, "assets/antennae.fbx") });
        RegisterCosmetic(new Cosmetic() { name = "Monocle", id = "bigfit.monocle", parent = "head", model = NativeBundle.LoadGameObject(bun, "assets/monocle.fbx") });

        var harmony = new Harmony(Guid);
        harmony.PatchAll();

        ClassInjector.RegisterTypeInIl2Cpp<CosmeticUI>();

        GameObject uiObj = new GameObject("BigFit_CosmeticUI");
        uiObj.hideFlags = HideFlags.HideAndDontSave;
        UnityEngine.Object.DontDestroyOnLoad(uiObj);
        uiObj.AddComponent<CosmeticUI>();

        Logger.LogInfo($"{Name} loaded");
    }

    public void RegisterCosmetic(Cosmetic cosm)
    {
        UnityEngine.Object.DontDestroyOnLoad(cosm.model);
        cosm.model.hideFlags = HideFlags.HideAndDontSave;
        cosmetics.Add(cosm);
    }

    // https://github.com/markviews/BigPuzzleSDK/blob/main/Mod/Plugin.cs#L522
    internal static class NativeBundle
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct ManagedSpanWrapper
        {
            public IntPtr begin; // pointer to UTF-16 characters
            public int length;   // number of characters
        }

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr LoadFromFileDelegate(ref ManagedSpanWrapper path, uint crc, ulong offset);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr LoadAssetDelegate(IntPtr self, ref ManagedSpanWrapper name, IntPtr type);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void UnloadDelegate(IntPtr self, [MarshalAs(UnmanagedType.U1)] bool unloadAllLoadedObjects);

        [DllImport("GameAssembly", CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr il2cpp_gchandle_get_target(IntPtr gchandle);

        private static T Resolve<T>(string name) where T : Delegate
        {
            IntPtr fn = IL2CPP.il2cpp_resolve_icall(name);
            if (fn == IntPtr.Zero) throw new MissingMethodException($"icall '{name}' does not exist in this game build");
            return Marshal.GetDelegateForFunctionPointer<T>(fn);
        }

        public static UnityEngine.AssetBundle LoadFromFile(string path)
        {
            var icall = Resolve<LoadFromFileDelegate>("UnityEngine.AssetBundle::LoadFromFile_Internal_Injected");
            IntPtr chars = Marshal.StringToHGlobalUni(path);
            try
            {
                var span = new ManagedSpanWrapper { begin = chars, length = path.Length };
                IntPtr handle = icall(ref span, 0u, 0UL);
                if (handle == IntPtr.Zero) return null;
                IntPtr obj = il2cpp_gchandle_get_target(handle);
                return obj == IntPtr.Zero ? null : new UnityEngine.AssetBundle(obj);
            }
            finally
            {
                Marshal.FreeHGlobal(chars);
            }
        }

        public static GameObject LoadGameObject(UnityEngine.AssetBundle bundle, string name)
        {
            IntPtr obj = LoadAssetPointer(bundle, name, Il2CppType.Of<GameObject>());
            return obj == IntPtr.Zero ? null : new GameObject(obj);
        }

        // Loads any asset from the bundle by name and returns the raw object pointer (zero if missing)
        public static IntPtr LoadAssetPointer(UnityEngine.AssetBundle bundle, string name, Il2CppSystem.Type type)
        {
            var icall = Resolve<LoadAssetDelegate>("UnityEngine.AssetBundle::LoadAsset_Internal_Injected");
            IntPtr chars = Marshal.StringToHGlobalUni(name);
            try
            {
                var span = new ManagedSpanWrapper { begin = chars, length = name.Length };
                IntPtr handle = icall(bundle.m_CachedPtr, ref span, type.Pointer);
                if (handle == IntPtr.Zero) return IntPtr.Zero;
                return il2cpp_gchandle_get_target(handle);
            }
            finally
            {
                Marshal.FreeHGlobal(chars);
            }
        }

        public static void Unload(UnityEngine.AssetBundle bundle, bool unloadAllLoadedObjects)
        {
            var icall = Resolve<UnloadDelegate>("UnityEngine.AssetBundle::Unload_Injected");
            icall(bundle.m_CachedPtr, unloadAllLoadedObjects);
        }
    }
}
