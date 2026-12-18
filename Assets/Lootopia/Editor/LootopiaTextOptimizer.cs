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
        private const string SourceFontPath = "Assets/TextMesh Pro/Fonts/LiberationSans.ttf";
        public const string PrimaryFontAssetPath = FontsDir + "/LootopiaUI_SDF.asset";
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

            Font sourceFont = AssetDatabase.LoadAssetAtPath<Font>(SourceFontPath);
            if (sourceFont == null)
            {
                Debug.LogError("[LootopiaTextOptimizer] Source TTF not found at " + SourceFontPath);
                return null;
            }

            Shader sdfShader = Shader.Find("TextMeshPro/Distance Field");
            if (sdfShader == null)
            {
                sdfShader = Shader.Find("TextMeshPro/Mobile/Distance Field");
            }
            if (sdfShader == null)
            {
                Debug.LogError("[LootopiaTextOptimizer] TextMeshPro SDF shader not found. Import TMP Essential Resources first.");
                return null;
            }

            // Create clean 2048x2048 Dynamic SDFAA font asset (sampling 90pt, padding 9px)
            if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(PrimaryFontAssetPath) != null)
            {
                AssetDatabase.DeleteAsset(PrimaryFontAssetPath);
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

            fontAsset.name = "LootopiaUI_SDF";

            // Configure primary SDF material for sharp readability & subtle underlay
            Material baseMat = fontAsset.material;
            baseMat.name = "LootopiaUI_SDF Material";
            baseMat.shader = sdfShader;
            baseMat.SetFloat(ShaderUtilities.ID_FaceDilate, 0.04f);
            baseMat.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.02f);
            baseMat.SetFloat(ShaderUtilities.ID_OutlineSoftness, 0.02f);
            baseMat.SetColor(ShaderUtilities.ID_OutlineColor, new Color(0.10f, 0.09f, 0.12f, 0.70f));
            baseMat.EnableKeyword("UNDERLAY_ON");
            baseMat.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(0f, 0f, 0f, 0.45f));
            baseMat.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0.35f);
            baseMat.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.35f);
            baseMat.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.05f);
            baseMat.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.25f);

            // Pre-populate all essential glyphs so nothing is missing at startup
            fontAsset.TryAddCharacters(PrepopulateChars, out string missingChars);
            if (!string.IsNullOrEmpty(missingChars))
            {
                Debug.LogWarning($"[LootopiaTextOptimizer] Missing glyphs during prepopulate: '{missingChars}'");
            }

            // Ensure Bilinear filtering on SDF Atlas (mandatory for smooth SDF interpolation)
            if (fontAsset.atlasTexture != null)
            {
                fontAsset.atlasTexture.name = "LootopiaUI_SDF Atlas";
                fontAsset.atlasTexture.filterMode = FilterMode.Bilinear;
            }

            AssetDatabase.CreateAsset(fontAsset, PrimaryFontAssetPath);
            if (fontAsset.atlasTexture != null)
            {
                AssetDatabase.AddObjectToAsset(fontAsset.atlasTexture, fontAsset);
            }
            if (fontAsset.material != null)
            {
                AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
            }

            // Title Material Preset (crisp smooth SDF outline + warm shadow underlay)
            CreateOrUpdatePresetMaterial(TitleMatAssetPath, baseMat, sdfShader, mat =>
            {
                mat.SetFloat(ShaderUtilities.ID_FaceDilate, 0.08f);
                mat.EnableKeyword("OUTLINE_ON");
                mat.SetColor(ShaderUtilities.ID_OutlineColor, new Color(0.14f, 0.11f, 0.13f, 1f));
                mat.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.16f);
                mat.SetFloat(ShaderUtilities.ID_OutlineSoftness, 0.02f);
                mat.EnableKeyword("UNDERLAY_ON");
                mat.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(0f, 0f, 0f, 0.58f));
                mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0.65f);
                mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.65f);
                mat.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.12f);
                mat.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.30f);
            });

            // World Prompt Material Preset (high-contrast crisp SDF outline for world-space labels)
            CreateOrUpdatePresetMaterial(WorldMatAssetPath, baseMat, sdfShader, mat =>
            {
                mat.SetFloat(ShaderUtilities.ID_FaceDilate, 0.06f);
                mat.EnableKeyword("OUTLINE_ON");
                mat.SetColor(ShaderUtilities.ID_OutlineColor, new Color(0.08f, 0.07f, 0.12f, 1f));
                mat.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.22f);
                mat.SetFloat(ShaderUtilities.ID_OutlineSoftness, 0.02f);
                mat.EnableKeyword("UNDERLAY_ON");
                mat.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(0f, 0f, 0f, 0.55f));
                mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0.4f);
                mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.4f);
                mat.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.2f);
            });

            // Assign LootopiaUI_SDF as project default in TMP Settings
            SetDefaultTmpFont(fontAsset);

            EditorUtility.SetDirty(fontAsset);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[LootopiaTextOptimizer] Created {PrimaryFontAssetPath} (2048x2048 SDFAA, 90pt, pad 9, shader='{sdfShader.name}').");
            return fontAsset;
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

        private static void SetDefaultTmpFont(TMP_FontAsset fontAsset)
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
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(settings);
            }
        }

        [MenuItem("Lootopia/6. Run Global Text Audit & Optimize")]
        public static string RunGlobalAuditAndOptimize()
        {
            TMP_FontAsset primaryFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(PrimaryFontAssetPath);
            if (primaryFont == null)
            {
                primaryFont = GenerateOrUpdateSdfFontAsset();
            }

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
                        if (tmp.font != primaryFont)
                        {
                            tmp.font = primaryFont;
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
