using TMPro;
using UnityEngine;

namespace Lootopia
{
    public enum LootopiaTextStyle
    {
        Title,
        Heading,
        Subheading,
        Body,
        Caption,
        Button,
        WorldPrompt
    }

    public static class LootopiaTypography
    {
        public const string FontResourcePath = "Fonts/LootopiaUI_SDF";
        public const string TitleMaterialResourcePath = "Fonts/LootopiaUI_Title";
        public const string WorldMaterialResourcePath = "Fonts/LootopiaUI_World";

        private static TMP_FontAsset cachedFont;
        private static Material cachedTitleMat;
        private static Material cachedWorldMat;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            cachedFont = null;
            cachedTitleMat = null;
            cachedWorldMat = null;
        }

        public static TMP_FontAsset PrimaryFont
        {
            get
            {
                if (cachedFont == null)
                {
                    cachedFont = Resources.Load<TMP_FontAsset>(FontResourcePath);
                    if (cachedFont == null)
                    {
                        cachedFont = TMP_Settings.defaultFontAsset;
                    }
                }
                return cachedFont;
            }
        }

        public static Material TitleMaterial
        {
            get
            {
                if (cachedTitleMat == null)
                {
                    cachedTitleMat = Resources.Load<Material>(TitleMaterialResourcePath);
                }
                return cachedTitleMat;
            }
        }

        public static Material WorldMaterial
        {
            get
            {
                if (cachedWorldMat == null)
                {
                    cachedWorldMat = Resources.Load<Material>(WorldMaterialResourcePath);
                }
                return cachedWorldMat;
            }
        }

        public static void ApplyStyle(TMP_Text text, LootopiaTextStyle style, float overrideSize = -1f)
        {
            if (text == null) return;

            var font = PrimaryFont;
            if (font != null)
            {
                text.font = font;
            }

            text.extraPadding = true;
            text.raycastTarget = false;

            switch (style)
            {
                case LootopiaTextStyle.Title:
                    text.fontSize = overrideSize > 0f ? overrideSize : 114f;
                    text.fontStyle = FontStyles.Bold;
                    text.characterSpacing = 3.5f;
                    text.lineSpacing = 4f;
                    text.textWrappingMode = TextWrappingModes.NoWrap;
                    text.overflowMode = TextOverflowModes.Overflow;
                    if (TitleMaterial != null) text.fontSharedMaterial = TitleMaterial;
                    break;

                case LootopiaTextStyle.Heading:
                    text.fontSize = overrideSize > 0f ? overrideSize : 34f;
                    text.fontStyle = FontStyles.Bold;
                    text.characterSpacing = 1.2f;
                    text.lineSpacing = 4f;
                    text.textWrappingMode = TextWrappingModes.NoWrap;
                    text.overflowMode = TextOverflowModes.Truncate;
                    break;

                case LootopiaTextStyle.Subheading:
                    text.fontSize = overrideSize > 0f ? overrideSize : 26f;
                    text.fontStyle = FontStyles.Bold;
                    text.characterSpacing = 0.6f;
                    text.lineSpacing = 5f;
                    text.textWrappingMode = TextWrappingModes.Normal;
                    text.overflowMode = TextOverflowModes.Truncate;
                    break;

                case LootopiaTextStyle.Body:
                    text.fontSize = overrideSize > 0f ? overrideSize : 22f;
                    text.fontStyle = FontStyles.Normal;
                    text.characterSpacing = 0.3f;
                    text.lineSpacing = 8f;
                    text.textWrappingMode = TextWrappingModes.Normal;
                    text.overflowMode = TextOverflowModes.Overflow;
                    break;

                case LootopiaTextStyle.Caption:
                    text.fontSize = overrideSize > 0f ? overrideSize : 19f;
                    text.fontStyle = FontStyles.Normal;
                    text.characterSpacing = 0.3f;
                    text.lineSpacing = 4f;
                    text.textWrappingMode = TextWrappingModes.Normal;
                    text.overflowMode = TextOverflowModes.Truncate;
                    break;

                case LootopiaTextStyle.Button:
                    text.fontSize = overrideSize > 0f ? overrideSize : 22f;
                    text.fontStyle = FontStyles.Bold;
                    text.characterSpacing = 0.5f;
                    text.lineSpacing = 2f;
                    text.textWrappingMode = TextWrappingModes.NoWrap;
                    text.enableAutoSizing = true;
                    text.fontSizeMax = text.fontSize;
                    text.fontSizeMin = Mathf.Max(14f, text.fontSize * 0.68f);
                    text.overflowMode = TextOverflowModes.Truncate;
                    break;

                case LootopiaTextStyle.WorldPrompt:
                    text.fontSize = overrideSize > 0f ? overrideSize : 4.2f;
                    text.fontStyle = FontStyles.Bold;
                    text.characterSpacing = 0.8f;
                    text.textWrappingMode = TextWrappingModes.NoWrap;
                    text.overflowMode = TextOverflowModes.Overflow;
                    if (WorldMaterial != null) text.fontSharedMaterial = WorldMaterial;
                    break;
            }
        }
    }
}
