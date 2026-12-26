using UnityEngine;
using UnityEngine.UI;

namespace AnomalyCorridor
{
    /// <summary>
    /// 通用运行时 UI / 材质辅助工具：
    /// 1) 解决 Unity 2022.3 / Unity 6 内置字体变动与中文显示方块问题；
    /// 2) 解决 URP / Built-in 双管线材质变粉问题；
    /// 3) 提供兼容新旧版本 Unity 的对象查找方法。
    /// </summary>
    public static class UIRuntimeHelper
    {
        private static Font _cachedFont;

        public static Font GetChineseFriendlyFont()
        {
            if (_cachedFont != null) return _cachedFont;

            // 优先从系统字体创建动态中文字体（Windows/macOS/Android 均可清晰显示中文）
            try
            {
                string[] preferredFonts =
                {
                    "Microsoft YaHei",
                    "PingFang SC",
                    "Noto Sans CJK SC",
                    "Droid Sans Fallback",
                    "SimHei",
                    "Heiti SC",
                    "Arial"
                };
                _cachedFont = Font.CreateDynamicFontFromOSFont(preferredFonts, 24);
            }
            catch
            {
                _cachedFont = null;
            }

            // 兜底：WebGL 或无系统字体时回退到 Unity 内置字体
            if (_cachedFont == null)
            {
                _cachedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
            if (_cachedFont == null)
            {
                _cachedFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
            }

            return _cachedFont;
        }

        public static Shader FindLitShader()
        {
            Shader s = Shader.Find("Universal Render Pipeline/Lit");
            if (s != null) return s;

            s = Shader.Find("Universal Render Pipeline/Simple Lit");
            if (s != null) return s;

            return Shader.Find("Standard");
        }

        public static Material CreateSafeLitMaterial(Color baseColor, float smoothness = 0.2f, Color? emission = null)
        {
            Shader shader = FindLitShader();
            Material mat = new Material(shader);

            if (mat.HasProperty("_BaseColor"))
                mat.SetColor("_BaseColor", baseColor);
            if (mat.HasProperty("_Color"))
                mat.SetColor("_Color", baseColor);
            if (mat.HasProperty("_Smoothness"))
                mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Glossiness"))
                mat.SetFloat("_Glossiness", smoothness);

            if (emission.HasValue)
            {
                mat.EnableKeyword("_EMISSION");
                if (mat.HasProperty("_EmissionColor"))
                    mat.SetColor("_EmissionColor", emission.Value);
            }

            return mat;
        }

        public static Text CreateText(
            Transform parent,
            string name,
            string content,
            int fontSize,
            Color color,
            TextAnchor alignment = TextAnchor.MiddleCenter)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            Text txt = go.GetComponent<Text>();
            txt.font = GetChineseFriendlyFont();
            txt.text = content;
            txt.fontSize = fontSize;
            txt.color = color;
            txt.alignment = alignment;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.raycastTarget = false;
            return txt;
        }

        public static Button CreateButton(
            Transform parent,
            string name,
            string label,
            Color bgColor,
            Color textColor,
            int fontSize = 24)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);

            Image img = go.GetComponent<Image>();
            img.color = bgColor;

            Button btn = go.GetComponent<Button>();
            ColorBlock colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.92f, 0.92f, 0.92f, 1f);
            colors.pressedColor = new Color(0.75f, 0.75f, 0.75f, 1f);
            colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.6f);
            btn.colors = colors;

            Text txt = CreateText(go.transform, "Label", label, fontSize, textColor);
            RectTransform txtRect = txt.rectTransform;
            txtRect.anchorMin = Vector2.zero;
            txtRect.anchorMax = Vector2.one;
            txtRect.offsetMin = new Vector2(8, 4);
            txtRect.offsetMax = new Vector2(-8, -4);

            return btn;
        }

        public static RectTransform StretchFill(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return rt;
        }

        public static T FindSceneObject<T>() where T : Object
        {
#if UNITY_2023_1_OR_NEWER
            return Object.FindFirstObjectByType<T>();
#else
            return Object.FindObjectOfType<T>();
#endif
        }
    }
}
