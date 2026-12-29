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
        public const string FontRegularResourcePath = "Fonts/PixelifySans_Regular_SDF";
        public const string FontMediumResourcePath = "Fonts/PixelifySans_Medium_SDF";
        public const string FontSemiBoldResourcePath = "Fonts/PixelifySans_SemiBold_SDF";
        public const string FontBoldResourcePath = "Fonts/PixelifySans_Bold_SDF";
        public const string FontResourcePath = FontMediumResourcePath;
        public const string TitleMaterialResourcePath = "Fonts/LootopiaUI_Title";
        public const string WorldMaterialResourcePath = "Fonts/LootopiaUI_World";

        private static TMP_FontAsset cachedRegular;
        private static TMP_FontAsset cachedMedium;
        private static TMP_FontAsset cachedSemiBold;
        private static TMP_FontAsset cachedBold;
        private static Material cachedTitleMat;
        private static Material cachedWorldMat;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            cachedRegular = null;
            cachedMedium = null;
            cachedSemiBold = null;
            cachedBold = null;
            cachedTitleMat = null;
            cachedWorldMat = null;
        }

        private static TMP_FontAsset LoadOrFallback(ref TMP_FontAsset cache, string resourcePath)
        {
            if (cache == null)
            {
                cache = Resources.Load<TMP_FontAsset>(resourcePath);
                if (cache == null) cache = Resources.Load<TMP_FontAsset>(FontMediumResourcePath);
                if (cache == null) cache = TMP_Settings.defaultFontAsset;
            }
            return cache;
        }

        public static TMP_FontAsset RegularFont => LoadOrFallback(ref cachedRegular, FontRegularResourcePath);
        public static TMP_FontAsset MediumFont => LoadOrFallback(ref cachedMedium, FontMediumResourcePath);
        public static TMP_FontAsset SemiBoldFont => LoadOrFallback(ref cachedSemiBold, FontSemiBoldResourcePath);
        public static TMP_FontAsset BoldFont => LoadOrFallback(ref cachedBold, FontBoldResourcePath);
        public static TMP_FontAsset PrimaryFont => MediumFont;

        public static TMP_FontAsset GetFontForStyle(LootopiaTextStyle style)
        {
            switch (style)
            {
                case LootopiaTextStyle.Title:
                case LootopiaTextStyle.Heading:
                case LootopiaTextStyle.WorldPrompt:
                    return BoldFont;
                case LootopiaTextStyle.Subheading:
                case LootopiaTextStyle.Button:
                    return SemiBoldFont;
                case LootopiaTextStyle.Caption:
                    return MediumFont;
                case LootopiaTextStyle.Body:
                default:
                    return RegularFont;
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

            var font = GetFontForStyle(style);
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
                    text.fontStyle = FontStyles.Normal;
                    text.characterSpacing = 2.5f;
                    text.lineSpacing = 4f;
                    text.textWrappingMode = TextWrappingModes.NoWrap;
                    text.overflowMode = TextOverflowModes.Overflow;
                    if (TitleMaterial != null) text.fontSharedMaterial = TitleMaterial;
                    break;

                case LootopiaTextStyle.Heading:
                    text.fontSize = overrideSize > 0f ? overrideSize : 34f;
                    text.fontStyle = FontStyles.Normal;
                    text.characterSpacing = 1.0f;
                    text.lineSpacing = 4f;
                    text.textWrappingMode = TextWrappingModes.NoWrap;
                    text.overflowMode = TextOverflowModes.Truncate;
                    break;

                case LootopiaTextStyle.Subheading:
                    text.fontSize = overrideSize > 0f ? overrideSize : 26f;
                    text.fontStyle = FontStyles.Normal;
                    text.characterSpacing = 0.5f;
                    text.lineSpacing = 5f;
                    text.textWrappingMode = TextWrappingModes.Normal;
                    text.overflowMode = TextOverflowModes.Truncate;
                    break;

                case LootopiaTextStyle.Body:
                    text.fontSize = overrideSize > 0f ? overrideSize : 22f;
                    text.fontStyle = FontStyles.Normal;
                    text.characterSpacing = 0.25f;
                    text.lineSpacing = 8f;
                    text.textWrappingMode = TextWrappingModes.Normal;
                    text.overflowMode = TextOverflowModes.Overflow;
                    break;

                case LootopiaTextStyle.Caption:
                    text.fontSize = overrideSize > 0f ? overrideSize : 19f;
                    text.fontStyle = FontStyles.Normal;
                    text.characterSpacing = 0.25f;
                    text.lineSpacing = 4f;
                    text.textWrappingMode = TextWrappingModes.Normal;
                    text.overflowMode = TextOverflowModes.Truncate;
                    break;

                case LootopiaTextStyle.Button:
                    text.fontSize = overrideSize > 0f ? overrideSize : 22f;
                    text.fontStyle = FontStyles.Normal;
                    text.characterSpacing = 0.4f;
                    text.lineSpacing = 2f;
                    text.textWrappingMode = TextWrappingModes.NoWrap;
                    text.enableAutoSizing = true;
                    text.fontSizeMax = text.fontSize;
                    text.fontSizeMin = Mathf.Max(13f, text.fontSize * 0.68f);
                    text.overflowMode = TextOverflowModes.Truncate;
                    break;

                case LootopiaTextStyle.WorldPrompt:
                    text.fontSize = overrideSize > 0f ? overrideSize : 4.2f;
                    text.fontStyle = FontStyles.Normal;
                    text.characterSpacing = 0.6f;
                    text.textWrappingMode = TextWrappingModes.NoWrap;
                    text.overflowMode = TextOverflowModes.Overflow;
                    if (WorldMaterial != null) text.fontSharedMaterial = WorldMaterial;
                    break;
            }
        }
    }
}
