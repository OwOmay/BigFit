using Il2CppInterop.Runtime.Attributes;
using System.Collections.Generic;
using UnityEngine;

namespace BigFit;

internal class CosmeticUI : MonoBehaviour
{
    private bool _showMenu = false;
    private KeyCode _toggleKey = KeyCode.F6;
    private Rect _windowRect = new Rect(20f, 20f, 340f, 420f);
    private Vector2 _scrollPos = Vector2.zero;

    private readonly HashSet<string> _selectedIds = [];
    private bool _initializedSelection = false;

    private void Update()
    {
        if (Input.GetKeyDown(_toggleKey))
        {
            _showMenu = !_showMenu;
        }
    }

    private void OnGUI()
    {
        if (!_showMenu)
        {
            return;
        }

        if (PlayerCharacterPatch.myCosmetics == null || PlayerCharacterPatch.myPlayerChar == null)
        {
            _windowRect = GUI.Window(98421, _windowRect, (GUI.WindowFunction)DrawWaitingWindow, "BigFit");
            return;
        }

        SyncInitialSelectionFromActive();

        _windowRect = GUI.Window(98421, _windowRect, (GUI.WindowFunction)DrawCosmeticsWindow, "BigFit");
    }

    private void DrawWaitingWindow(int windowId)
    {
        GUILayout.Space(8f);
        GUILayout.Label("Join a game first");
        GUI.DragWindow(new Rect(0f, 0f, 10000f, 24f));
    }

    private void DrawCosmeticsWindow(int windowId)
    {
        GUILayout.Space(6f);

        _scrollPos = GUILayout.BeginScrollView(_scrollPos, GUILayout.ExpandHeight(true));

        if (Plugin.cosmetics == null || Plugin.cosmetics.Count == 0)
        {
            GUILayout.Label("No cosmetics available");
        }
        else
        {
            for (int i = 0; i < Plugin.cosmetics.Count; i++)
            {
                Cosmetic cosmetic = Plugin.cosmetics[i];
                if (cosmetic == null)
                {
                    continue;
                }

                bool isChecked = _selectedIds.Contains(cosmetic.id);
                bool nextChecked = GUILayout.Toggle(isChecked, $"{cosmetic.name}", GUILayout.Height(22f));

                if (nextChecked != isChecked)
                {
                    if (nextChecked)
                    {
                        _selectedIds.Add(cosmetic.id);
                    }
                    else
                    {
                        _selectedIds.Remove(cosmetic.id);
                    }

                    ApplyAndSyncCosmetics();
                }
            }
        }

        GUILayout.EndScrollView();

        GUI.DragWindow(new Rect(0f, 0f, 10000f, 24f));
    }

    [HideFromIl2Cpp]
    private void SyncInitialSelectionFromActive()
    {
        if (_initializedSelection)
        {
            return;
        }

        _selectedIds.Clear();
        List<Cosmetic> active = PlayerCharacterPatch.myCosmetics.activeCosmetics;
        if (active != null)
        {
            for (int i = 0; i < active.Count; i++)
            {
                if (active[i] != null && !string.IsNullOrEmpty(active[i].id))
                {
                    _selectedIds.Add(active[i].id);
                }
            }
        }

        _initializedSelection = true;
    }

    [HideFromIl2Cpp]
    private void ApplyAndSyncCosmetics()
    {
        CosmeticData data = PlayerCharacterPatch.myCosmetics;
        if (data == null)
        {
            return;
        }

        List<Cosmetic> nextActive = [];
        for (int i = 0; i < Plugin.cosmetics.Count; i++)
        {
            Cosmetic c = Plugin.cosmetics[i];
            if (c != null && !string.IsNullOrEmpty(c.id) && _selectedIds.Contains(c.id))
            {
                nextActive.Add(c);
            }
        }

        data.activeCosmetics = nextActive;
        data.UpdateCosmetics();
        data.SendCosmetics();
    }
}