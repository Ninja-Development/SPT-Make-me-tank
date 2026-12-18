#if GAME
using System;
using Comfort.Common;
using EFT;
using EFT.HealthSystem;
using EFT.InventoryLogic;
using EFT.UI.Health;
using HarmonyLib;
using MakeMeTank.Core;
using UnityEngine;
using UnityEngine.UI;

namespace MakeMeTank.Plugin
{
    /// <summary>Adds an input box next to each body part on the character screen, and "Make default"
    /// and "Save" buttons. Built once per panel instance (the game reuses the screen between visits,
    /// per CLAUDE.md), then just refreshed on every Show. Confirmed working: Save sets a custom max
    /// that other game systems (health bar, medkits) see too. In-raid hiding not separately confirmed.</summary>
    internal static class CharacterScreenPatch
    {
        public static void Enable()
        {
            var show = AccessTools.Method(typeof(InventoryScreenHealthPanel), nameof(InventoryScreenHealthPanel.Show),
                new[] { typeof(IHealthController), typeof(Inventory), typeof(SkillManager), typeof(DamageHistory) });
            if (show == null) throw new MissingMethodException("InventoryScreenHealthPanel.Show not found (game may have changed it).");
            new Harmony("com.murdo.makemetank.characterscreen")
                .Patch(show, postfix: new HarmonyMethod(typeof(CharacterScreenPatch), nameof(Postfix)));
        }

        private static void Postfix(InventoryScreenHealthPanel __instance)
        {
            try
            {
                if (Plugin.Panel == null) return;
                var marker = __instance.gameObject.GetComponent<PanelMarker>();
                if (marker == null)
                {
                    marker = __instance.gameObject.AddComponent<PanelMarker>();
                    Build(__instance, marker);
                }
                RefreshUi(marker);
                // Values can only be changed outside a raid: in a raid the server/engine already
                // owns the live health numbers, so editing here would be misleading or ignored.
                marker.Root.SetActive(!InRaid());
            }
            catch (Exception ex) { Debug.LogError("Make Me Tank: character screen patch failed: " + ex); }
        }

        private static bool InRaid() => Singleton<GameWorld>.Instantiated;

        // Empty tag component: marks a panel we've already built UI on, so a revisit does not duplicate it.
        private sealed class PanelMarker : MonoBehaviour
        {
            public InputField[] Inputs;
            public GameObject Root;
        }

        private static void Build(InventoryScreenHealthPanel panel, PanelMarker marker)
        {
            var root = NewUiObject("MakeMeTank", panel.RectTransform);
            var rootRt = (RectTransform)root.transform;
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;
            marker.Root = root;

            marker.Inputs = new InputField[Enum.GetValues(typeof(BodyPart)).Length];
            foreach (BodyPart part in Enum.GetValues(typeof(BodyPart)))
            {
                var field = CreateInput(part, root.transform);
                BodyPart capturedPart = part;
                field.onEndEdit.AddListener(text =>
                {
                    try { Plugin.Panel?.SetInput(capturedPart, text); }
                    catch (Exception ex) { Debug.LogError("Make Me Tank: input edit failed: " + ex); }
                });
                marker.Inputs[(int)part] = field;
            }

            // Make default sits above Save, both anchored from the top-right corner.
            CreateButton("Make default", root.transform,
                new Vector2(-UiLayout.ButtonMarginPx, -UiLayout.ButtonMarginPx), () =>
                {
                    Plugin.Panel?.MakeDefault();
                    RefreshUi(marker);
                });
            CreateButton("Save", root.transform,
                new Vector2(-UiLayout.ButtonMarginPx, -UiLayout.ButtonMarginPx - UiLayout.ButtonHeightPx - UiLayout.ButtonGapPx), () =>
                {
                    Plugin.Panel?.Save();
                    RefreshUi(marker);
                });
        }

        private static void RefreshUi(PanelMarker marker)
        {
            if (Plugin.Panel == null || marker.Inputs == null) return;
            foreach (BodyPart part in Enum.GetValues(typeof(BodyPart)))
                marker.Inputs[(int)part]?.SetTextWithoutNotify(Plugin.Panel.GetInput(part));
        }

        private static GameObject NewUiObject(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        // Unity 2022 renamed its built-in font; try both names so this keeps working on older builds too.
        private static Font UiFont() =>
            Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf") ?? Resources.GetBuiltinResource<Font>("Arial.ttf");

        private static Text AddLabel(GameObject go, string text, int fontSize, TextAnchor anchor)
        {
            var t = go.AddComponent<Text>();
            t.font = UiFont();
            t.fontSize = fontSize;
            t.alignment = anchor;
            t.color = Color.white;
            t.text = text;
            t.raycastTarget = false;
            return t;
        }

        private static InputField CreateInput(BodyPart part, Transform parent)
        {
            var anchor = UiLayout.InputFor(part);
            var go = NewUiObject("MakeMeTank_" + part, parent);
            var rt = (RectTransform)go.transform;
            // UiLayout's Y is measured from the top; Unity anchors measure from the bottom.
            rt.anchorMin = rt.anchorMax = new Vector2(anchor.X, 1f - anchor.Y);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(UiLayout.InputWidthPx, UiLayout.InputHeightPx);
            rt.anchoredPosition = Vector2.zero;

            // A light border around a dark fill reads clearly against any part of the body picture,
            // unlike a single flat colour.
            var border = go.AddComponent<Image>();
            border.color = new Color(0.85f, 0.9f, 0.8f, 0.95f);

            var bgGo = NewUiObject("Bg", go.transform);
            var bgRt = (RectTransform)bgGo.transform;
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = new Vector2(2f, 2f);
            bgRt.offsetMax = new Vector2(-2f, -2f);
            var bg = bgGo.AddComponent<Image>();
            bg.color = new Color(0.05f, 0.08f, 0.05f, 0.95f);

            var textGo = NewUiObject("Text", bgGo.transform);
            var textRt = (RectTransform)textGo.transform;
            textRt.anchorMin = Vector2.zero;
            textRt.anchorMax = Vector2.one;
            textRt.offsetMin = new Vector2(4f, 0f);
            textRt.offsetMax = new Vector2(-4f, 0f);
            var text = AddLabel(textGo, "", 18, TextAnchor.MiddleCenter);
            text.fontStyle = FontStyle.Bold;
            text.color = Color.yellow;
            text.raycastTarget = true; // InputField needs its text graphic to pass clicks through to it

            var input = go.AddComponent<InputField>();
            input.textComponent = text;
            input.targetGraphic = border;
            input.contentType = InputField.ContentType.IntegerNumber;
            input.characterLimit = 4; // HealthLimits.Max is 5000
            return input;
        }

        private static Button CreateButton(string label, Transform parent, Vector2 anchoredFromTopRight, Action onClick)
        {
            var go = NewUiObject("MakeMeTank_" + label.Replace(" ", ""), parent);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.sizeDelta = new Vector2(UiLayout.ButtonWidthPx, UiLayout.ButtonHeightPx);
            rt.anchoredPosition = anchoredFromTopRight;

            var bg = go.AddComponent<Image>();
            bg.color = new Color(0.15f, 0.15f, 0.15f, 0.85f);

            var textGo = NewUiObject("Text", go.transform);
            var textRt = (RectTransform)textGo.transform;
            textRt.anchorMin = Vector2.zero;
            textRt.anchorMax = Vector2.one;
            textRt.offsetMin = Vector2.zero;
            textRt.offsetMax = Vector2.zero;
            AddLabel(textGo, label, 14, TextAnchor.MiddleCenter);

            var button = go.AddComponent<Button>();
            button.targetGraphic = bg;
            button.onClick.AddListener(() =>
            {
                try { onClick(); }
                catch (Exception ex) { Debug.LogError("Make Me Tank: '" + label + "' click failed: " + ex); }
            });
            return button;
        }

    }
}
#endif
