using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BigFit;

// Bunch of stuff in here is based on code found in BigFellowship

internal class CosmeticData
{
    internal PlayerCharacter pc;
    internal Transform armature;
    internal Dictionary<string, Transform> meshes = [];
    internal List<Cosmetic> activeCosmetics = [];

    internal List<GameObject> spawnedCosmetics = [];

    internal void SendCosmetics()
    {
        List<string> ids = [pc.netId.ToString()];
        for (int i = 0; i < activeCosmetics.Count; i++)
        {
            ids.Add(activeCosmetics[i].id);
        }
        string text = "BigFit:" + string.Join(",", ids);

        Il2CppSystem.Collections.Generic.List<PlayerCharacter>.Enumerator enumerator = PlayerCharacter.allPlayerCharacters.GetEnumerator();
        while (enumerator.MoveNext())
        {
            PlayerCharacter current = enumerator.Current;
            current.texter.CompleteInput(text, out bool _);
        }
    }

    internal void ClearCosmetics()
    {
        HashSet<Renderer> removedRenderers = [];

        for (int i = 0; i < spawnedCosmetics.Count; i++)
        {
            GameObject obj = spawnedCosmetics[i];

            Il2CppArrayBase<Renderer> renderers = obj.GetComponentsInChildren<Renderer>(true);
            for (int j = 0; j < renderers.Count; j++)
            {
                if (renderers[j] != null)
                {
                    removedRenderers.Add(renderers[j]);
                }
            }

            UnityEngine.Object.Destroy(obj);
        }

        spawnedCosmetics.Clear();

        pc.looks.headRenderers = FilterLooksRenderers(pc.looks.headRenderers, removedRenderers);
        pc.looks.torsoRenderers = FilterLooksRenderers(pc.looks.torsoRenderers, removedRenderers);
        pc.looks.legsRenderers = FilterLooksRenderers(pc.looks.legsRenderers, removedRenderers);
    }

    internal void UpdateCosmetics()
    {
        ClearCosmetics();

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        int playerLayer = LayerMask.NameToLayer("Player");

        foreach (Cosmetic cosmetic in activeCosmetics)
        {
            Transform parent = meshes[cosmetic.parent];
            GameObject cosm = UnityEngine.Object.Instantiate(cosmetic.model, parent, false);

            spawnedCosmetics.Add(cosm);

            Il2CppArrayBase<Transform> allTransforms = cosm.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < allTransforms.Length; i++)
            {
                Transform child = allTransforms[i];
                if (child == null)
                {
                    continue;
                }

                child.gameObject.SetActive(true);
                if (playerLayer >= 0)
                {
                    child.gameObject.layer = playerLayer;
                }
            }

            Il2CppArrayBase<MeshRenderer> renderers = cosm.GetComponentsInChildren<MeshRenderer>(true);

            var looksRenderers = new List<PlayerLooks.LooksRenderer>();
            for (int i = 0; i < renderers.Count; i++)
            {
                MeshRenderer renderer = renderers[i];

                renderer.enabled = true;
                renderer.shadowCastingMode = ShadowCastingMode.On;

                Il2CppArrayBase<Material> materials = renderer.sharedMaterials;
                for (int j = 0; j < materials.Count; j++)
                {
                    if (materials[j].GetColor("_Color").a <= 0.001f)
                    {
                        materials[j] = meshes[cosmetic.parent].GetComponent<MeshRenderer>().material;
                    }
                    else
                    {
                        ConvertShader(materials[j], shader);
                    }
                }
                renderer.sharedMaterials = materials as Il2CppReferenceArray<Material>;

                PlayerLooks.LooksRenderer looksRenderer = new() { renderer = renderer };
                looksRenderer.SetLocal(cosmetic.parent == "head" || cosmetic.parent == "torso");
                looksRenderer.remote = true;
                if (!pc.isLocalPlayer)
                {
                    looksRenderer.SetRemote();
                }
                System.GC.KeepAlive(looksRenderer);
                looksRenderers.Add(looksRenderer);
            }
            if (cosmetic.parent == "head")
            {
                pc.looks.headRenderers = AppendLooksRenderers(pc.looks.headRenderers, looksRenderers);
            }
            else if (cosmetic.parent == "torso")
            {
                pc.looks.torsoRenderers = AppendLooksRenderers(pc.looks.torsoRenderers, looksRenderers);
            }
            else
            {
                pc.looks.legsRenderers = AppendLooksRenderers(pc.looks.legsRenderers, looksRenderers);
            }
        }
    }

    static void ConvertShader(Material mat, Shader shader)
    {
        if (mat == null || shader == null)
        {
            return;
        }

        Color baseColor = mat.HasProperty("_Color") ? mat.GetColor("_Color") : Color.white;
        Texture baseMap = mat.HasProperty("_MainTex") ? mat.GetTexture("_MainTex") : null;
        Vector2 mainTexScale = mat.HasProperty("_MainTex") ? mat.GetTextureScale("_MainTex") : Vector2.one;
        Vector2 mainTexOffset = mat.HasProperty("_MainTex") ? mat.GetTextureOffset("_MainTex") : Vector2.zero;

        float smoothness = mat.HasProperty("_Glossiness") ? mat.GetFloat("_Glossiness") : 0.5f;
        float metallic = mat.HasProperty("_Metallic") ? mat.GetFloat("_Metallic") : 0f;
        Texture metallicMap = mat.HasProperty("_MetallicGlossMap") ? mat.GetTexture("_MetallicGlossMap") : null;

        Texture bumpMap = mat.HasProperty("_BumpMap") ? mat.GetTexture("_BumpMap") : null;
        float bumpScale = mat.HasProperty("_BumpScale") ? mat.GetFloat("_BumpScale") : 1f;

        Color emissionColor = mat.HasProperty("_EmissionColor") ? mat.GetColor("_EmissionColor") : Color.black;
        Texture emissionMap = mat.HasProperty("_EmissionMap") ? mat.GetTexture("_EmissionMap") : null;

        Texture occlusionMap = mat.HasProperty("_OcclusionMap") ? mat.GetTexture("_OcclusionMap") : null;
        float occlusionStrength = mat.HasProperty("_OcclusionStrength") ? mat.GetFloat("_OcclusionStrength") : 1f;

        float cutoff = mat.HasProperty("_Cutoff") ? mat.GetFloat("_Cutoff") : 0.5f;
        int standardMode = mat.HasProperty("_Mode") ? Mathf.RoundToInt(mat.GetFloat("_Mode")) : 0;

        mat.shader = shader;



        if (mat.HasProperty("_BaseColor"))
        {
            mat.SetColor("_BaseColor", baseColor);
        }
        if (mat.HasProperty("_BaseMap"))
        {
            mat.SetTexture("_BaseMap", baseMap);
            mat.SetTextureScale("_BaseMap", mainTexScale);
            mat.SetTextureOffset("_BaseMap", mainTexOffset);
        }

        if (mat.HasProperty("_Smoothness"))
        {
            mat.SetFloat("_Smoothness", smoothness);
        }
        if (mat.HasProperty("_Metallic"))
        {
            mat.SetFloat("_Metallic", metallic);
        }
        if (metallicMap != null && mat.HasProperty("_MetallicGlossMap"))
        {
            mat.SetTexture("_MetallicGlossMap", metallicMap);
        }

        if (bumpMap != null && mat.HasProperty("_BumpMap"))
        {
            mat.SetTexture("_BumpMap", bumpMap);
            if (mat.HasProperty("_BumpScale"))
            {
                mat.SetFloat("_BumpScale", bumpScale);
            }
        }

        if (emissionMap != null && mat.HasProperty("_EmissionMap"))
        {
            mat.SetTexture("_EmissionMap", emissionMap);
        }
        if (mat.HasProperty("_EmissionColor"))
        {
            mat.SetColor("_EmissionColor", emissionColor);
        }
        if (emissionColor.maxColorComponent > 0.001f || emissionMap != null)
        {
            mat.EnableKeyword("_EMISSION");
        }

        if (occlusionMap != null && mat.HasProperty("_OcclusionMap"))
        {
            mat.SetTexture("_OcclusionMap", occlusionMap);
            if (mat.HasProperty("_OcclusionStrength"))
            {
                mat.SetFloat("_OcclusionStrength", occlusionStrength);
            }
        }

        bool isTransparent = standardMode == 2 || standardMode == 3;
        bool isCutout = standardMode == 1;

        if (mat.HasProperty("_Surface"))
        {
            mat.SetFloat("_Surface", isTransparent ? 1f : 0f);
        }
        if (mat.HasProperty("_AlphaClip"))
        {
            mat.SetFloat("_AlphaClip", isCutout ? 1f : 0f);
        }
        if (mat.HasProperty("_Cutoff"))
        {
            mat.SetFloat("_Cutoff", cutoff);
        }
        if (mat.HasProperty("_ZWrite"))
        {
            mat.SetFloat("_ZWrite", isTransparent ? 0f : 1f);
        }
        if (mat.HasProperty("_SrcBlend"))
        {
            mat.SetFloat("_SrcBlend", isTransparent ? (float)BlendMode.SrcAlpha : (float)BlendMode.One);
        }
        if (mat.HasProperty("_DstBlend"))
        {
            mat.SetFloat("_DstBlend", isTransparent ? (float)BlendMode.OneMinusSrcAlpha : (float)BlendMode.Zero);
        }
    }

    private static Il2CppReferenceArray<PlayerLooks.LooksRenderer> AppendLooksRenderers(
        Il2CppReferenceArray<PlayerLooks.LooksRenderer> existing,
        List<PlayerLooks.LooksRenderer> additions)
    {
        int oldCount = existing != null ? existing.Length : 0;
        var result = new Il2CppReferenceArray<PlayerLooks.LooksRenderer>(oldCount + additions.Count);

        for (int i = 0; i < oldCount; i++)
        {
            result[i] = existing[i];
        }

        for (int i = 0; i < additions.Count; i++)
        {
            result[oldCount + i] = additions[i];
        }

        return result;
    }

    private static Il2CppReferenceArray<PlayerLooks.LooksRenderer> FilterLooksRenderers(
            Il2CppReferenceArray<PlayerLooks.LooksRenderer> existing,
            HashSet<Renderer> removedRenderers)
    {
        if (existing == null || existing.Length == 0)
        {
            return existing;
        }

        List<PlayerLooks.LooksRenderer> kept = [];
        for (int i = 0; i < existing.Length; i++)
        {
            PlayerLooks.LooksRenderer entry = existing[i];
            if (!removedRenderers.Contains(entry.renderer))
            {
                kept.Add(entry);
            }
        }

        var result = new Il2CppReferenceArray<PlayerLooks.LooksRenderer>(kept.Count);
        for (int i = 0; i < kept.Count; i++)
        {
            result[i] = kept[i];
        }

        return result;
    }

    internal void FindArmature(PlayerCharacter character)
    {
        pc = character;
        armature = FindChild(character.transform.root.gameObject.transform, "Armature");
    }

    internal void FindMeshes()
    {
        meshes.Add("head", FindChild(armature, "head_mesh"));
        meshes.Add("torso", FindChild(armature, "torso_mesh"));
        meshes.Add("bottom", FindChild(armature, "bottom_mesh"));
        meshes.Add("footL", FindChild(armature, "left_foot_mesh"));
        meshes.Add("footR", FindChild(armature, "right_foot_mesh"));
        meshes.Add("handL", FindChild(armature, "left_hand_mesh"));
        meshes.Add("handR", FindChild(armature, "right_hand_mesh"));
    }

    internal static Transform FindChild(Transform parent, string childName)
    {
        Transform result = null;
        foreach (Transform componentsInChild in parent.GetComponentsInChildren<Transform>())
        {
            if (componentsInChild.name == childName)
            {
                result = componentsInChild;
                break;
            }
        }
        return result;
    }
}

[HarmonyPatch]
internal static class PlayerCharacterPatch
{
    internal static PlayerCharacter myPlayerChar;
    internal static List<CosmeticData> playerCosmetics = [];
    internal static CosmeticData myCosmetics;

    [HarmonyPrefix]
    [HarmonyPatch(typeof(TextChatSource), nameof(TextChatSource.AddMessage))]
    private static bool MessagePatch(ref TextChatMessage message)
    {
        if (message.message.StartsWith("BigFit:"))
        {
            UpdateCosmetics(message.message[7..].Split(","));
            return false;
        }
        return true;
    }

    private static void UpdateCosmetics(string[] list)
    {
        if (myPlayerChar.netId.ToString() == list[0])
        {
            myCosmetics.activeCosmetics = [];
            for (int i = 1; i < list.Length; i++)
            {
                Cosmetic cosm = Plugin.cosmetics.Find(c => c.id == list[i]);
                if (cosm != null)
                {
                    myCosmetics.activeCosmetics.Add(cosm);
                }
                myCosmetics.UpdateCosmetics();
            }
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(PlayerCharacter), nameof(PlayerCharacter.Start))]
    private static void InitializeDataPatch(PlayerCharacter __instance)
    {
        if (__instance.isLocalPlayer)
        {
            playerCosmetics = [];
        }
        CosmeticData cosms = new();
        cosms.FindArmature(__instance);
        cosms.FindMeshes();
        playerCosmetics.Add(cosms);
        Il2CppSystem.Collections.Generic.List<PlayerCharacter>.Enumerator enumerator = PlayerCharacter.allPlayerCharacters.GetEnumerator();
        while (enumerator.MoveNext())
        {
            PlayerCharacter pc = enumerator.Current;
            bool alreadyTracked = false;
            foreach (CosmeticData entry in playerCosmetics)
            {
                if (entry != null && entry.pc == pc)
                {
                    alreadyTracked = true;
                    break;
                }
            }

            if (!alreadyTracked)
            {
                CosmeticData cosm2 = new();
                cosm2.FindArmature(pc);
                cosm2.FindMeshes();
                playerCosmetics.Add(cosm2);
            }
        }
        if (!__instance.isLocalPlayer)
        {
            return;
        }
        myCosmetics = cosms;
        myPlayerChar = __instance;
        cosms.SendCosmetics();
    }
}