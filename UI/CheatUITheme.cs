using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace BetterCheatboxV2.UI
{
    /// <summary>
    /// Black & crimson-red IMGUI theme with larger, high-contrast typography.
    /// </summary>
    public static class CheatUITheme
    {
        private static bool initialized;

        public static GUIStyle WindowStyle;
        public static GUIStyle HudWindowStyle;
        public static GUIStyle PanelStyle;
        public static GUIStyle HeaderStyle;
        public static GUIStyle SubHeaderStyle;
        public static GUIStyle LabelStyle;
        public static GUIStyle MutedLabelStyle;
        public static GUIStyle ValueStyle;
        public static GUIStyle ValueGoodStyle;
        public static GUIStyle ValueWarnStyle;
        public static GUIStyle ButtonStyle;
        public static GUIStyle AccentButtonStyle;
        public static GUIStyle DangerButtonStyle;
        public static GUIStyle TabActiveStyle;
        public static GUIStyle TabNormalStyle;
        public static GUIStyle TextFieldStyle;
        public static GUIStyle GodModeBadgeStyle;

        private static readonly Dictionary<string, string> InputBuffers = new Dictionary<string, string>();

        public static void EnsureInitialized()
        {
            if (initialized && WindowStyle != null && WindowStyle.normal.background != null) return;

            Texture2D bgBlack = MakeTex(new Color(0.055f, 0.055f, 0.065f, 0.96f));
            Texture2D bgHud = MakeTex(new Color(0.045f, 0.045f, 0.055f, 0.90f));
            Texture2D bgPanel = MakeTex(new Color(0.102f, 0.102f, 0.116f, 0.95f));
            Texture2D bgBtn = MakeTex(new Color(0.155f, 0.155f, 0.175f, 1.0f));
            Texture2D bgBtnHover = MakeTex(new Color(0.265f, 0.135f, 0.150f, 1.0f));
            Texture2D bgAccent = MakeTex(new Color(0.760f, 0.115f, 0.145f, 1.0f));
            Texture2D bgAccentHover = MakeTex(new Color(0.880f, 0.165f, 0.200f, 1.0f));
            Texture2D bgDanger = MakeTex(new Color(0.500f, 0.065f, 0.085f, 1.0f));
            Texture2D bgDangerHover = MakeTex(new Color(0.670f, 0.100f, 0.125f, 1.0f));
            Texture2D bgInput = MakeTex(new Color(0.038f, 0.038f, 0.046f, 1.0f));
            Texture2D bgBadge = MakeTex(new Color(0.06f, 0.06f, 0.07f, 0.85f));

            WindowStyle = new GUIStyle(GUI.skin.window);
            WindowStyle.normal.background = bgBlack;
            WindowStyle.onNormal.background = bgBlack;
            WindowStyle.normal.textColor = new Color(0.97f, 0.94f, 0.94f);
            WindowStyle.onNormal.textColor = new Color(0.97f, 0.94f, 0.94f);
            WindowStyle.fontStyle = FontStyle.Bold;
            WindowStyle.fontSize = 14;
            WindowStyle.padding = new RectOffset(12, 12, 26, 12);

            HudWindowStyle = new GUIStyle(WindowStyle);
            HudWindowStyle.normal.background = bgHud;
            HudWindowStyle.onNormal.background = bgHud;
            HudWindowStyle.fontSize = 13;
            HudWindowStyle.padding = new RectOffset(10, 10, 24, 10);

            PanelStyle = new GUIStyle(GUI.skin.box);
            PanelStyle.normal.background = bgPanel;
            PanelStyle.padding = new RectOffset(10, 10, 8, 8);
            PanelStyle.margin = new RectOffset(2, 2, 4, 4);

            HeaderStyle = new GUIStyle(GUI.skin.label);
            HeaderStyle.fontStyle = FontStyle.Bold;
            HeaderStyle.fontSize = 13;
            HeaderStyle.normal.textColor = new Color(0.96f, 0.28f, 0.30f);

            SubHeaderStyle = new GUIStyle(GUI.skin.label);
            SubHeaderStyle.fontStyle = FontStyle.Bold;
            SubHeaderStyle.fontSize = 13;
            SubHeaderStyle.normal.textColor = new Color(0.94f, 0.94f, 0.96f);

            LabelStyle = new GUIStyle(GUI.skin.label);
            LabelStyle.fontSize = 13;
            LabelStyle.normal.textColor = new Color(0.88f, 0.88f, 0.90f);

            MutedLabelStyle = new GUIStyle(GUI.skin.label);
            MutedLabelStyle.fontSize = 12;
            MutedLabelStyle.normal.textColor = new Color(0.64f, 0.62f, 0.65f);

            ValueStyle = new GUIStyle(GUI.skin.label);
            ValueStyle.fontSize = 13;
            ValueStyle.fontStyle = FontStyle.Bold;
            ValueStyle.alignment = TextAnchor.MiddleRight;
            ValueStyle.normal.textColor = new Color(0.95f, 0.95f, 0.97f);

            ValueGoodStyle = new GUIStyle(ValueStyle);
            ValueGoodStyle.normal.textColor = new Color(0.32f, 0.88f, 0.52f);

            ValueWarnStyle = new GUIStyle(ValueStyle);
            ValueWarnStyle.normal.textColor = new Color(0.98f, 0.70f, 0.26f);

            ButtonStyle = new GUIStyle(GUI.skin.button);
            ButtonStyle.normal.background = bgBtn;
            ButtonStyle.hover.background = bgBtnHover;
            ButtonStyle.active.background = bgAccent;
            ButtonStyle.normal.textColor = Color.white;
            ButtonStyle.hover.textColor = Color.white;
            ButtonStyle.fontSize = 13;
            ButtonStyle.padding = new RectOffset(10, 10, 5, 5);

            AccentButtonStyle = new GUIStyle(ButtonStyle);
            AccentButtonStyle.normal.background = bgAccent;
            AccentButtonStyle.hover.background = bgAccentHover;
            AccentButtonStyle.fontStyle = FontStyle.Bold;

            DangerButtonStyle = new GUIStyle(ButtonStyle);
            DangerButtonStyle.normal.background = bgDanger;
            DangerButtonStyle.hover.background = bgDangerHover;

            TabNormalStyle = new GUIStyle(ButtonStyle);
            TabNormalStyle.fontStyle = FontStyle.Normal;

            TabActiveStyle = new GUIStyle(AccentButtonStyle);
            TabActiveStyle.fontStyle = FontStyle.Bold;

            TextFieldStyle = new GUIStyle(GUI.skin.textField);
            TextFieldStyle.normal.background = bgInput;
            TextFieldStyle.focused.background = bgInput;
            TextFieldStyle.normal.textColor = new Color(0.97f, 0.95f, 0.95f);
            TextFieldStyle.focused.textColor = new Color(1.0f, 0.44f, 0.46f);
            TextFieldStyle.fontSize = 13;
            TextFieldStyle.padding = new RectOffset(6, 6, 4, 4);

            GodModeBadgeStyle = new GUIStyle(GUI.skin.label);
            GodModeBadgeStyle.normal.background = bgBadge;
            GodModeBadgeStyle.normal.textColor = new Color(0.96f, 0.28f, 0.30f);
            GodModeBadgeStyle.fontSize = 11;
            GodModeBadgeStyle.fontStyle = FontStyle.Bold;
            GodModeBadgeStyle.alignment = TextAnchor.MiddleCenter;
            GodModeBadgeStyle.padding = new RectOffset(6, 6, 2, 2);

            initialized = true;
        }

        public static void DrawReadoutRow(string label, string value, GUIStyle valueStyleOverride = null)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, LabelStyle);
            GUILayout.Label(value, valueStyleOverride ?? ValueStyle, GUILayout.Width(210));
            GUILayout.EndHorizontal();
        }

        public static float FloatSliderWithInput(string id, string label, float value, float min, float max, string unit, string format)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, LabelStyle, GUILayout.Width(130));

            float slided = GUILayout.HorizontalSlider(value, min, max, GUILayout.ExpandWidth(true));
            if (Mathf.Abs(slided - value) > 0.0001f)
            {
                value = slided;
                InputBuffers[id] = value.ToString(format, CultureInfo.InvariantCulture);
            }

            string buf;
            if (!InputBuffers.TryGetValue(id, out buf))
            {
                buf = value.ToString(format, CultureInfo.InvariantCulture);
                InputBuffers[id] = buf;
            }

            GUI.SetNextControlName(id);
            string edited = GUILayout.TextField(buf, TextFieldStyle, GUILayout.Width(58));
            if (edited != buf)
            {
                InputBuffers[id] = edited;
                float parsed;
                if (float.TryParse(edited, NumberStyles.Float, CultureInfo.InvariantCulture, out parsed))
                {
                    value = Mathf.Clamp(parsed, min, max);
                }
            }
            else if (GUI.GetNameOfFocusedControl() != id)
            {
                InputBuffers[id] = value.ToString(format, CultureInfo.InvariantCulture);
            }

            if (!string.IsNullOrEmpty(unit)) GUILayout.Label(unit, MutedLabelStyle, GUILayout.Width(32));
            GUILayout.EndHorizontal();
            return value;
        }

        private static Texture2D MakeTex(Color col)
        {
            Texture2D tex = new Texture2D(1, 1);
            tex.SetPixel(0, 0, col);
            tex.Apply();
            tex.hideFlags = HideFlags.HideAndDontSave;
            return tex;
        }
    }
}
