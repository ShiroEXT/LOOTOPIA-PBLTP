using System.Collections.Generic;
using System.IO;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace Lootopia.Editor
{
    public static class LootopiaTextOptimizer
    {
        private const string FontsDir = "Assets/Lootopia/Resources/Fonts";
        private const string PixelifyStaticDir = "Assets/Fonts/PixelifySans/static";
        private const string RegularTtfPath = PixelifyStaticDir + "/PixelifySans-Regular.ttf";
        private const string MediumTtfPath = PixelifyStaticDir + "/PixelifySans-Medium.ttf";
        private const string SemiBoldTtfPath = PixelifyStaticDir + "/PixelifySans-SemiBold.ttf";
        private const string BoldTtfPath = PixelifyStaticDir + "/PixelifySans-Bold.ttf";
        private const string FallbackSdfPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

        public const string RegularFontAssetPath = FontsDir + "/PixelifySans_Regular_SDF.asset";
        public const string MediumFontAssetPath = FontsDir + "/PixelifySans_Medium_SDF.asset";
        public const string SemiBoldFontAssetPath = FontsDir + "/PixelifySans_SemiBold_SDF.asset";
        public const string BoldFontAssetPath = FontsDir + "/PixelifySans_Bold_SDF.asset";
        public const string PrimaryFontAssetPath = MediumFontAssetPath;
        public const string TitleMatAssetPath = FontsDir + "/LootopiaUI_Title.mat";
        public const string WorldMatAssetPath = FontsDir + "/LootopiaUI_World.mat";

        // Complete ASCII + Indonesian + Lootopia UI symbols (bullets, dashes, arrows, math/currency)
        private const string PrepopulateChars =
            " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~" +
            "\u2022\u2013\u2014\u2190\u2192\u2191\u2193\u00B0\u00B1\u00D7\u00F7\u2026\u2018\u2019\u201C\u201D";

        [MenuItem("Lootopia/5. Generate High-Res SDF Font Asset")]
        public static TMP_FontAsset GenerateOrUpdateSdfFontAsset()
        {
            Directory.CreateDirectory(FontsDir);

            Shader sdfShader = Shader.Find("TextMeshPro/Distance Field");
            if (sdfShader == null) sdfShader = Shader.Find("TextMeshPro/Mobile/Distance Field");
            if (sdfShader == null)
            {
                Debug.LogError("[LootopiaTextOptimizer] TextMeshPro SDF shader not found. Import TMP Essential Resources first.");
                return null;
            }

            TMP_FontAsset fallbackFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FallbackSdfPath);

            TMP_FontAsset regularSdf = CreateSinglePixelifySdf(RegularTtfPath, RegularFontAssetPath, "PixelifySans_Regular_SDF", sdfShader, fallbackFont);
            TMP_FontAsset mediumSdf = CreateSinglePixelifySdf(MediumTtfPath, MediumFontAssetPath, "PixelifySans_Medium_SDF", sdfShader, fallbackFont);
            TMP_FontAsset semiBoldSdf = CreateSinglePixelifySdf(SemiBoldTtfPath, SemiBoldFontAssetPath, "PixelifySans_SemiBold_SDF", sdfShader, fallbackFont);
            TMP_FontAsset boldSdf = CreateSinglePixelifySdf(BoldTtfPath, BoldFontAssetPath, "PixelifySans_Bold_SDF", sdfShader, fallbackFont);

            if (regularSdf == null || mediumSdf == null || semiBoldSdf == null || boldSdf == null)
            {
                Debug.LogError("[LootopiaTextOptimizer] Failed to generate one or more Pixelify Sans SDF font assets.");
                return null;
            }

            // Wire fontWeightTable on Regular & Medium so rich-text <b> tags render with genuine Pixelify Sans Bold
            WireWeightTable(regularSdf, regularSdf, mediumSdf, semiBoldSdf, boldSdf);
            WireWeightTable(mediumSdf, regularSdf, mediumSdf, semiBoldSdf, boldSdf);
            WireWeightTable(semiBoldSdf, regularSdf, mediumSdf, semiBoldSdf, boldSdf);
            WireWeightTable(boldSdf, regularSdf, mediumSdf, semiBoldSdf, boldSdf);

            // Title & World Material Presets built from PixelifySans_Bold_SDF atlas
            Material boldBaseMat = boldSdf.material;
            CreateOrUpdatePresetMaterial(TitleMatAssetPath, boldBaseMat, sdfShader, mat =>
            {
                mat.SetFloat(ShaderUtilities.ID_FaceDilate, 0.04f);
                mat.EnableKeyword("OUTLINE_ON");
                mat.SetColor(ShaderUtilities.ID_OutlineColor, new Color(0.14f, 0.11f, 0.13f, 1f));
                mat.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.14f);
                mat.SetFloat(ShaderUtilities.ID_OutlineSoftness, 0.02f);
                mat.EnableKeyword("UNDERLAY_ON");
                mat.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(0f, 0f, 0f, 0.58f));
                mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0.65f);
                mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.65f);
                mat.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.10f);
                mat.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.28f);
            });

            CreateOrUpdatePresetMaterial(WorldMatAssetPath, boldBaseMat, sdfShader, mat =>
            {
                mat.SetFloat(ShaderUtilities.ID_FaceDilate, 0.03f);
                mat.EnableKeyword("OUTLINE_ON");
                mat.SetColor(ShaderUtilities.ID_OutlineColor, new Color(0.08f, 0.07f, 0.12f, 1f));
                mat.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.20f);
                mat.SetFloat(ShaderUtilities.ID_OutlineSoftness, 0.02f);
                mat.EnableKeyword("UNDERLAY_ON");
                mat.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(0f, 0f, 0f, 0.55f));
                mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0.4f);
                mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.4f);
                mat.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.2f);
            });

            // Set PixelifySans_Medium_SDF as project default in TMP Settings + LiberationSans SDF as global fallback
            SetDefaultTmpFont(mediumSdf, fallbackFont);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[LootopiaTextOptimizer] Created 4 Pixelify Sans SDF Font Assets (Regular, Medium, SemiBold, Bold; 2048x2048 SDFAA, 90pt, pad 9, fallback='{(fallbackFont != null ? fallbackFont.name : "none")}').");
            return mediumSdf;
        }

        private static TMP_FontAsset CreateSinglePixelifySdf(string ttfPath, string assetPath, string assetName, Shader sdfShader, TMP_FontAsset fallbackFont)
        {
            Font sourceFont = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
            if (sourceFont == null)
            {
                Debug.LogError("[LootopiaTextOptimizer] Source TTF not found at " + ttfPath);
                return null;
            }

            if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath) != null)
            {
                AssetDatabase.DeleteAsset(assetPath);
            }

            TMP_FontAsset fontAsset = TMP_FontAsset.CreateFontAsset(
                sourceFont,
                90,
                9,
                GlyphRenderMode.SDFAA,
                2048,
                2048,
                AtlasPopulationMode.Dynamic,
                true);

            fontAsset.name = assetName;

            Material baseMat = fontAsset.material;
            baseMat.name = assetName + " Material";
            baseMat.shader = sdfShader;
            baseMat.SetFloat(ShaderUtilities.ID_FaceDilate, 0.02f);
            baseMat.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.01f);
            baseMat.SetFloat(ShaderUtilities.ID_OutlineSoftness, 0.02f);
            baseMat.SetColor(ShaderUtilities.ID_OutlineColor, new Color(0.10f, 0.09f, 0.12f, 0.65f));

            fontAsset.TryAddCharacters(PrepopulateChars, out string missingChars);
            if (!string.IsNullOrEmpty(missingChars))
            {
                Debug.Log($"[LootopiaTextOptimizer] {assetName} fallback-handled chars: '{missingChars}'");
            }

            if (fallbackFont != null)
            {
                if (fontAsset.fallbackFontAssetTable == null)
                    fontAsset.fallbackFontAssetTable = new List<TMP_FontAsset>();
                if (!fontAsset.fallbackFontAssetTable.Contains(fallbackFont))
                    fontAsset.fallbackFontAssetTable.Add(fallbackFont);
            }

            if (fontAsset.atlasTexture != null)
            {
                fontAsset.atlasTexture.name = assetName + " Atlas";
                fontAsset.atlasTexture.filterMode = FilterMode.Bilinear;
            }

            AssetDatabase.CreateAsset(fontAsset, assetPath);
            if (fontAsset.atlasTexture != null) AssetDatabase.AddObjectToAsset(fontAsset.atlasTexture, fontAsset);
            if (fontAsset.material != null) AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
            EditorUtility.SetDirty(fontAsset);
            return fontAsset;
        }

        private static void WireWeightTable(TMP_FontAsset target, TMP_FontAsset reg, TMP_FontAsset med, TMP_FontAsset semi, TMP_FontAsset bold)
        {
            if (target == null || target.fontWeightTable == null || target.fontWeightTable.Length < 8) return;
            target.fontWeightTable[4].regularTypeface = reg;
            target.fontWeightTable[5].regularTypeface = med;
            target.fontWeightTable[6].regularTypeface = semi;
            target.fontWeightTable[7].regularTypeface = bold;
            EditorUtility.SetDirty(target);
        }

        private static void CreateOrUpdatePresetMaterial(string path, Material baseMat, Shader shader, System.Action<Material> configure)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(baseMat);
                mat.shader = shader;
                configure(mat);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = shader;
                mat.SetTexture(ShaderUtilities.ID_MainTex, baseMat.GetTexture(ShaderUtilities.ID_MainTex));
                mat.SetFloat(ShaderUtilities.ID_TextureWidth, baseMat.GetFloat(ShaderUtilities.ID_TextureWidth));
                mat.SetFloat(ShaderUtilities.ID_TextureHeight, baseMat.GetFloat(ShaderUtilities.ID_TextureHeight));
                mat.SetFloat(ShaderUtilities.ID_GradientScale, baseMat.GetFloat(ShaderUtilities.ID_GradientScale));
                configure(mat);
                EditorUtility.SetDirty(mat);
            }
        }

        private static void SetDefaultTmpFont(TMP_FontAsset fontAsset, TMP_FontAsset fallbackFont)
        {
            var settingsGuids = AssetDatabase.FindAssets("t:TMP_Settings");
            if (settingsGuids.Length == 0) return;
            var settingsPath = AssetDatabase.GUIDToAssetPath(settingsGuids[0]);
            var settings = AssetDatabase.LoadAssetAtPath<TMP_Settings>(settingsPath);
            if (settings == null) return;

            var so = new SerializedObject(settings);
            var prop = so.FindProperty("m_defaultFontAsset");
            if (prop != null)
            {
                prop.objectReferenceValue = fontAsset;
            }
            var fbProp = so.FindProperty("m_fallbackFontAssets");
            if (fbProp != null && fallbackFont != null)
            {
                bool found = false;
                for (int i = 0; i < fbProp.arraySize; i++)
                {
                    if (fbProp.GetArrayElementAtIndex(i).objectReferenceValue == fallbackFont) { found = true; break; }
                }
                if (!found)
                {
                    int idx = fbProp.arraySize;
                    fbProp.InsertArrayElementAtIndex(idx);
                    fbProp.GetArrayElementAtIndex(idx).objectReferenceValue = fallbackFont;
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(settings);
        }

        [MenuItem("Lootopia/6. Run Global Text Audit & Optimize")]
        public static string RunGlobalAuditAndOptimize()
        {
            TMP_FontAsset regularFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(RegularFontAssetPath);
            TMP_FontAsset mediumFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(MediumFontAssetPath);
            TMP_FontAsset semiBoldFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(SemiBoldFontAssetPath);
            TMP_FontAsset boldFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(BoldFontAssetPath);
            if (regularFont == null || mediumFont == null || semiBoldFont == null || boldFont == null)
            {
                GenerateOrUpdateSdfFontAsset();
                regularFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(RegularFontAssetPath);
                mediumFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(MediumFontAssetPath);
                semiBoldFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(SemiBoldFontAssetPath);
                boldFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(BoldFontAssetPath);
            }
            TMP_FontAsset primaryFont = mediumFont;

            string originalScenePath = EditorSceneManager.GetActiveScene().path;
            var sb = new StringBuilder();
            sb.AppendLine("=== LOOTOPIA GLOBAL TEXT AUDIT & OPTIMIZATION ===");
            sb.AppendLine($"Primary Font: {primaryFont.name} | Atlas: {primaryFont.atlasWidth}x{primaryFont.atlasHeight} | Mode: {primaryFont.atlasPopulationMode} | Shader: {primaryFont.material.shader.name}");

            int totalLegacyUi = 0;
            int totalLegacyMesh = 0;
            int totalTmp = 0;
            int totalCanvases = 0;
            int smallFontsFlagged = 0;
            int optimizedCount = 0;

            string[] scenePaths =
            {
                "Assets/Lootopia/Scenes/MainMenu.unity",
                "Assets/Lootopia/Scenes/LootopiaCity.unity"
            };

            foreach (string spath in scenePaths)
            {
                if (!File.Exists(spath)) continue;
                var scene = EditorSceneManager.OpenScene(spath, OpenSceneMode.Single);
                bool dirty = false;
                int sLegacyUi = 0, sLegacyMesh = 0, sTmp = 0, sCanvases = 0;

                foreach (var root in scene.GetRootGameObjects())
                {
                    foreach (var canvas in root.GetComponentsInChildren<Canvas>(true))
                    {
                        sCanvases++;
                        totalCanvases++;
                        var scaler = canvas.GetComponent<CanvasScaler>();
                        if (scaler != null)
                        {
                            if (scaler.uiScaleMode != CanvasScaler.ScaleMode.ScaleWithScreenSize ||
                                scaler.referenceResolution != new Vector2(1920f, 1080f) ||
                                !Mathf.Approximately(scaler.matchWidthOrHeight, 0.5f))
                            {
                                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                                scaler.referenceResolution = new Vector2(1920f, 1080f);
                                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                                scaler.matchWidthOrHeight = 0.5f;
                                dirty = true;
                                optimizedCount++;
                            }
                        }
                    }

                    foreach (var tmp in root.GetComponentsInChildren<TMP_Text>(true))
                    {
                        sTmp++;
                        totalTmp++;
                        TMP_FontAsset targetFont = ResolvePixelifyVariantForTmp(tmp, regularFont, mediumFont, semiBoldFont, boldFont);
                        if (tmp.font != targetFont)
                        {
                            tmp.font = targetFont;
                            if ((tmp.fontStyle & FontStyles.Bold) != 0 && (targetFont == boldFont || targetFont == semiBoldFont))
                            {
                                tmp.fontStyle &= ~FontStyles.Bold;
                            }
                            dirty = true;
                            optimizedCount++;
                        }
                        if (!tmp.extraPadding)
                        {
                            tmp.extraPadding = true;
                            dirty = true;
                        }
                        if (tmp is TextMeshProUGUI && tmp.fontSize < 16f)
                        {
                            smallFontsFlagged++;
                            sb.AppendLine($"  [WARN] Small fontSize ({tmp.fontSize}) on {spath}:{tmp.name}");
                        }
                    }

                    sLegacyUi += root.GetComponentsInChildren<Text>(true).Length;
                    sLegacyMesh += root.GetComponentsInChildren<TextMesh>(true).Length;
                }

                totalLegacyUi += sLegacyUi;
                totalLegacyMesh += sLegacyMesh;

                if (dirty)
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                }

                sb.AppendLine($"Scene '{Path.GetFileName(spath)}': Canvases={sCanvases}, TMP={sTmp}, LegacyUIText={sLegacyUi}, LegacyTextMesh={sLegacyMesh}");
            }

            // Audit Prefabs
            var prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Lootopia/Prefabs" });
            int prefabLegacy = 0, prefabTmp = 0;
            foreach (var pg in prefabGuids)
            {
                var ppath = AssetDatabase.GUIDToAssetPath(pg);
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(ppath);
                if (go == null) continue;
                prefabLegacy += go.GetComponentsInChildren<Text>(true).Length + go.GetComponentsInChildren<TextMesh>(true).Length;
                prefabTmp += go.GetComponentsInChildren<TMP_Text>(true).Length;
            }
            sb.AppendLine($"Prefabs ({prefabGuids.Length}): TMP={prefabTmp}, Legacy={prefabLegacy}");
            sb.AppendLine($"Summary: TotalTMP={totalTmp}, TotalLegacyUI={totalLegacyUi}, TotalLegacyMesh={totalLegacyMesh}, Canvases={totalCanvases}, SmallFonts={smallFontsFlagged}, AutoOptimized={optimizedCount}");

            if (!string.IsNullOrEmpty(originalScenePath) && File.Exists(originalScenePath))
            {
                EditorSceneManager.OpenScene(originalScenePath, OpenSceneMode.Single);
            }

            string report = sb.ToString();
            Debug.Log(report);
            return report;
        }

        private static TMP_FontAsset ResolvePixelifyVariantForTmp(
            TMP_Text tmp, TMP_FontAsset reg, TMP_FontAsset med, TMP_FontAsset semi, TMP_FontAsset bold)
        {
            string n = tmp.name.ToLowerInvariant();
            if (tmp is TextMeshPro || n.Contains("title") || n.Contains("logo") || n.Contains("header") || tmp.fontSize >= 32f)
                return bold;
            if (tmp.GetComponentInParent<Button>() != null || n.Contains("btn") || n.Contains("sub") || n.Contains("score") || n.Contains("lumen") || n.Contains("rank"))
                return semi;
            if (n.Contains("body") || n.Contains("desc") || n.Contains("note") || n.Contains("credits"))
                return reg;
            return med;
        }
    }

    public class LootopiaTextOptimizerWindow : EditorWindow
    {
        private string lastReport = "Click 'Run Global Text Audit & Optimize' to scan all Lootopia scenes and prefabs.";
        private Vector2 scrollPos;

        [MenuItem("Lootopia/7. Open Text Audit Window")]
        public static void ShowWindow()
        {
            GetWindow<LootopiaTextOptimizerWindow>("Lootopia Typography");
        }

        private void OnGUI()
        {
            GUILayout.Label("Lootopia Global Typography & SDF Optimizer", EditorStyles.boldLabel);
            GUILayout.Space(6);

            if (GUILayout.Button("1. Generate / Refresh High-Res SDF Font Asset (2048x2048)"))
            {
                LootopiaTextOptimizer.GenerateOrUpdateSdfFontAsset();
                lastReport = "Generated LootopiaUI_SDF (2048x2048 SDFAA, 90pt, padding 9) + Title & World material presets.";
            }

            if (GUILayout.Button("2. Run Global Text Audit & Optimize All Scenes"))
            {
                lastReport = LootopiaTextOptimizer.RunGlobalAuditAndOptimize();
            }

            GUILayout.Space(8);
            scrollPos = EditorGUILayout.BeginScrollView(scrollPos);
            EditorGUILayout.TextArea(lastReport, GUILayout.ExpandHeight(true));
            EditorGUILayout.EndScrollView();
        }
    }
}
