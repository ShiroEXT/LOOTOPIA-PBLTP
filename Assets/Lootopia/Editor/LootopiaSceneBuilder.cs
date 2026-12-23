using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

namespace Lootopia.Editor
{
    public static class LootopiaSceneBuilder
    {
        private const string TilesDir = "Assets/Lootopia/Tiles";
        private const string PhysicsDir = "Assets/Lootopia/Physics";
        private const string ArtDir = "Assets/Lootopia/Art/Generated";
        private const string CityRefDir = "Assets/Lootopia/Art/CityReference";
        private const string UiRefDir = "Assets/Lootopia/Art/UIReference";
        private const string UiClickSfxPath = "Assets/Audio/SFX/SFX UI.wav";

        public const int LevelWidth = 160;
        public const float SidewalkSurfaceY = 1.0f;
        public const float RoadSurfaceY = -0.50f;
        public const float GroundSurfaceY = RoadSurfaceY;

        private static readonly string[] RequiredSortingLayers =
        {
            "Background",
            "Midground",
            "Ground",
            "Characters",
            "Foreground"
        };

        public static void EnsureSortingLayers()
        {
            var tagManagerAssets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (tagManagerAssets == null || tagManagerAssets.Length == 0) return;

            var so = new SerializedObject(tagManagerAssets[0]);
            var sortingLayersProp = so.FindProperty("m_SortingLayers");
            if (sortingLayersProp == null || !sortingLayersProp.isArray) return;

            bool changed = false;
            foreach (string layerName in RequiredSortingLayers)
            {
                bool exists = false;
                for (int i = 0; i < sortingLayersProp.arraySize; i++)
                {
                    var elem = sortingLayersProp.GetArrayElementAtIndex(i);
                    if (elem.FindPropertyRelative("name").stringValue == layerName)
                    {
                        exists = true;
                        break;
                    }
                }

                if (!exists)
                {
                    int idx = sortingLayersProp.arraySize;
                    sortingLayersProp.InsertArrayElementAtIndex(idx);
                    var newLayer = sortingLayersProp.GetArrayElementAtIndex(idx);
                    newLayer.FindPropertyRelative("name").stringValue = layerName;
                    newLayer.FindPropertyRelative("uniqueID").intValue = Mathf.Abs(layerName.GetHashCode()) + idx + 100;
                    newLayer.FindPropertyRelative("locked").boolValue = false;
                    changed = true;
                }
            }

            if (changed)
            {
                so.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.SaveAssets();
                Debug.Log("[LootopiaSceneBuilder] Sorting layers ensured: Background, Midground, Ground, Characters, Foreground.");
            }
        }

        [MenuItem("Lootopia/8. Configure City Reference Assets")]
        public static void ConfigureCityReferenceAssets()
        {
            if (!Directory.Exists(CityRefDir))
            {
                Debug.LogWarning("[LootopiaSceneBuilder] CityReference folder not found: " + CityRefDir);
                return;
            }

            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { CityRefDir });
            int updated = 0;
            foreach (string g in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(g);
                var imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp == null) continue;

                bool isBg = path.Contains("/Background/");
                bool isGround = path.Contains("/Ground/");
                bool isBldg = path.Contains("/Buildings/");

                float ppu = isBldg || isGround ? 32f : 24f;
                TextureWrapMode wrapU = (isBg || isGround) ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;

                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.spritePixelsPerUnit = ppu;
                imp.filterMode = FilterMode.Point;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.mipmapEnabled = false;
                imp.anisoLevel = 0;
                imp.npotScale = TextureImporterNPOTScale.None;
                imp.maxTextureSize = 2048;
                imp.alphaIsTransparency = true;
                imp.wrapModeU = wrapU;
                imp.wrapModeV = TextureWrapMode.Clamp;

                var settings = new TextureImporterSettings();
                imp.ReadTextureSettings(settings);
                settings.spriteAlignment = (int)SpriteAlignment.BottomCenter;
                if (isBg || isGround)
                {
                    settings.spriteMeshType = SpriteMeshType.FullRect;
                }
                imp.SetTextureSettings(settings);
                imp.SaveAndReimport();
                updated++;
            }

            Debug.Log($"[LootopiaSceneBuilder] Configured {updated} CityReference textures (Point, Uncompressed, MipMap Off).");
        }

        [MenuItem("Lootopia/9. Configure UI Reference Assets")]
        public static void ConfigureUIReferenceAssets()
        {
            if (!Directory.Exists(UiRefDir))
            {
                Debug.LogWarning("[LootopiaSceneBuilder] UIReference folder not found: " + UiRefDir);
                return;
            }

            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { UiRefDir });
            int updated = 0;
            foreach (string g in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(g);
                var imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp == null) continue;

                string file = Path.GetFileNameWithoutExtension(path);
                bool isPanelOrCard = file.StartsWith("ui_panel_") || file.StartsWith("ui_card_");
                bool isWindow = file.StartsWith("ui_window_");
                bool isHp = file.StartsWith("ui_hp_");
                bool isSliderTrack = file == "ui_slider_track";

                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.spritePixelsPerUnit = 100f / 3f; // Exact 3x integer pixel scale on 1920x1080 Canvas (refPPU=100)
                imp.filterMode = FilterMode.Point;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.mipmapEnabled = false;
                imp.anisoLevel = 0;
                imp.npotScale = TextureImporterNPOTScale.None;
                imp.maxTextureSize = 512;
                imp.alphaIsTransparency = true;
                imp.wrapMode = TextureWrapMode.Clamp;

                if (isPanelOrCard) imp.spriteBorder = new Vector4(8f, 8f, 8f, 8f);
                else if (isWindow) imp.spriteBorder = new Vector4(8f, 8f, 8f, 16f);
                else if (isHp) imp.spriteBorder = new Vector4(4f, 2f, 4f, 2f);
                else if (isSliderTrack) imp.spriteBorder = new Vector4(6f, 2f, 6f, 2f);
                else imp.spriteBorder = Vector4.zero;

                var settings = new TextureImporterSettings();
                imp.ReadTextureSettings(settings);
                settings.spriteAlignment = (int)SpriteAlignment.Center;
                settings.spriteMeshType = SpriteMeshType.FullRect;
                imp.SetTextureSettings(settings);
                imp.SaveAndReimport();
                updated++;
            }

            Debug.Log($"[LootopiaSceneBuilder] Configured {updated} UIReference textures (Pocket GUI, 3x Point, 9-slice ready).");
        }

        [MenuItem("Lootopia/10. Configure UI Audio Assets")]
        public static void ConfigureUIAudioAssets()
        {
            if (!File.Exists(UiClickSfxPath))
            {
                Debug.LogWarning("[LootopiaSceneBuilder] UI Click SFX not found at: " + UiClickSfxPath);
                return;
            }

            AssetDatabase.ImportAsset(UiClickSfxPath, ImportAssetOptions.ForceSynchronousImport);
            var imp = AssetImporter.GetAtPath(UiClickSfxPath) as AudioImporter;
            if (imp != null)
            {
                imp.loadInBackground = false;
                imp.forceToMono = false;
                var settings = imp.defaultSampleSettings;
                settings.loadType = AudioClipLoadType.DecompressOnLoad;
                settings.compressionFormat = AudioCompressionFormat.PCM;
                settings.preloadAudioData = true;
                imp.defaultSampleSettings = settings;
                imp.SaveAndReimport();
                Debug.Log("[LootopiaSceneBuilder] Configured UI Click SFX (DecompressOnLoad, PCM, preloadAudioData=true).");
            }
        }

        private static void EnsureUIClickAudioSystem()
        {
            ConfigureUIAudioAssets();
            var existing = GameObject.Find("UIClickAudioSystem");
            if (existing != null) Object.DestroyImmediate(existing);

            var audioGo = new GameObject("UIClickAudioSystem");
            var clickSys = audioGo.AddComponent<UIClickAudioSystem>();
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(UiClickSfxPath);
            var so = new SerializedObject(clickSys);
            so.FindProperty("uiClickClip").objectReferenceValue = clip;
            so.FindProperty("clickVolume").floatValue = 0.72f;
            so.FindProperty("minTriggerInterval").floatValue = 0.04f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        [MenuItem("Lootopia/2. Build City Environment")]
        public static void BuildCityEnvironment()
        {
            EnsureSortingLayers();
            ConfigureCityReferenceAssets();

            int groundLayer = LayerMask.NameToLayer("Ground");
            if (groundLayer < 0)
            {
                Debug.LogError("[LootopiaSceneBuilder] Layer 'Ground' not found. Add it first.");
                return;
            }

            Tile groundTopTile = EnsureTile("Ground_Top", $"{ArtDir}/Tiles/tile_ground_top.png", Tile.ColliderType.Grid);
            Tile groundFillTile = EnsureTile("Ground_Fill", $"{ArtDir}/Tiles/tile_ground_fill.png", Tile.ColliderType.Grid);
            Tile groundDeepTile = EnsureTile("Ground_Deep", $"{ArtDir}/Tiles/tile_ground_deep.png", Tile.ColliderType.Grid);
            EnsureNoFrictionMaterial();

            // Idempotent rebuild of Environment root
            GameObject existingEnv = GameObject.Find("Environment");
            if (existingEnv != null)
            {
                Object.DestroyImmediate(existingEnv);
            }

            var envRoot = new GameObject("Environment");

            // 1. Continuous Gameplay Road Ground Collider (Grid offset y = -1.50 => tile row 0 top sits at RoadSurfaceY = -0.50)
            var gridGo = new GameObject("Grid");
            gridGo.transform.SetParent(envRoot.transform, false);
            gridGo.transform.position = new Vector3(0f, RoadSurfaceY - 1.0f, 0f);
            var grid = gridGo.AddComponent<Grid>();
            grid.cellSize = Vector3.one;

            var groundGo = new GameObject("Ground");
            groundGo.transform.SetParent(gridGo.transform, false);
            groundGo.layer = groundLayer;
            var groundTilemap = groundGo.AddComponent<Tilemap>();
            var groundRenderer = groundGo.AddComponent<TilemapRenderer>();
            groundRenderer.sortingLayerName = "Ground";
            groundRenderer.sortingOrder = -5;
            groundRenderer.enabled = false; // Visuals handled by crisp city_sidewalk.png below

            var groundRb = groundGo.AddComponent<Rigidbody2D>();
            groundRb.bodyType = RigidbodyType2D.Static;
            var groundTmCol = groundGo.AddComponent<TilemapCollider2D>();
            var groundCompCol = groundGo.AddComponent<CompositeCollider2D>();
            groundCompCol.geometryType = CompositeCollider2D.GeometryType.Polygons;
            groundTmCol.compositeOperation = Collider2D.CompositeOperation.Merge;

            groundTilemap.ClearAllTiles();
            for (int x = 0; x < LevelWidth; x++)
            {
                groundTilemap.SetTile(new Vector3Int(x, 0, 0), groundTopTile);
                groundTilemap.SetTile(new Vector3Int(x, -1, 0), groundFillTile);
                groundTilemap.SetTile(new Vector3Int(x, -2, 0), groundFillTile);
                groundTilemap.SetTile(new Vector3Int(x, -3, 0), groundDeepTile);
                groundTilemap.SetTile(new Vector3Int(x, -4, 0), groundDeepTile);
            }
            groundTilemap.RefreshAllTiles();
            groundTmCol.ProcessTilemapChanges();
            groundCompCol.GenerateGeometry();

            // Visual Smooth Sidewalk (decorative environment only, no grid overlay) & Flat Asphalt Road
            var sidewalkGo = new GameObject("CitySidewalk");
            sidewalkGo.transform.SetParent(envRoot.transform, false);
            sidewalkGo.transform.position = new Vector3(LevelWidth * 0.5f, -0.5f, 0f);
            var swSr = sidewalkGo.AddComponent<SpriteRenderer>();
            swSr.sprite = LoadSprite($"{CityRefDir}/Ground/city_sidewalk.png");
            swSr.drawMode = SpriteDrawMode.Tiled;
            swSr.size = new Vector2(LevelWidth + 20f, 48f / 32f);
            swSr.sortingLayerName = "Ground";
            swSr.sortingOrder = 0;

            var roadFillGo = new GameObject("AsphaltRoadBase");
            roadFillGo.transform.SetParent(envRoot.transform, false);
            roadFillGo.transform.position = new Vector3(LevelWidth * 0.5f, -1.90f, 0f);
            var roadSr = roadFillGo.AddComponent<SpriteRenderer>();
            roadSr.sprite = CreateSolidWhiteSprite();
            roadSr.color = new Color(0.212f, 0.224f, 0.239f, 1f);
            roadSr.drawMode = SpriteDrawMode.Simple;
            roadFillGo.transform.localScale = new Vector3(LevelWidth + 20f, 3.2f, 1f);
            roadSr.sortingLayerName = "Ground";
            roadSr.sortingOrder = -1;

            var roadDashesGo = new GameObject("RoadLaneDashes");
            roadDashesGo.transform.SetParent(envRoot.transform, false);
            roadDashesGo.transform.position = new Vector3(LevelWidth * 0.5f, -0.95f, 0f);
            var roadDashesSr = roadDashesGo.AddComponent<SpriteRenderer>();
            roadDashesSr.sprite = LoadSprite($"{ArtDir}/Urban/urban_road_markings.png");
            roadDashesSr.drawMode = SpriteDrawMode.Tiled;
            roadDashesSr.size = new Vector2(LevelWidth + 20f, 8f / 32f);
            roadDashesSr.sortingLayerName = "Ground";
            roadDashesSr.sortingOrder = 2;

            var roadInfraRoot = new GameObject("RoadAndCurbInfrastructure");
            roadInfraRoot.transform.SetParent(envRoot.transform, false);
            BuildStreetGroundInfrastructure(roadInfraRoot.transform);

            // 2. Background Layer (Seamless Sky, Single Sun, Clouds, Distant City Skyline)
            var bgRoot = new GameObject("Background");
            bgRoot.transform.SetParent(envRoot.transform, false);
            float centerX = LevelWidth * 0.5f;
            float bgWidth = LevelWidth + 80f;

            CreateParallaxSprite(bgRoot.transform, "Sky", $"{ArtDir}/Urban/urban_bg_sky.png",
                new Vector3(centerX, -1.75f, 0f), new Vector2(bgWidth, 270f / 24f), "Background", 0, 0.95f, 0f, 1.25f);
            CreateParallaxSprite(bgRoot.transform, "Sun", $"{ArtDir}/Urban/urban_bg_sun.png",
                new Vector3(16.5f, 8.35f, 0f), new Vector2(96f / 24f, 96f / 24f), "Background", 1, 0.96f, 0f, 1f);
            CreateParallaxSprite(bgRoot.transform, "Clouds", $"{CityRefDir}/Background/city_bg_clouds.png",
                new Vector3(centerX, 7.35f, 0f), new Vector2(bgWidth, 92f / 24f), "Background", 5, 0.85f, 0f, 1f);
            CreateParallaxSprite(bgRoot.transform, "DistantSkyline", $"{CityRefDir}/Background/city_bg_skyline.png",
                new Vector3(centerX, 0.95f, 0f), new Vector2(bgWidth, 158f / 24f), "Background", 15, 0.62f, 0f, 1.15f);

            // 3. Midground Layer (Proportionally Scaled City Buildings & Sidewalk Props)
            var midRoot = new GameObject("Midground");
            midRoot.transform.SetParent(envRoot.transform, false);
            BuildMidgroundScenery(midRoot.transform);

            // 4. Foreground Layer (Clean unobstructed road edge - no sawtooth silhouettes)
            var fgRoot = new GameObject("Foreground");
            fgRoot.transform.SetParent(envRoot.transform, false);
            BuildForegroundScenery(fgRoot.transform);

            // 5. Horizontal World Bounds
            var boundsRoot = new GameObject("Bounds");
            boundsRoot.transform.SetParent(envRoot.transform, false);
            CreateWall(boundsRoot.transform, "LeftWall", new Vector3(0.5f, 4f, 0f), new Vector2(1f, 20f), groundLayer);
            CreateWall(boundsRoot.transform, "RightWall", new Vector3(LevelWidth - 0.5f, 4f, 0f), new Vector2(1f, 20f), groundLayer);

            // 6. PlayerSpawn directly on the asphalt road plane (RoadSurfaceY = -0.50)
            var spawnGo = new GameObject("PlayerSpawn");
            spawnGo.transform.SetParent(envRoot.transform, false);
            spawnGo.transform.position = new Vector3(6.0f, RoadSurfaceY, 0f);

            // 6b. BossSpawnPoint on the road surface inside Boss Arena facing Dragon_EastPlaza
            var bossSpawnGo = new GameObject("BossSpawnPoint");
            bossSpawnGo.transform.SetParent(envRoot.transform, false);
            bossSpawnGo.transform.position = LootopiaRules.DefaultBossSpawnPos;

            // 7. Configure Main Camera & Global Light 2D (Dungeon Slasher Side-View Framing)
            var mainCam = GameObject.Find("Main Camera");
            if (mainCam != null)
            {
                mainCam.transform.position = new Vector3(13.0f, 3.85f, -10f);
                var cam = mainCam.GetComponent<Camera>();
                if (cam != null)
                {
                    cam.orthographic = true;
                    cam.orthographicSize = 5.0f;
                    cam.clearFlags = CameraClearFlags.SolidColor;
                    cam.backgroundColor = new Color(0.47f, 0.61f, 0.78f, 1f);
                    EditorUtility.SetDirty(cam);
                }

                // Hybrid rendering: disable low-res UpscaleRenderTexture so HD smooth backgrounds
                // render at native screen resolution while 32-PPU Point sprites remain razor sharp.
                var ppc = mainCam.GetComponent<PixelPerfectCamera>();
                if (ppc != null)
                {
                    ppc.assetsPPU = 32;
                    ppc.refResolutionX = 640;
                    ppc.refResolutionY = 360;
                    ppc.gridSnapping = PixelPerfectCamera.GridSnapping.None;
                    ppc.enabled = false;
                    EditorUtility.SetDirty(ppc);
                }

                var urp = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
                if (urp != null)
                {
                    urp.renderScale = 1f;
                    urp.msaaSampleCount = 1;
                    urp.upscalingFilter = UpscalingFilterSelection.Auto;
                    EditorUtility.SetDirty(urp);
                }

                var camFollow = mainCam.GetComponent<CameraFollow2D>();
                if (camFollow != null)
                {
                    var so = new SerializedObject(camFollow);
                    so.FindProperty("minX").floatValue = 1f;
                    so.FindProperty("maxX").floatValue = LevelWidth - 1f;
                    so.FindProperty("minY").floatValue = -2.5f;
                    so.FindProperty("maxY").floatValue = 14f;
                    so.FindProperty("lockVerticalToGround").boolValue = true;
                    so.FindProperty("fixedCameraY").floatValue = 3.85f;
                    so.FindProperty("baseOrthoSize").floatValue = 5.0f;
                    so.FindProperty("bossMaxOrthoSize").floatValue = 6.2f;
                    so.FindProperty("bossEngageRange").floatValue = 13.5f;
                    so.FindProperty("deadZoneX").floatValue = 1.1f;
                    so.FindProperty("lookAhead").floatValue = 2.4f;
                    so.FindProperty("smoothTime").floatValue = 0.14f;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            var globalLight = GameObject.Find("Global Light 2D")?.GetComponent<Light2D>();
            if (globalLight != null)
            {
                globalLight.lightType = Light2D.LightType.Global;
                globalLight.color = new Color(1f, 0.97f, 0.92f, 1f);
                globalLight.intensity = 0.95f;
                ApplyAllSortingLayersToLight(globalLight);
                EditorUtility.SetDirty(globalLight);
            }

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log($"[LootopiaSceneBuilder] Horizontal Side-Scrolling Environment built ({LevelWidth} continuous ground tiles).");
        }

        private static void BuildStreetGroundInfrastructure(Transform parent)
        {
            Sprite crosswalk = LoadSprite($"{ArtDir}/Urban/urban_crosswalk.png");
            Sprite stormDrain = LoadSprite($"{ArtDir}/Urban/urban_storm_drain.png");
            Sprite manhole = LoadSprite($"{ArtDir}/Urban/urban_manhole.png");
            Sprite parkingBay = LoadSprite($"{ArtDir}/Urban/urban_parking_bay.png");
            Sprite bollard = LoadSprite($"{ArtDir}/Urban/urban_bollard.png");

            float[] crosswalkX = { 22.0f, 57.2f, 109.2f, 136.2f };
            for (int i = 0; i < crosswalkX.Length; i++)
            {
                CreateProp(parent, $"Crosswalk_{i}", crosswalk, crosswalkX[i], -1.46f, "Ground", 3);
            }

            float[] drainX = { 8.5f, 26.5f, 44.5f, 65.5f, 84.0f, 102.0f, 122.0f, 142.5f, 156.0f };
            for (int i = 0; i < drainX.Length; i++)
            {
                CreateProp(parent, $"StormDrain_{i}", stormDrain, drainX[i], 0.04f, "Ground", 2);
            }

            float[] manholeX = { 13.0f, 34.0f, 49.0f, 70.5f, 92.0f, 117.5f, 146.0f };
            for (int i = 0; i < manholeX.Length; i++)
            {
                CreateProp(parent, $"Manhole_{i}", manhole, manholeX[i], -0.45f, "Ground", 2);
            }

            CreateProp(parent, "ParkingBay_Midtown", parkingBay, 78.2f, 0.36f, "Ground", 1);
            CreateProp(parent, "ParkingBay_East", parkingBay, 131.8f, 0.36f, "Ground", 1);

            float[] bollardX = { 20.0f, 24.0f, 29.8f, 32.8f, 55.0f, 59.2f, 107.2f, 111.2f, 134.2f, 138.2f };
            for (int i = 0; i < bollardX.Length; i++)
            {
                CreateProp(parent, $"CurbBollard_{i}", bollard, bollardX[i], 0.31f, "Ground", 4);
            }
        }

        private static void BuildMidgroundScenery(Transform parent)
        {
            // Front-Row City Buildings (scaled 1.40x - 1.50x so doors & stories fit Julian realistically)
            Sprite bldgSakura = LoadSprite($"{CityRefDir}/Buildings/city_bldg_01_sakura_cafe.png");
            Sprite bldgGear = LoadSprite($"{CityRefDir}/Buildings/city_bldg_02_gear_shop.png");
            Sprite bldgGuild = LoadSprite($"{CityRefDir}/Buildings/city_bldg_03_lootopia_guild.png");
            Sprite bldgArcade = LoadSprite($"{CityRefDir}/Buildings/city_bldg_04_arcade_shop.png");
            Sprite bldgClinic = LoadSprite($"{CityRefDir}/Buildings/city_bldg_05_heart_clinic.png");

            // Back-Row Multi-Story Urban Buildings & Rooftop Billboards
            Sprite backPurple = LoadSprite($"{ArtDir}/Urban/urban_back_apt_purple.png");
            Sprite backOffice = LoadSprite($"{ArtDir}/Urban/urban_back_office_teal.png");
            Sprite backCream = LoadSprite($"{ArtDir}/Urban/urban_back_tower_cream.png");
            Sprite backBillboard = LoadSprite($"{ArtDir}/Urban/urban_back_rooftop_billboard.png");

            // Street Infrastructure & Urban Props
            Sprite lamp = LoadSprite($"{ArtDir}/Urban/urban_streetlamp.png");
            Sprite utilityPole = LoadSprite($"{ArtDir}/Urban/urban_utility_pole.png");
            Sprite overheadWires = LoadSprite($"{ArtDir}/Urban/urban_overhead_wires.png");
            Sprite trafficLight = LoadSprite($"{ArtDir}/Urban/urban_traffic_light.png");
            Sprite streetSign = LoadSprite($"{ArtDir}/Urban/urban_street_sign.png");
            Sprite barricade = LoadSprite($"{ArtDir}/Urban/urban_barricade.png");
            Sprite busStop = LoadSprite($"{ArtDir}/Urban/urban_bus_stop.png");
            Sprite bench = LoadSprite($"{ArtDir}/Urban/urban_bench.png");
            Sprite trashBin = LoadSprite($"{ArtDir}/Urban/urban_trash_bin.png");
            Sprite mailbox = LoadSprite($"{ArtDir}/Urban/urban_mailbox.png");
            Sprite infoBoard = LoadSprite($"{ArtDir}/Urban/urban_info_board.png");
            Sprite electricBox = LoadSprite($"{ArtDir}/Urban/urban_electric_box.png");
            Sprite atm = LoadSprite($"{ArtDir}/Urban/urban_atm.png");
            Sprite vending = LoadSprite($"{ArtDir}/Urban/urban_vending.png");
            Sprite scooter = LoadSprite($"{ArtDir}/Urban/urban_scooter.png");
            Sprite bicycle = LoadSprite($"{ArtDir}/Urban/urban_bicycle.png");
            Sprite shadeTree = LoadSprite($"{ArtDir}/Urban/urban_shade_tree.png");

            // Selective Cafe & Marketplace Props
            Sprite stall = LoadSprite($"{ArtDir}/Props/prop_market_stall.png");
            Sprite crate = LoadSprite($"{ArtDir}/Props/prop_crate.png");
            Sprite menuSmall = LoadSprite($"{CityRefDir}/Props/city_prop_05.png");
            Sprite menuEasel = LoadSprite($"{CityRefDir}/Props/city_prop_06.png");

            // =======================================================================
            // ROW 0 (BACK ROW SKYLINE, sortingOrder -7..-4): Multi-story buildings + utility grid
            // =======================================================================
            const float backScale = 1.24f;
            Sprite[] backCycle = { backPurple, backOffice, backCream, backOffice, backPurple, backCream };
            float bx = 3.5f;
            int backIdx = 0;
            while (bx < LevelWidth - 2.0f)
            {
                Sprite bsp = backCycle[backIdx % backCycle.Length];
                float w = (bsp != null ? bsp.bounds.size.x : 3.75f) * backScale;
                int order = (backIdx % 2 == 0) ? -7 : -6;
                CreateProp(parent, $"BackBuilding_{backIdx}", bsp, bx, SidewalkSurfaceY, "Midground", order, backScale);

                if (bsp == backPurple && (backIdx == 4 || backIdx == 16 || backIdx == 28))
                {
                    CreateProp(parent, $"RooftopBillboard_{backIdx}", backBillboard, bx, SidewalkSurfaceY + 6.72f, "Midground", -5, 1.05f);
                }

                float step = (backIdx % 3 == 2) ? w + 0.9f : w - 0.2f;
                bx += step;
                backIdx++;
            }

            // Utility poles & continuous overhead catenary power lines
            float[] poleX = { 4.5f, 19.5f, 34.5f, 49.5f, 64.5f, 79.5f, 94.5f, 109.5f, 124.5f, 139.5f, 154.5f };
            for (int i = 0; i < poleX.Length; i++)
            {
                CreateProp(parent, $"UtilityPole_{i}", utilityPole, poleX[i], SidewalkSurfaceY, "Midground", -4, 1.20f);
            }

            var wiresGo = new GameObject("OverheadPowerCables");
            wiresGo.transform.SetParent(parent, false);
            wiresGo.transform.position = new Vector3(79.5f, 5.72f, 0f);
            var wiresSr = wiresGo.AddComponent<SpriteRenderer>();
            wiresSr.sprite = overheadWires;
            wiresSr.drawMode = SpriteDrawMode.Tiled;
            wiresSr.size = new Vector2(150.0f, 24f / 32f);
            wiresSr.sortingLayerName = "Midground";
            wiresSr.sortingOrder = -4;

            // =======================================================================
            // ROW 1 (FRONT ROW DISTRICT BLOCKS, sortingOrder 0..6): Proportionally scaled vs Julian
            // Scales: GearShop 1.50x, HeartClinic 1.48x, ArcadeShop 1.48x, GuildHQ 1.42x, SakuraCafe 1.40x
            // =======================================================================

            // West City Barrier
            CreateProp(parent, "Barricade_West", barricade, 1.3f, SidewalkSurfaceY, "Midground", 5);
            CreateProp(parent, "StreetSign_Start", streetSign, 2.7f, SidewalkSurfaceY, "Midground", 4);

            // --- BLOCK 1: DOWNTOWN FINANCIAL & GUILD CORE (x = 3.2 .. 55.0) ---
            CreateBuilding(parent, "GearShop_West", bldgGear, 5.4f, SidewalkSurfaceY, 0, null, 1.50f);
            CreateProp(parent, "TrashBin_West", trashBin, 7.78f, SidewalkSurfaceY, "Midground", 5);

            CreateBuilding(parent, "HeartClinic_West", bldgClinic, 10.6f, SidewalkSurfaceY, 0, null, 1.48f);
            CreateProp(parent, "Vending_WestClinic", vending, 13.4f, SidewalkSurfaceY, "Midground", 4);
            CreateProp(parent, "ElectricBox_West", electricBox, 14.5f, SidewalkSurfaceY, "Midground", 4);

            CreateBuilding(parent, "ArcadeShop_West", bldgArcade, 17.4f, SidewalkSurfaceY, 0, null, 1.48f);

            // Intersection 1 (Crosswalk @ x = 22.0)
            CreateProp(parent, "TrafficLight_1", trafficLight, 20.2f, SidewalkSurfaceY, "Midground", 5, 1.10f);
            CreateProp(parent, "Mailbox_Downtown", mailbox, 23.6f, SidewalkSurfaceY, "Midground", 4);
            CreateProp(parent, "UrbanTree_Downtown", shadeTree, 24.8f, SidewalkSurfaceY, "Midground", 4, 1.15f);

            // Central Lootopia Guild & Crypto Merchant Hub
            CreateProp(parent, "ATM_Guild", atm, 26.1f, SidewalkSurfaceY, "Midground", 4);
            CreateBuilding(parent, "LootopiaGuild_HQ", bldgGuild, 29.8f, SidewalkSurfaceY, 1, null, 1.42f);
            CreateProp(parent, "MarketStall_Merchant", stall, 34.8f, SidewalkSurfaceY, "Midground", 3, 1.10f);
            CreateProp(parent, "Crate_Market", crate, 36.9f, SidewalkSurfaceY, "Midground", 5);

            CreateBuilding(parent, "SakuraCafe_Downtown", bldgSakura, 42.2f, SidewalkSurfaceY, 0, null, 1.40f);
            CreateProp(parent, "CafeMenu_Small", menuSmall, 38.0f, SidewalkSurfaceY, "Midground", 5);
            CreateProp(parent, "CafeMenu_Easel", menuEasel, 47.1f, SidewalkSurfaceY, "Midground", 5);

            CreateProp(parent, "Bench_Downtown", bench, 48.4f, SidewalkSurfaceY, "Midground", 4);
            CreateProp(parent, "BusStop_Downtown", busStop, 51.4f, SidewalkSurfaceY, "Midground", 4, 1.05f);
            CreateProp(parent, "TrashBin_BusDowntown", trashBin, 53.5f, SidewalkSurfaceY, "Midground", 5);
            CreateProp(parent, "StreetSign_Downtown", streetSign, 54.3f, SidewalkSurfaceY, "Midground", 4);

            // Intersection 2 (Crosswalk @ x = 57.2)
            CreateProp(parent, "TrafficLight_2", trafficLight, 55.2f, SidewalkSurfaceY, "Midground", 5, 1.10f);
            CreateProp(parent, "InfoBoard_Midtown", infoBoard, 59.0f, SidewalkSurfaceY, "Midground", 4);

            // --- BLOCK 2: MIDTOWN COMMERCIAL & TRANSIT STRIP (x = 60.0 .. 107.0) ---
            CreateBuilding(parent, "GearShop_Mid", bldgGear, 62.6f, SidewalkSurfaceY, 0, null, 1.50f);
            CreateProp(parent, "Vending_Mid", vending, 65.4f, SidewalkSurfaceY, "Midground", 4);

            CreateBuilding(parent, "SakuraCafe_Mid", bldgSakura, 70.6f, SidewalkSurfaceY, 0, null, 1.40f);
            CreateProp(parent, "CafeMenu_Mid", menuEasel, 75.5f, SidewalkSurfaceY, "Midground", 5);

            // Midtown Scooter & Bicycle Parking Pocket + Formal Shade Tree
            CreateProp(parent, "Scooter_Midtown", scooter, 77.4f, 0.84f, "Ground", 5);
            CreateProp(parent, "Bicycle_Midtown", bicycle, 79.0f, 0.84f, "Ground", 5);
            CreateProp(parent, "UrbanTree_Midtown", shadeTree, 80.6f, SidewalkSurfaceY, "Midground", 4, 1.15f);

            CreateBuilding(parent, "HeartClinic_Mid", bldgClinic, 83.8f, SidewalkSurfaceY, 0, null, 1.48f);
            CreateProp(parent, "ElectricBox_Mid", electricBox, 86.6f, SidewalkSurfaceY, "Midground", 4);

            CreateBuilding(parent, "LootopiaGuild_Mid", bldgGuild, 90.2f, SidewalkSurfaceY, 1, null, 1.42f);
            CreateProp(parent, "ATM_Midtown", atm, 93.7f, SidewalkSurfaceY, "Midground", 4);
            CreateProp(parent, "Bench_Midtown", bench, 95.3f, SidewalkSurfaceY, "Midground", 4);

            CreateBuilding(parent, "ArcadeShop_Mid", bldgArcade, 98.8f, SidewalkSurfaceY, 0, null, 1.48f);
            CreateProp(parent, "TrashBin_Mid", trashBin, 101.5f, SidewalkSurfaceY, "Midground", 5);

            CreateProp(parent, "BusStop_Midtown", busStop, 104.2f, SidewalkSurfaceY, "Midground", 4, 1.05f);
            CreateProp(parent, "TrashBin_BusMid", trashBin, 106.4f, SidewalkSurfaceY, "Midground", 5);

            // Intersection 3 (Crosswalk @ x = 109.2)
            CreateProp(parent, "TrafficLight_3", trafficLight, 107.4f, SidewalkSurfaceY, "Midground", 5, 1.10f);
            CreateProp(parent, "Mailbox_Midtown", mailbox, 110.8f, SidewalkSurfaceY, "Midground", 4);
            CreateProp(parent, "UrbanTree_EastTransit", shadeTree, 112.0f, SidewalkSurfaceY, "Midground", 4, 1.15f);

            // --- BLOCK 3: EAST ARCADE, CAFE & TERMINAL DISTRICT (x = 113.0 .. 158.7) ---
            CreateBuilding(parent, "GearShop_East", bldgGear, 115.6f, SidewalkSurfaceY, 0, null, 1.50f);
            CreateProp(parent, "InfoBoard_East", infoBoard, 119.0f, SidewalkSurfaceY, "Midground", 4);

            CreateBuilding(parent, "SakuraCafe_East", bldgSakura, 124.4f, SidewalkSurfaceY, 0, null, 1.40f);
            CreateProp(parent, "CafeMenu_East", menuEasel, 129.3f, SidewalkSurfaceY, "Midground", 5);

            // East Parking Pocket
            CreateProp(parent, "Bicycle_East", bicycle, 131.0f, 0.84f, "Ground", 5);
            CreateProp(parent, "Scooter_East", scooter, 132.6f, 0.84f, "Ground", 5);

            // Intersection 4 (Crosswalk @ x = 136.2)
            CreateProp(parent, "TrafficLight_4", trafficLight, 134.4f, SidewalkSurfaceY, "Midground", 5, 1.10f);
            CreateProp(parent, "ElectricBox_East", electricBox, 137.8f, SidewalkSurfaceY, "Midground", 4);

            CreateBuilding(parent, "HeartClinic_East", bldgClinic, 140.8f, SidewalkSurfaceY, 0, null, 1.48f);
            CreateProp(parent, "Bench_East", bench, 143.9f, SidewalkSurfaceY, "Midground", 4);

            CreateBuilding(parent, "LootopiaGuild_East", bldgGuild, 148.0f, SidewalkSurfaceY, 1, null, 1.42f);
            CreateProp(parent, "ATM_East", atm, 151.5f, SidewalkSurfaceY, "Midground", 4);

            CreateBuilding(parent, "ArcadeShop_Terminal", bldgArcade, 154.6f, SidewalkSurfaceY, 0, null, 1.48f);
            CreateProp(parent, "Vending_Terminal", vending, 157.3f, SidewalkSurfaceY, "Midground", 4);
            CreateProp(parent, "UrbanTree_Gate", shadeTree, 158.0f, SidewalkSurfaceY, "Midground", 4, 1.15f);
            CreateProp(parent, "Barricade_East", barricade, 158.7f, SidewalkSurfaceY, "Midground", 5);

            // Modern LED Streetlamps with soft warm Light2D spaced cleanly between scaled buildings
            float[] lampPositions =
            {
                8.32f, 15.0f, 26.8f, 37.4f, 47.4f, 54.0f, 65.8f, 76.0f, 81.2f,
                87.0f, 96.2f, 102.0f, 113.0f, 119.8f, 129.8f, 138.4f, 144.8f, 152.0f
            };
            for (int i = 0; i < lampPositions.Length; i++)
            {
                CreateLamp(parent, new Vector3(lampPositions[i], SidewalkSurfaceY, 0f), lamp, i, 1.15f);
            }
        }

        private static void BuildForegroundScenery(Transform parent)
        {
            // Intentionally clean: keep lower asphalt edge flat, straight, and unobstructed (no sawtooth curb/bushes)
        }

        [MenuItem("Lootopia/3. Build Main Menu UI")]
        public static void BuildMainMenuUI()
        {
            EnsureSortingLayers();

            GameObject existingWorld = GameObject.Find("MainMenuCityBackdrop");
            if (existingWorld != null) Object.DestroyImmediate(existingWorld);

            GameObject existingCanvas = GameObject.Find("MainMenuCanvas");
            if (existingCanvas != null) Object.DestroyImmediate(existingCanvas);

            GameObject existingEs = GameObject.Find("EventSystem");
            if (existingEs != null) Object.DestroyImmediate(existingEs);

            ConfigureUIReferenceAssets();

            TMP_FontAsset primaryFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(LootopiaTextOptimizer.PrimaryFontAssetPath);
            if (primaryFont == null) primaryFont = LootopiaTextOptimizer.GenerateOrUpdateSdfFontAsset();
            Material titleMat = AssetDatabase.LoadAssetAtPath<Material>(LootopiaTextOptimizer.TitleMatAssetPath);

            // UI Sprites (Pocket GUI theme identical to gameplay)
            Sprite panelCream = LoadSprite($"{UiRefDir}/ui_panel_cream.png");
            Sprite panelNavy = LoadSprite($"{UiRefDir}/ui_panel_navy.png");
            Sprite cardPeach = LoadSprite($"{UiRefDir}/ui_card_peach.png");
            Sprite cardCream = LoadSprite($"{UiRefDir}/ui_card_cream.png");
            Sprite cardCyan = LoadSprite($"{UiRefDir}/ui_card_cyan.png");
            Sprite panelMint = LoadSprite($"{UiRefDir}/ui_panel_mint.png");
            Sprite panelCyan = LoadSprite($"{UiRefDir}/ui_panel_cyan.png");
            if (cardCream == null) cardCream = panelCream;
            if (cardPeach == null) cardPeach = panelCream;
            if (cardCyan == null) cardCyan = panelCyan;
            Sprite panelBerry = LoadSprite($"{UiRefDir}/ui_panel_berry.png");
            Sprite panelOrange = LoadSprite($"{UiRefDir}/ui_panel_orange.png");
            Sprite panelTeal = LoadSprite($"{UiRefDir}/ui_panel_teal.png");
            Sprite panelGrey = LoadSprite($"{UiRefDir}/ui_panel_grey.png");
            Sprite panelGold = LoadSprite($"{UiRefDir}/ui_panel_gold.png");
            Sprite iconSettings = LoadSprite($"{UiRefDir}/ui_icon_settings.png");
            Sprite iconEdu = LoadSprite($"{UiRefDir}/ui_icon_edu.png");
            Sprite iconExit = LoadSprite($"{UiRefDir}/ui_icon_exit.png");
            Sprite iconLumen = LoadSprite($"{ArtDir}/UI/icon_lumen.png");

            Color inkDark = new Color32(34, 30, 66, 255);
            Color inkLight = new Color32(255, 254, 230, 255);
            Color accentGold = new Color32(248, 211, 134, 255);

            // 1. Configure Main Camera (2D side-view matching LootopiaCity framing with open pastel sky above)
            var mainCam = GameObject.Find("Main Camera");
            if (mainCam != null)
            {
                mainCam.transform.position = new Vector3(0.4f, 3.65f, -10f);
                var cam = mainCam.GetComponent<Camera>();
                if (cam != null)
                {
                    cam.orthographic = true;
                    cam.orthographicSize = 5.6f;
                    cam.clearFlags = CameraClearFlags.SolidColor;
                    cam.backgroundColor = new Color(0.47f, 0.61f, 0.78f, 1f);
                    EditorUtility.SetDirty(cam);
                }
            }

            // 2. Build Real Lootopia City Diorama Background (NO gameplay HUD, exact city assets & proportions)
            var worldRoot = new GameObject("MainMenuCityBackdrop");
            var ambientCtrl = worldRoot.AddComponent<MainMenuAmbient>();

            // Sky + Sun + Drifting Clouds + Distant Skyline
            var sky = CreateProp(worldRoot.transform, "Sky", LoadSprite($"{ArtDir}/Urban/urban_bg_sky.png"), 0.4f, -3.5f, "Background", -20, 1.0f);
            if (sky != null)
            {
                var sr = sky.GetComponent<SpriteRenderer>();
                sr.drawMode = SpriteDrawMode.Tiled;
                sr.size = new Vector2(44f, 18f);
            }
            CreateProp(worldRoot.transform, "Sun", LoadSprite($"{ArtDir}/Urban/urban_bg_sun.png"), 6.4f, 7.6f, "Background", -18, 1.35f);

            var cloudSprite = LoadSprite($"{CityRefDir}/Background/city_bg_clouds.png");
            var cloudList = new System.Collections.Generic.List<Transform>();
            float[] cloudX = { -8.5f, 1.8f, 9.6f };
            float[] cloudY = { 7.8f, 8.2f, 7.4f };
            float[] cloudScale = { 0.85f, 1.05f, 0.78f };
            for (int i = 0; i < cloudX.Length; i++)
            {
                var c = CreateProp(worldRoot.transform, $"Cloud_{i}", cloudSprite, cloudX[i], cloudY[i], "Background", -16, cloudScale[i]);
                if (c != null) cloudList.Add(c.transform);
            }

            var skyline = CreateProp(worldRoot.transform, "Skyline", LoadSprite($"{CityRefDir}/Background/city_bg_skyline.png"), 0.4f, 0.2f, "Background", -14, 1.0f);
            if (skyline != null)
            {
                var sr = skyline.GetComponent<SpriteRenderer>();
                sr.drawMode = SpriteDrawMode.Tiled;
                sr.size = new Vector2(34f, sr.sprite != null ? sr.sprite.bounds.size.y : 5f);
            }

            // Back-Row Multi-Story Pastel Buildings + Overhead Power Grid
            const float backScale = 1.24f;
            Sprite backPurple = LoadSprite($"{ArtDir}/Urban/urban_back_apt_purple.png");
            Sprite backOffice = LoadSprite($"{ArtDir}/Urban/urban_back_office_teal.png");
            Sprite backCream = LoadSprite($"{ArtDir}/Urban/urban_back_tower_cream.png");
            Sprite backBillboard = LoadSprite($"{ArtDir}/Urban/urban_back_rooftop_billboard.png");
            Sprite[] backCycle = { backPurple, backOffice, backCream, backPurple, backOffice, backCream };
            float bx = -10.5f;
            for (int i = 0; i < backCycle.Length; i++)
            {
                CreateProp(worldRoot.transform, $"BackTower_{i}", backCycle[i], bx, SidewalkSurfaceY, "Midground", (i % 2 == 0) ? -7 : -6, backScale);
                if (i == 3)
                {
                    CreateProp(worldRoot.transform, "RooftopBillboard", backBillboard, bx, SidewalkSurfaceY + 6.72f, "Midground", -5, 1.05f);
                }
                bx += 4.2f;
            }

            Sprite utilityPole = LoadSprite($"{ArtDir}/Urban/urban_utility_pole.png");
            CreateProp(worldRoot.transform, "UtilityPole_L", utilityPole, -6.2f, SidewalkSurfaceY, "Midground", -4, 1.20f);
            CreateProp(worldRoot.transform, "UtilityPole_R", utilityPole, 6.8f, SidewalkSurfaceY, "Midground", -4, 1.20f);

            var wiresGo = new GameObject("OverheadPowerCables");
            wiresGo.transform.SetParent(worldRoot.transform, false);
            wiresGo.transform.position = new Vector3(0.4f, 5.72f, 0f);
            var wiresSr = wiresGo.AddComponent<SpriteRenderer>();
            wiresSr.sprite = LoadSprite($"{ArtDir}/Urban/urban_overhead_wires.png");
            wiresSr.drawMode = SpriteDrawMode.Tiled;
            wiresSr.size = new Vector2(30f, 24f / 32f);
            wiresSr.sortingLayerName = "Midground";
            wiresSr.sortingOrder = -4;

            // Continuous Smooth Sidewalk & Asphalt Road Plane (identical to LootopiaCity!)
            var sidewalkGo = new GameObject("CitySidewalk");
            sidewalkGo.transform.SetParent(worldRoot.transform, false);
            sidewalkGo.transform.position = new Vector3(0.4f, -0.5f, 0f);
            var swSr = sidewalkGo.AddComponent<SpriteRenderer>();
            swSr.sprite = LoadSprite($"{CityRefDir}/Ground/city_sidewalk.png");
            swSr.drawMode = SpriteDrawMode.Tiled;
            swSr.size = new Vector2(36f, swSr.sprite != null ? swSr.sprite.bounds.size.y : 1.5f);
            swSr.sortingLayerName = "Ground";
            swSr.sortingOrder = 0;

            var roadFill = new GameObject("AsphaltRoadBase");
            roadFill.transform.SetParent(worldRoot.transform, false);
            roadFill.transform.position = new Vector3(0.4f, -1.90f, 0f);
            var roadSr = roadFill.AddComponent<SpriteRenderer>();
            roadSr.sprite = CreateSolidWhiteSprite();
            roadSr.color = new Color(0.212f, 0.224f, 0.239f, 1f);
            roadFill.transform.localScale = new Vector3(38f, 3.2f, 1f);
            roadSr.sortingLayerName = "Ground";
            roadSr.sortingOrder = -1;

            var roadDashes = new GameObject("RoadLaneDashes");
            roadDashes.transform.SetParent(worldRoot.transform, false);
            roadDashes.transform.position = new Vector3(0.4f, -0.95f, 0f);
            var dashSr = roadDashes.AddComponent<SpriteRenderer>();
            dashSr.sprite = LoadSprite($"{ArtDir}/Urban/urban_road_markings.png");
            dashSr.drawMode = SpriteDrawMode.Tiled;
            dashSr.size = new Vector2(36f, 8f / 32f);
            dashSr.sortingLayerName = "Ground";
            dashSr.sortingOrder = 2;

            CreateProp(worldRoot.transform, "Crosswalk_Hero", LoadSprite($"{ArtDir}/Urban/urban_crosswalk.png"), -0.8f, -1.16f, "Ground", 3, 0.92f);
            CreateProp(worldRoot.transform, "Manhole_Hero", LoadSprite($"{ArtDir}/Urban/urban_manhole.png"), 4.2f, -1.22f, "Ground", 3, 1.0f);

            // Hero Front-Row City Storefronts (exact gameplay proportions!)
            CreateProp(worldRoot.transform, "Bldg_GearShop", LoadSprite($"{CityRefDir}/Buildings/city_bldg_02_gear_shop.png"), -7.8f, SidewalkSurfaceY, "Midground", 0, 1.50f);
            CreateProp(worldRoot.transform, "Bldg_HeartClinic", LoadSprite($"{CityRefDir}/Buildings/city_bldg_05_heart_clinic.png"), -2.7f, SidewalkSurfaceY, "Midground", 0, 1.48f);
            CreateProp(worldRoot.transform, "Bldg_LootopiaGuild", LoadSprite($"{CityRefDir}/Buildings/city_bldg_03_lootopia_guild.png"), 2.4f, SidewalkSurfaceY, "Midground", 1, 1.42f);
            CreateProp(worldRoot.transform, "Bldg_SakuraCafe", LoadSprite($"{CityRefDir}/Buildings/city_bldg_01_sakura_cafe.png"), 8.6f, SidewalkSurfaceY, "Midground", 0, 1.40f);

            // Street Props framing the city block cleanly
            CreateProp(worldRoot.transform, "MarketStall", LoadSprite($"{ArtDir}/Props/prop_market_stall.png"), 3.25f, SidewalkSurfaceY, "Midground", 3, 1.08f);
            CreateProp(worldRoot.transform, "Vending_Left", LoadSprite($"{ArtDir}/Urban/urban_vending.png"), -5.1f, SidewalkSurfaceY, "Midground", 4);
            CreateProp(worldRoot.transform, "ATM_Guild", LoadSprite($"{ArtDir}/Urban/urban_atm.png"), -0.85f, SidewalkSurfaceY, "Midground", 4);
            CreateProp(worldRoot.transform, "Mailbox", LoadSprite($"{ArtDir}/Urban/urban_mailbox.png"), -0.15f, SidewalkSurfaceY, "Midground", 4);
            CreateProp(worldRoot.transform, "UrbanTree", LoadSprite($"{ArtDir}/Urban/urban_shade_tree.png"), 10.6f, SidewalkSurfaceY, "Midground", 4, 1.15f);
            CreateProp(worldRoot.transform, "Bench", LoadSprite($"{ArtDir}/Urban/urban_bench.png"), 7.1f, SidewalkSurfaceY, "Midground", 4);
            CreateProp(worldRoot.transform, "CafeMenu", LoadSprite($"{CityRefDir}/Props/city_prop_06.png"), 11.4f, SidewalkSurfaceY, "Midground", 5);
            CreateProp(worldRoot.transform, "TrafficLight", LoadSprite($"{ArtDir}/Urban/urban_traffic_light.png"), -1.75f, SidewalkSurfaceY, "Midground", 5, 1.10f);

            // Streetlamps with soft feathered warm ambient glow halos (persisted PNG asset, no hard squares!)
            Sprite lampSprite = LoadSprite($"{ArtDir}/Urban/urban_streetlamp.png");
            Sprite glowSprite = EnsureMenuSoftGlowSprite();
            float[] lampX = { -4.4f, 0.9f, 7.65f };
            var glowList = new System.Collections.Generic.List<SpriteRenderer>();
            for (int i = 0; i < lampX.Length; i++)
            {
                CreateProp(worldRoot.transform, $"Lamp_{i}", lampSprite, lampX[i], SidewalkSurfaceY, "Midground", 5, 1.15f);
                var glowGo = new GameObject($"LampGlow_{i}");
                glowGo.transform.SetParent(worldRoot.transform, false);
                glowGo.transform.position = new Vector3(lampX[i], SidewalkSurfaceY + 2.85f, 0f);
                glowGo.transform.localScale = new Vector3(2.4f, 2.4f, 1f);
                var gsr = glowGo.AddComponent<SpriteRenderer>();
                gsr.sprite = glowSprite;
                gsr.color = new Color(1f, 0.90f, 0.56f, 0.28f);
                gsr.sortingLayerName = "Midground";
                gsr.sortingOrder = 6;
                glowList.Add(gsr);
            }

            // Characters: New Main Character centered in open foreground between Left Nav & Right Leaderboard + Merchant NPC at stall
            ConfigureNewPlayerSprites();
            Sprite[] playerIdleSprites = LoadIndexedSprites("Assets/Sprites/Characters/Player/Sprites/Idle/player_idle_", 5);
            Sprite julian0 = playerIdleSprites.Length > 0 ? playerIdleSprites[0] : LoadSprite($"{ArtDir}/Characters/julian_idle_0.png");
            var julianGo = CreateProp(worldRoot.transform, "Julian_MenuHero", julian0, 0.25f, RoadSurfaceY, "Characters", 5, 1.12f);
            var julianSr = julianGo != null ? julianGo.GetComponent<SpriteRenderer>() : null;

            Sprite merch0 = LoadSprite($"{ArtDir}/Characters/npc_merchant_0.png");
            Sprite merch1 = LoadSprite($"{ArtDir}/Characters/npc_merchant_1.png");
            var merchGo = CreateProp(worldRoot.transform, "Merchant_MenuNPC", merch0, 3.25f, SidewalkSurfaceY, "Characters", 4, 1.0f);
            var merchSr = merchGo != null ? merchGo.GetComponent<SpriteRenderer>() : null;
            if (merchSr != null) merchSr.flipX = true;

            // Gentle floating pastel city ambient motes
            var moteList = new System.Collections.Generic.List<Transform>();
            Color[] moteColors = { new Color(0.98f, 0.84f, 0.54f, 0.72f), new Color(0.55f, 0.92f, 0.88f, 0.70f), new Color(1f, 0.72f, 0.82f, 0.68f) };
            Vector2[] moteCoords =
            {
                new Vector2(-2.2f, 2.1f), new Vector2(0.6f, 3.8f), new Vector2(3.1f, 2.6f),
                new Vector2(4.9f, 4.1f), new Vector2(6.5f, 2.3f), new Vector2(8.0f, 3.6f),
                new Vector2(1.4f, 1.5f), new Vector2(-4.0f, 3.4f)
            };
            for (int i = 0; i < moteCoords.Length; i++)
            {
                var mg = new GameObject($"AmbientMote_{i}");
                mg.transform.SetParent(worldRoot.transform, false);
                mg.transform.position = new Vector3(moteCoords[i].x, moteCoords[i].y, 0f);
                mg.transform.localScale = new Vector3(0.24f, 0.24f, 1f);
                var msr = mg.AddComponent<SpriteRenderer>();
                msr.sprite = glowSprite;
                msr.color = moteColors[i % moteColors.Length];
                msr.sortingLayerName = "Characters";
                msr.sortingOrder = 10;
                moteList.Add(mg.transform);
            }

            // 3. Build Main Menu Canvas (1920x1080 responsive, Left-Anchored Logo + EXACTLY 4 Buttons)
            var canvasGo = new GameObject("MainMenuCanvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = false;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            scaler.referencePixelsPerUnit = 100f;
            canvasGo.AddComponent<GraphicRaycaster>();
            var menuCtrl = canvasGo.AddComponent<MainMenuController>();
            canvasGo.AddComponent<MainMenuMusicPlayer>();

            // Soft horizontal gradient left scrim (no hard vertical edge across city!)
            var leftWash = new GameObject("LeftBackdropScrim");
            leftWash.transform.SetParent(canvasGo.transform, false);
            var lwRt = leftWash.AddComponent<RectTransform>();
            lwRt.anchorMin = new Vector2(0f, 0f);
            lwRt.anchorMax = new Vector2(0f, 1f);
            lwRt.offsetMin = Vector2.zero;
            lwRt.offsetMax = new Vector2(720f, 0f);
            var lwImg = leftWash.AddComponent<Image>();
            lwImg.sprite = EnsureMenuLeftGradientSprite();
            lwImg.color = Color.white;
            lwImg.raycastTarget = false;

            // Prominent LOOTOPIA Logo Container (top-left, responsive across 1920x1080 / 1600x900 / 1366x768)
            var logoGroup = new GameObject("LogoContainer");
            logoGroup.transform.SetParent(canvasGo.transform, false);
            var lgRt = logoGroup.AddComponent<RectTransform>();
            lgRt.anchorMin = new Vector2(0f, 1f);
            lgRt.anchorMax = new Vector2(0f, 1f);
            lgRt.pivot = new Vector2(0f, 1f);
            lgRt.anchoredPosition = new Vector2(56f, -52f);
            lgRt.sizeDelta = new Vector2(560f, 186f);

            var bannerGo = new GameObject("TitleBanner");
            bannerGo.transform.SetParent(logoGroup.transform, false);
            var banRt = bannerGo.AddComponent<RectTransform>();
            banRt.anchorMin = new Vector2(0f, 1f);
            banRt.anchorMax = new Vector2(1f, 1f);
            banRt.offsetMin = new Vector2(0f, -124f);
            banRt.offsetMax = Vector2.zero;
            var banImg = bannerGo.AddComponent<Image>();
            banImg.sprite = panelNavy;
            banImg.type = Image.Type.Sliced;

            var titleTmp = CreateTmpTextObject(bannerGo.transform, "Title", "LOOTOPIA", primaryFont,
                LootopiaTextStyle.Title, 62f, accentGold, TextAlignmentOptions.Center,
                new Vector2(0.5f, 0.5f), new Vector2(400f, 96f));
            if (titleMat != null) titleTmp.fontSharedMaterial = titleMat;
            titleTmp.textWrappingMode = TextWrappingModes.NoWrap;

            var crystalList = new System.Collections.Generic.List<RectTransform>();
            for (int i = 0; i < 2; i++)
            {
                var cGo = new GameObject(i == 0 ? "LumenCrystal_L" : "LumenCrystal_R");
                cGo.transform.SetParent(bannerGo.transform, false);
                var crt = cGo.AddComponent<RectTransform>();
                crt.anchorMin = new Vector2(i == 0 ? 0f : 1f, 0.5f);
                crt.anchorMax = new Vector2(i == 0 ? 0f : 1f, 0.5f);
                crt.anchoredPosition = new Vector2(i == 0 ? 40f : -40f, 0f);
                crt.sizeDelta = new Vector2(42f, 42f);
                var cImg = cGo.AddComponent<Image>();
                cImg.sprite = iconLumen;
                cImg.preserveAspect = true;
                cImg.raycastTarget = false;
                crystalList.Add(crt);
            }

            var subGo = new GameObject("SubtitleStrip");
            subGo.transform.SetParent(logoGroup.transform, false);
            var subRt = subGo.AddComponent<RectTransform>();
            subRt.anchorMin = new Vector2(0f, 0f);
            subRt.anchorMax = new Vector2(1f, 0f);
            subRt.offsetMin = new Vector2(14f, 0f);
            subRt.offsetMax = new Vector2(-14f, 50f);
            var subImg = subGo.AddComponent<Image>();
            subImg.sprite = cardPeach;
            subImg.type = Image.Type.Sliced;

            var subTmp = CreateTmpTextObject(subGo.transform, "Subtitle",
                "Berburu Monster  •  Jual Material  •  Belajar Kripto",
                primaryFont, LootopiaTextStyle.Caption, 20f, inkDark, TextAlignmentOptions.Center,
                new Vector2(0.5f, 0.5f), new Vector2(510f, 38f));
            subTmp.textWrappingMode = TextWrappingModes.NoWrap;
            subTmp.enableAutoSizing = true;
            subTmp.fontSizeMin = 14f;
            subTmp.fontSizeMax = 20f;

            // Left Button Stack — EXACTLY 4 MAIN BUTTONS (PLAY, SETTINGS, CREDITS, EXIT)
            var btnStack = new GameObject("MainMenuButtons");
            btnStack.transform.SetParent(canvasGo.transform, false);
            var bsRt = btnStack.AddComponent<RectTransform>();
            bsRt.anchorMin = new Vector2(0f, 0.5f);
            bsRt.anchorMax = new Vector2(0f, 0.5f);
            bsRt.pivot = new Vector2(0f, 0.5f);
            bsRt.anchoredPosition = new Vector2(76f, -94f);
            bsRt.sizeDelta = new Vector2(396f, 380f);

            Button playBtn = CreateMenuButton(btnStack.transform, "PlayButton", "PLAY",
                primaryFont, panelMint, inkDark, new Vector2(0.5f, 0.87f), new Vector2(396f, 82f), null);
            Button settingsBtn = CreateMenuButton(btnStack.transform, "SettingsButton", "SETTINGS",
                primaryFont, panelOrange, inkLight, new Vector2(0.5f, 0.61f), new Vector2(396f, 68f), iconSettings);
            Button creditsBtn = CreateMenuButton(btnStack.transform, "CreditsButton", "CREDITS",
                primaryFont, panelCyan, inkDark, new Vector2(0.5f, 0.37f), new Vector2(396f, 68f), iconEdu);
            Button quitBtn = CreateMenuButton(btnStack.transform, "QuitButton", "EXIT",
                primaryFont, panelBerry, inkLight, new Vector2(0.5f, 0.13f), new Vector2(396f, 68f), iconExit);

            // --- EMBEDDED OFFLINE LEADERBOARD PANEL (Right Side, part of Main Menu composition) ---
            var lbPanelGo = new GameObject("OfflineLeaderboardPanel");
            lbPanelGo.transform.SetParent(canvasGo.transform, false);
            var lbRt = lbPanelGo.AddComponent<RectTransform>();
            lbRt.anchorMin = new Vector2(1f, 0.5f);
            lbRt.anchorMax = new Vector2(1f, 0.5f);
            lbRt.pivot = new Vector2(1f, 0.5f);
            lbRt.anchoredPosition = new Vector2(-34f, 18f);
            lbRt.sizeDelta = new Vector2(476f, 670f);
            var lbBg = lbPanelGo.AddComponent<Image>();
            lbBg.sprite = panelCream;
            lbBg.type = Image.Type.Sliced;
            var lbCg = lbPanelGo.AddComponent<CanvasGroup>();
            lbCg.alpha = 1f;

            var lbHdrGo = new GameObject("LeaderboardHeader");
            lbHdrGo.transform.SetParent(lbPanelGo.transform, false);
            var lbHdrRt = lbHdrGo.AddComponent<RectTransform>();
            lbHdrRt.anchorMin = new Vector2(0f, 1f); lbHdrRt.anchorMax = new Vector2(1f, 1f);
            lbHdrRt.offsetMin = new Vector2(14f, -72f); lbHdrRt.offsetMax = new Vector2(-14f, -14f);
            var lbHdrImg = lbHdrGo.AddComponent<Image>();
            lbHdrImg.sprite = panelGold;
            lbHdrImg.type = Image.Type.Sliced;

            var lbTitleTmp = CreateTmpTextObject(lbHdrGo.transform, "LeaderboardTitle", "OFFLINE LEADERBOARD",
                primaryFont, LootopiaTextStyle.Subheading, 23f, inkDark, TextAlignmentOptions.Center,
                new Vector2(0.5f, 0.5f), new Vector2(420f, 40f));
            lbTitleTmp.textWrappingMode = TextWrappingModes.NoWrap;
            lbTitleTmp.enableAutoSizing = true;
            lbTitleTmp.fontSizeMin = 16f;
            lbTitleTmp.fontSizeMax = 23f;

            // Column Header Strip (Rank | Nickname | Final Lumen)
            var lbColStrip = new GameObject("ColumnHeader");
            lbColStrip.transform.SetParent(lbPanelGo.transform, false);
            var lbColRt = lbColStrip.AddComponent<RectTransform>();
            lbColRt.anchorMin = new Vector2(0f, 1f); lbColRt.anchorMax = new Vector2(1f, 1f);
            lbColRt.offsetMin = new Vector2(18f, -110f); lbColRt.offsetMax = new Vector2(-18f, -80f);
            var lbColImg = lbColStrip.AddComponent<Image>();
            lbColImg.sprite = panelNavy;
            lbColImg.type = Image.Type.Sliced;

            var lbColRankTmp = CreateTmpTextObject(lbColStrip.transform, "ColRank", "Rank", primaryFont,
                LootopiaTextStyle.Caption, 15.5f, accentGold, TextAlignmentOptions.Center, new Vector2(0.09f, 0.5f), new Vector2(60f, 24f));
            var lbColNickTmp = CreateTmpTextObject(lbColStrip.transform, "ColNick", "Nickname", primaryFont,
                LootopiaTextStyle.Caption, 15.5f, inkLight, TextAlignmentOptions.MidlineLeft, new Vector2(0.44f, 0.5f), new Vector2(210f, 24f));
            var lbColLumenTmp = CreateTmpTextObject(lbColStrip.transform, "ColLumen", "Final Lumen", primaryFont,
                LootopiaTextStyle.Caption, 15.5f, accentGold, TextAlignmentOptions.MidlineRight, new Vector2(0.82f, 0.5f), new Vector2(140f, 24f));

            // 10 Offline Leaderboard Rows Container
            var lbRowsRoot = new GameObject("LeaderboardRows");
            lbRowsRoot.transform.SetParent(lbPanelGo.transform, false);
            var lbRowsRt = lbRowsRoot.AddComponent<RectTransform>();
            lbRowsRt.anchorMin = new Vector2(0f, 1f); lbRowsRt.anchorMax = new Vector2(1f, 1f);
            lbRowsRt.offsetMin = new Vector2(18f, -576f); lbRowsRt.offsetMax = new Vector2(-18f, -118f);

            var lbRowGos = new GameObject[10];
            var lbRowImgs = new Image[10];
            var lbRankTmps = new TextMeshProUGUI[10];
            var lbNickTmps = new TextMeshProUGUI[10];
            var lbScoreTmps = new TextMeshProUGUI[10];

            Sprite whitePx = CreateSolidWhiteSprite();
            for (int i = 0; i < 10; i++)
            {
                float top = -i * 45.5f;
                var rowGo = new GameObject($"Row_{i + 1}");
                rowGo.transform.SetParent(lbRowsRoot.transform, false);
                var rrt = rowGo.AddComponent<RectTransform>();
                rrt.anchorMin = new Vector2(0f, 1f); rrt.anchorMax = new Vector2(1f, 1f);
                rrt.offsetMin = new Vector2(0f, top - 41f); rrt.offsetMax = new Vector2(0f, top);
                var rImg = rowGo.AddComponent<Image>();
                rImg.sprite = whitePx;
                rImg.color = (i % 2 == 0) ? new Color32(255, 249, 235, 255) : new Color32(240, 234, 248, 255);

                var rk = CreateTmpTextObject(rowGo.transform, "Rank", $"{i + 1}", primaryFont,
                    LootopiaTextStyle.Body, 17.5f, inkDark, TextAlignmentOptions.Center, new Vector2(0.09f, 0.5f), new Vector2(56f, 34f));
                var nk = CreateTmpTextObject(rowGo.transform, "Nick", "-", primaryFont,
                    LootopiaTextStyle.Body, 18f, inkDark, TextAlignmentOptions.MidlineLeft, new Vector2(0.44f, 0.5f), new Vector2(215f, 34f));
                nk.textWrappingMode = TextWrappingModes.NoWrap;
                nk.overflowMode = TextOverflowModes.Ellipsis;
                var sc = CreateTmpTextObject(rowGo.transform, "Score", "0", primaryFont,
                    LootopiaTextStyle.Button, 17.5f, inkDark, TextAlignmentOptions.MidlineRight, new Vector2(0.82f, 0.5f), new Vector2(140f, 34f));
                sc.textWrappingMode = TextWrappingModes.NoWrap;

                rowGo.SetActive(false);
                lbRowGos[i] = rowGo;
                lbRowImgs[i] = rImg;
                lbRankTmps[i] = rk;
                lbNickTmps[i] = nk;
                lbScoreTmps[i] = sc;
            }
            lbRowsRoot.SetActive(false);

            // Empty State Card
            var lbStateBox = new GameObject("LeaderboardStateBox");
            lbStateBox.transform.SetParent(lbPanelGo.transform, false);
            var lbStRt = lbStateBox.AddComponent<RectTransform>();
            lbStRt.anchorMin = new Vector2(0f, 1f); lbStRt.anchorMax = new Vector2(1f, 1f);
            lbStRt.offsetMin = new Vector2(22f, -430f); lbStRt.offsetMax = new Vector2(-22f, -156f);
            var lbStImg = lbStateBox.AddComponent<Image>();
            lbStImg.sprite = cardCyan;
            lbStImg.type = Image.Type.Sliced;

            var lbStateTmp = CreateTmpTextObject(lbStateBox.transform, "StateText",
                "Offline Leaderboard masih kosong.\nSelesaikan satu permainan untuk mencatat skor!",
                primaryFont, LootopiaTextStyle.Body, 19f, inkDark, TextAlignmentOptions.Center,
                new Vector2(0.5f, 0.5f), new Vector2(390f, 220f));

            // Footer: RESET LEADERBOARD button (opens YES/CANCEL confirmation dialog)
            Button lbResetBtn = CreateMenuButton(lbPanelGo.transform, "ResetLeaderboardBtn", "RESET LEADERBOARD",
                primaryFont, cardPeach, inkDark, new Vector2(0.5f, 0.056f), new Vector2(340f, 44f), null, 17f);

            // Version Badge (bottom-right)
            var verGo = new GameObject("VersionBadge");
            verGo.transform.SetParent(canvasGo.transform, false);
            var verRt = verGo.AddComponent<RectTransform>();
            verRt.anchorMin = new Vector2(1f, 0f);
            verRt.anchorMax = new Vector2(1f, 0f);
            verRt.offsetMin = new Vector2(-210f, 20f);
            verRt.offsetMax = new Vector2(-20f, 60f);
            var verImg = verGo.AddComponent<Image>();
            verImg.sprite = panelNavy;
            verImg.type = Image.Type.Sliced;
            var verTmp = CreateTmpTextObject(verGo.transform, "VersionLabel", "Lootopia v2.2",
                primaryFont, LootopiaTextStyle.Caption, 18f, inkLight, TextAlignmentOptions.Center,
                new Vector2(0.5f, 0.5f), new Vector2(170f, 32f));

            // --- SETTINGS SUBMENU (Tabbed: [Audio & Tampilan] | [Controller]) ---
            var setOverlay = CreateSubmenuBackdrop(canvasGo.transform, "MainMenuSettingsOverlay");
            var setWin = CreateSubmenuWindow(setOverlay.transform, "MainMenuSettingsPanel", panelCream, new Vector2(740f, 760f));
            var setHeader = CreateSubmenuHeader(setWin.transform, panelOrange, "PENGATURAN", primaryFont, inkDark, out var setTitleTmp);

            Button setTabGenBtn = CreateMenuButton(setWin.transform, "SettingsTabGeneralBtn", "Audio & Tampilan",
                primaryFont, panelTeal, inkLight, new Vector2(0.265f, 0.855f), new Vector2(330f, 48f), null, 20f);
            Button setTabPadBtn = CreateMenuButton(setWin.transform, "SettingsTabControllerBtn", "Controller",
                primaryFont, panelCream, inkDark, new Vector2(0.735f, 0.855f), new Vector2(330f, 48f), null, 20f);

            var setGenRoot = new GameObject("GeneralTabContent");
            setGenRoot.transform.SetParent(setWin.transform, false);
            var setGenRt = setGenRoot.AddComponent<RectTransform>();
            setGenRt.anchorMin = Vector2.zero; setGenRt.anchorMax = Vector2.one;
            setGenRt.offsetMin = Vector2.zero; setGenRt.offsetMax = Vector2.zero;

            // Language Card
            var langCard = CreateSubmenuCard(setGenRoot.transform, "LanguageCard", cardCyan, -246f, -148f);
            var langHeadTmp = CreateTmpTextObject(langCard.transform, "LangHeading", "BAHASA / LANGUAGE",
                primaryFont, LootopiaTextStyle.Subheading, 20f, inkDark, TextAlignmentOptions.Center,
                new Vector2(0.5f, 0.78f), new Vector2(580f, 28f));
            Button langIdBtn = CreateMenuButton(langCard.transform, "LangIdBtn", "Indonesia",
                primaryFont, panelTeal, inkLight, new Vector2(0.27f, 0.33f), new Vector2(270f, 46f), null, 20f);
            Button langEnBtn = CreateMenuButton(langCard.transform, "LangEnBtn", "English",
                primaryFont, panelCream, inkDark, new Vector2(0.73f, 0.33f), new Vector2(270f, 46f), null, 20f);

            // Audio Card
            var audCard = CreateSubmenuCard(setGenRoot.transform, "AudioCard", cardPeach, -414f, -258f);
            var volLabelTmp = CreateTmpTextObject(audCard.transform, "VolLabel", "Volume Utama: 70%",
                primaryFont, LootopiaTextStyle.Subheading, 20f, inkDark, TextAlignmentOptions.Center,
                new Vector2(0.5f, 0.84f), new Vector2(580f, 28f));

            var slGo = new GameObject("VolumeSlider");
            slGo.transform.SetParent(audCard.transform, false);
            var slRt = slGo.AddComponent<RectTransform>();
            slRt.anchorMin = new Vector2(0f, 1f); slRt.anchorMax = new Vector2(1f, 1f);
            slRt.offsetMin = new Vector2(28f, -80f); slRt.offsetMax = new Vector2(-28f, -50f);
            var slBg = slGo.AddComponent<Image>(); slBg.sprite = panelNavy; slBg.type = Image.Type.Sliced;

            var fArea = new GameObject("FillArea"); fArea.transform.SetParent(slGo.transform, false);
            var faRt = fArea.AddComponent<RectTransform>(); faRt.anchorMin = Vector2.zero; faRt.anchorMax = Vector2.one;
            faRt.offsetMin = new Vector2(6f, 6f); faRt.offsetMax = new Vector2(-6f, -6f);
            var fGo = new GameObject("Fill"); fGo.transform.SetParent(fArea.transform, false);
            var fRt = fGo.AddComponent<RectTransform>(); fRt.anchorMin = Vector2.zero; fRt.anchorMax = Vector2.one; fRt.sizeDelta = Vector2.zero;
            var fImg = fGo.AddComponent<Image>(); fImg.sprite = panelMint; fImg.type = Image.Type.Sliced;

            var hArea = new GameObject("HandleSlideArea"); hArea.transform.SetParent(slGo.transform, false);
            var haRt = hArea.AddComponent<RectTransform>(); haRt.anchorMin = Vector2.zero; haRt.anchorMax = Vector2.one;
            haRt.offsetMin = new Vector2(14f, 0f); haRt.offsetMax = new Vector2(-14f, 0f);
            var hGo = new GameObject("Handle"); hGo.transform.SetParent(hArea.transform, false);
            var hRt = hGo.AddComponent<RectTransform>(); hRt.sizeDelta = new Vector2(30f, 38f);
            var hImg = hGo.AddComponent<Image>(); hImg.sprite = panelGold; hImg.type = Image.Type.Sliced;

            var volSlider = slGo.AddComponent<Slider>();
            volSlider.minValue = 0f; volSlider.maxValue = 1f; volSlider.value = 0.7f;
            volSlider.fillRect = fRt; volSlider.handleRect = hRt; volSlider.targetGraphic = hImg;

            Button sfxToggleBtn = CreateMenuButton(audCard.transform, "SfxToggleBtn", "Efek Suara (SFX): AKTIF",
                primaryFont, panelMint, inkDark, new Vector2(0.5f, 0.22f), new Vector2(560f, 46f), null, 20f);

            // Display Card (REAL working Fullscreen, Resolution & Graphics Quality)
            var dispCard = CreateSubmenuCard(setGenRoot.transform, "DisplayCard", cardCream, -654f, -426f);
            var dispHeadTmp = CreateTmpTextObject(dispCard.transform, "DispHeading", "TAMPILAN",
                primaryFont, LootopiaTextStyle.Subheading, 20f, inkDark, TextAlignmentOptions.Center,
                new Vector2(0.5f, 0.89f), new Vector2(580f, 26f));
            Button fsToggleBtn = CreateMenuButton(dispCard.transform, "FullscreenToggleBtn", "Layar Penuh: AKTIF",
                primaryFont, panelMint, inkDark, new Vector2(0.5f, 0.67f), new Vector2(560f, 44f), null, 20f);
            Button resCycleBtn = CreateMenuButton(dispCard.transform, "ResolutionBtn", "Resolusi: 1920x1080",
                primaryFont, panelCyan, inkDark, new Vector2(0.5f, 0.41f), new Vector2(560f, 44f), null, 20f);
            Button qualCycleBtn = CreateMenuButton(dispCard.transform, "QualityBtn", "Kualitas Grafis: Medium",
                primaryFont, panelGold, inkDark, new Vector2(0.5f, 0.15f), new Vector2(560f, 44f), null, 20f);

            // Controller Settings & Rebinding Tab
            var setPadRoot = new GameObject("ControllerTabContent");
            setPadRoot.transform.SetParent(setWin.transform, false);
            var setPadRt = setPadRoot.AddComponent<RectTransform>();
            setPadRt.anchorMin = Vector2.zero; setPadRt.anchorMax = Vector2.one;
            setPadRt.offsetMin = Vector2.zero; setPadRt.offsetMax = Vector2.zero;

            var padStatusCard = CreateSubmenuCard(setPadRoot.transform, "PadStatusCard", cardCyan, -204f, -148f);
            var padStatusTmp = CreateTmpTextObject(padStatusCard.transform, "PadStatusText", "Controller: Siap",
                primaryFont, LootopiaTextStyle.Body, 19f, inkDark, TextAlignmentOptions.Center,
                new Vector2(0.5f, 0.5f), new Vector2(640f, 42f));

            Button padVibBtn = CreateMenuButton(setPadRoot.transform, "PadVibrationBtn", "Getaran (Vibration): AKTIF",
                primaryFont, panelMint, inkDark, new Vector2(0.5f, 0.680f), new Vector2(684f, 52f), null, 20f);
            Button padDzBtn = CreateMenuButton(setPadRoot.transform, "PadDeadzoneBtn", "Deadzone: 20%",
                primaryFont, cardPeach, inkDark, new Vector2(0.265f, 0.596f), new Vector2(334f, 52f), null, 19f);
            Button padSensBtn = CreateMenuButton(setPadRoot.transform, "PadSensitivityBtn", "Sensitivitas: 100%",
                primaryFont, cardPeach, inkDark, new Vector2(0.735f, 0.596f), new Vector2(334f, 52f), null, 19f);

            Button[] padRebindBtns = new Button[4];
            for (int i = 0; i < 4; i++)
            {
                var act = (RebindableGamepadAction)i;
                bool leftCol = (i % 2) == 0;
                int row = i / 2;
                float ay = row == 0 ? 0.506f : 0.420f;
                float ax = leftCol ? 0.265f : 0.735f;
                Sprite defIcon = ControllerPromptIcons.GetButtonIcon(LootopiaInputManager.GetDefaultControlName(act), InputDeviceFamily.Xbox);
                padRebindBtns[i] = CreateMenuButton(setPadRoot.transform, $"PadRebind_{act}", act.ToString(),
                    primaryFont, panelCream, inkDark, new Vector2(ax, ay), new Vector2(334f, 54f), defIcon, 18.5f);
            }

            Button padResetBtn = CreateMenuButton(setPadRoot.transform, "PadResetBtn", "Reset Kontrol Controller",
                primaryFont, panelGold, inkDark, new Vector2(0.5f, 0.326f), new Vector2(684f, 54f), null, 20f);
            setPadRoot.SetActive(false);

            Button setBackBtn = CreateMenuButton(setWin.transform, "SettingsBackBtn", "Kembali",
                primaryFont, panelNavy, inkLight, new Vector2(0.5f, 0.068f), new Vector2(420f, 58f), null, 24f);
            setOverlay.SetActive(false);

            // --- CREDITS SUBMENU ---
            var credOverlay = CreateSubmenuBackdrop(canvasGo.transform, "MainMenuCreditsOverlay");
            var credWin = CreateSubmenuWindow(credOverlay.transform, "MainMenuCreditsPanel", panelCream, new Vector2(720f, 540f));
            CreateSubmenuHeader(credWin.transform, panelCyan, "CREDITS", primaryFont, inkDark, out var credTitleTmp);
            var credCard = CreateSubmenuCard(credWin.transform, "CreditsCard", cardCream, -424f, -100f);
            var credBodyTmp = CreateTmpTextObject(credCard.transform, "CreditsBody", "",
                primaryFont, LootopiaTextStyle.Body, 22f, inkDark, TextAlignmentOptions.Center,
                new Vector2(0.5f, 0.5f), new Vector2(610f, 290f));
            Button credBackBtn = CreateMenuButton(credWin.transform, "CreditsBackBtn", "Kembali",
                primaryFont, panelNavy, inkLight, new Vector2(0.5f, 0.10f), new Vector2(420f, 60f), null);
            credOverlay.SetActive(false);

            // --- EXIT CONFIRMATION DIALOG ---
            var exitOverlay = CreateSubmenuBackdrop(canvasGo.transform, "MainMenuExitOverlay");
            var exitWin = CreateSubmenuWindow(exitOverlay.transform, "MainMenuExitPanel", panelCream, new Vector2(620f, 360f));
            CreateSubmenuHeader(exitWin.transform, panelBerry, "KONFIRMASI KELUAR", primaryFont, inkLight, out var exitTitleTmp);
            var exitBodyTmp = CreateTmpTextObject(exitWin.transform, "ExitBody", "Apakah kamu yakin ingin keluar dari Lootopia?",
                primaryFont, LootopiaTextStyle.Subheading, 24f, inkDark, TextAlignmentOptions.Center,
                new Vector2(0.5f, 0.56f), new Vector2(540f, 84f));
            var exitNoteTmp = CreateTmpTextObject(exitWin.transform, "ExitEditorNote", "",
                primaryFont, LootopiaTextStyle.Caption, 18f, new Color32(178, 52, 104, 255), TextAlignmentOptions.Center,
                new Vector2(0.5f, 0.37f), new Vector2(540f, 34f));
            exitNoteTmp.gameObject.SetActive(false);
            Button exitYesBtn = CreateMenuButton(exitWin.transform, "ExitYesBtn", "YA",
                primaryFont, panelBerry, inkLight, new Vector2(0.28f, 0.17f), new Vector2(220f, 60f), null, 24f);
            Button exitCancelBtn = CreateMenuButton(exitWin.transform, "ExitCancelBtn", "BATAL",
                primaryFont, panelMint, inkDark, new Vector2(0.72f, 0.17f), new Vector2(220f, 60f), null, 24f);
            exitOverlay.SetActive(false);

            // --- NICKNAME INPUT MODAL (Shown before starting a run via PLAY) ---
            var nickOverlay = CreateSubmenuBackdrop(canvasGo.transform, "MainMenuNicknameOverlay");
            var nickWin = CreateSubmenuWindow(nickOverlay.transform, "MainMenuNicknamePanel", panelCream, new Vector2(640f, 410f));
            CreateSubmenuHeader(nickWin.transform, panelMint, "MASUKKAN NICKNAME", primaryFont, inkDark, out var nickTitleTmp);
            var nickSubTmp = CreateTmpTextObject(nickWin.transform, "NickSubtitle",
                "Nama ini ditampilkan pada Global Leaderboard berdasarkan Final Lumen Balance.",
                primaryFont, LootopiaTextStyle.Body, 19f, inkDark, TextAlignmentOptions.Center,
                new Vector2(0.5f, 0.69f), new Vector2(560f, 54f));

            var inputBoxGo = new GameObject("NicknameInputField");
            inputBoxGo.transform.SetParent(nickWin.transform, false);
            var ibRt = inputBoxGo.AddComponent<RectTransform>();
            ibRt.anchorMin = new Vector2(0.5f, 0.5f); ibRt.anchorMax = new Vector2(0.5f, 0.5f);
            ibRt.anchoredPosition = new Vector2(0f, 4f);
            ibRt.sizeDelta = new Vector2(520f, 62f);
            var ibImg = inputBoxGo.AddComponent<Image>();
            ibImg.sprite = cardCyan;
            ibImg.type = Image.Type.Sliced;

            var textAreaGo = new GameObject("TextArea");
            textAreaGo.transform.SetParent(inputBoxGo.transform, false);
            var taRt = textAreaGo.AddComponent<RectTransform>();
            taRt.anchorMin = Vector2.zero; taRt.anchorMax = Vector2.one;
            taRt.offsetMin = new Vector2(18f, 8f); taRt.offsetMax = new Vector2(-18f, -8f);
            textAreaGo.AddComponent<RectMask2D>();

            var phTmp = CreateTmpTextObject(textAreaGo.transform, "Placeholder", "Ketik nickname (3–16 karakter)...",
                primaryFont, LootopiaTextStyle.Body, 22f, new Color32(84, 82, 120, 190), TextAlignmentOptions.MidlineLeft,
                new Vector2(0.5f, 0.5f), new Vector2(480f, 44f));
            phTmp.rectTransform.anchorMin = Vector2.zero; phTmp.rectTransform.anchorMax = Vector2.one;
            phTmp.rectTransform.offsetMin = Vector2.zero; phTmp.rectTransform.offsetMax = Vector2.zero;

            var inpTextTmp = CreateTmpTextObject(textAreaGo.transform, "Text", "",
                primaryFont, LootopiaTextStyle.Subheading, 24f, inkDark, TextAlignmentOptions.MidlineLeft,
                new Vector2(0.5f, 0.5f), new Vector2(480f, 44f));
            inpTextTmp.rectTransform.anchorMin = Vector2.zero; inpTextTmp.rectTransform.anchorMax = Vector2.one;
            inpTextTmp.rectTransform.offsetMin = Vector2.zero; inpTextTmp.rectTransform.offsetMax = Vector2.zero;

            var nickInput = inputBoxGo.AddComponent<TMP_InputField>();
            nickInput.textViewport = taRt;
            nickInput.textComponent = inpTextTmp;
            nickInput.placeholder = phTmp;
            nickInput.characterLimit = LeaderboardManager.MaxNicknameLength;
            nickInput.lineType = TMP_InputField.LineType.SingleLine;

            var nickErrTmp = CreateTmpTextObject(nickWin.transform, "NickError", "",
                primaryFont, LootopiaTextStyle.Caption, 18f, new Color32(178, 52, 104, 255), TextAlignmentOptions.Center,
                new Vector2(0.5f, 0.36f), new Vector2(540f, 34f));
            nickErrTmp.gameObject.SetActive(false);

            Button nickStartBtn = CreateMenuButton(nickWin.transform, "NickStartBtn", "MULAI",
                primaryFont, panelMint, inkDark, new Vector2(0.29f, 0.16f), new Vector2(230f, 58f), null, 24f);
            Button nickCancelBtn = CreateMenuButton(nickWin.transform, "NickCancelBtn", "BATAL",
                primaryFont, panelGrey, inkDark, new Vector2(0.71f, 0.16f), new Vector2(230f, 58f), null, 24f);
            nickOverlay.SetActive(false);

            // --- RESET LEADERBOARD CONFIRMATION DIALOG (Local Offline Leaderboard only) ---
            var resetLbOverlay = CreateSubmenuBackdrop(canvasGo.transform, "MainMenuResetLeaderboardOverlay");
            var resetLbWin = CreateSubmenuWindow(resetLbOverlay.transform, "MainMenuResetLeaderboardPanel", panelCream, new Vector2(640f, 360f));
            CreateSubmenuHeader(resetLbWin.transform, panelOrange, "RESET LEADERBOARD", primaryFont, inkDark, out var resetLbTitleTmp);
            var resetLbBodyTmp = CreateTmpTextObject(resetLbWin.transform, "ResetLeaderboardBody",
                "Hapus seluruh data Offline Leaderboard lokal?\nSave data dan pengaturan game tidak akan terhapus.",
                primaryFont, LootopiaTextStyle.Body, 21f, inkDark, TextAlignmentOptions.Center,
                new Vector2(0.5f, 0.55f), new Vector2(560f, 110f));
            Button resetLbYesBtn = CreateMenuButton(resetLbWin.transform, "ResetLeaderboardYesBtn", "YA",
                primaryFont, panelBerry, inkLight, new Vector2(0.28f, 0.17f), new Vector2(220f, 58f), null, 24f);
            Button resetLbCancelBtn = CreateMenuButton(resetLbWin.transform, "ResetLeaderboardCancelBtn", "BATAL",
                primaryFont, panelMint, inkDark, new Vector2(0.72f, 0.17f), new Vector2(220f, 58f), null, 24f);
            resetLbOverlay.SetActive(false);

            // --- MAIN MENU CONTROLLER PROMPT FOOTER (auto-shown only when controller is active) ---
            var menuFooterGo = new GameObject("MainMenuPadFooter");
            menuFooterGo.transform.SetParent(canvasGo.transform, false);
            var mfRt = menuFooterGo.AddComponent<RectTransform>();
            mfRt.anchorMin = new Vector2(0.5f, 0f);
            mfRt.anchorMax = new Vector2(0.5f, 0f);
            mfRt.offsetMin = new Vector2(-380f, 20f);
            mfRt.offsetMax = new Vector2(380f, 60f);
            var mfBg = menuFooterGo.AddComponent<Image>();
            mfBg.sprite = panelNavy;
            mfBg.type = Image.Type.Sliced;
            mfBg.raycastTarget = false;

            var mfConfirmGo = new GameObject("ConfirmPadIcon");
            mfConfirmGo.transform.SetParent(menuFooterGo.transform, false);
            var mfCrt = mfConfirmGo.AddComponent<RectTransform>();
            mfCrt.anchorMin = new Vector2(0f, 0.5f); mfCrt.anchorMax = new Vector2(0f, 0.5f);
            mfCrt.offsetMin = new Vector2(16f, -12f); mfCrt.offsetMax = new Vector2(40f, 12f);
            var mfConfirmImg = mfConfirmGo.AddComponent<Image>();
            mfConfirmImg.sprite = ControllerPromptIcons.GetButtonIcon("buttonSouth", InputDeviceFamily.Xbox);
            mfConfirmImg.preserveAspect = true;
            mfConfirmImg.raycastTarget = false;

            var mfBackGo = new GameObject("BackPadIcon");
            mfBackGo.transform.SetParent(menuFooterGo.transform, false);
            var mfBrt = mfBackGo.AddComponent<RectTransform>();
            mfBrt.anchorMin = new Vector2(1f, 0.5f); mfBrt.anchorMax = new Vector2(1f, 0.5f);
            mfBrt.offsetMin = new Vector2(-40f, -12f); mfBrt.offsetMax = new Vector2(-16f, 12f);
            var mfBackImg = mfBackGo.AddComponent<Image>();
            mfBackImg.sprite = ControllerPromptIcons.GetButtonIcon("buttonEast", InputDeviceFamily.Xbox);
            mfBackImg.preserveAspect = true;
            mfBackImg.raycastTarget = false;

            var mfTextTmp = CreateTmpTextObject(menuFooterGo.transform, "PadFooterText",
                "D-Pad / L-Stick: Navigasi  •  [A] Pilih  •  [B] Kembali",
                primaryFont, LootopiaTextStyle.Caption, 17f, inkLight, TextAlignmentOptions.Center,
                new Vector2(0.5f, 0.5f), new Vector2(650f, 32f));
            mfTextTmp.textWrappingMode = TextWrappingModes.NoWrap;
            mfTextTmp.enableAutoSizing = true;
            mfTextTmp.fontSizeMin = 12f;
            mfTextTmp.fontSizeMax = 17f;
            menuFooterGo.SetActive(false);

            // --- SMOOTH SCENE FADE TRANSITION OVERLAY ---
            var fadeGo = new GameObject("ScreenFadeOverlay");
            fadeGo.transform.SetParent(canvasGo.transform, false);
            var fdRt = fadeGo.AddComponent<RectTransform>();
            fdRt.anchorMin = Vector2.zero; fdRt.anchorMax = Vector2.one;
            fdRt.offsetMin = Vector2.zero; fdRt.offsetMax = Vector2.zero;
            var fdImg = fadeGo.AddComponent<Image>();
            fdImg.color = new Color(0.14f, 0.13f, 0.25f, 1f);
            var fadeCg = fadeGo.AddComponent<CanvasGroup>();
            fadeCg.alpha = 0f;
            fadeCg.blocksRaycasts = false;
            var loadTmp = CreateTmpTextObject(fadeGo.transform, "LoadingLabel", "Memuat Kota Lootopia...",
                primaryFont, LootopiaTextStyle.Heading, 32f, accentGold, TextAlignmentOptions.Center,
                new Vector2(0.5f, 0.5f), new Vector2(640f, 60f));
            loadTmp.gameObject.SetActive(false);

            // 4. Wire MainMenuAmbient
            var soAmb = new SerializedObject(ambientCtrl);
            var spClouds = soAmb.FindProperty("clouds");
            spClouds.arraySize = cloudList.Count;
            for (int i = 0; i < cloudList.Count; i++) spClouds.GetArrayElementAtIndex(i).objectReferenceValue = cloudList[i];
            soAmb.FindProperty("julianRenderer").objectReferenceValue = julianSr;
            var spJ = soAmb.FindProperty("julianIdleFrames");
            if (playerIdleSprites.Length > 0)
            {
                spJ.arraySize = playerIdleSprites.Length;
                for (int i = 0; i < playerIdleSprites.Length; i++) spJ.GetArrayElementAtIndex(i).objectReferenceValue = playerIdleSprites[i];
                soAmb.FindProperty("idleFrameRate").floatValue = 5.5f;
            }
            else
            {
                spJ.arraySize = 1;
                spJ.GetArrayElementAtIndex(0).objectReferenceValue = julian0;
            }
            soAmb.FindProperty("merchantRenderer").objectReferenceValue = merchSr;
            var spM = soAmb.FindProperty("merchantIdleFrames"); spM.arraySize = 2;
            spM.GetArrayElementAtIndex(0).objectReferenceValue = merch0;
            spM.GetArrayElementAtIndex(1).objectReferenceValue = merch1;
            var spG = soAmb.FindProperty("lampGlows"); spG.arraySize = glowList.Count;
            for (int i = 0; i < glowList.Count; i++) spG.GetArrayElementAtIndex(i).objectReferenceValue = glowList[i];
            var spMt = soAmb.FindProperty("ambientMotes"); spMt.arraySize = moteList.Count;
            for (int i = 0; i < moteList.Count; i++) spMt.GetArrayElementAtIndex(i).objectReferenceValue = moteList[i];
            soAmb.FindProperty("logoContainer").objectReferenceValue = lgRt;
            var spCr = soAmb.FindProperty("decorativeCrystals"); spCr.arraySize = crystalList.Count;
            for (int i = 0; i < crystalList.Count; i++) spCr.GetArrayElementAtIndex(i).objectReferenceValue = crystalList[i];
            soAmb.ApplyModifiedPropertiesWithoutUndo();

            // 5. Wire MainMenuController
            var so = new SerializedObject(menuCtrl);
            so.FindProperty("mainButtonsContainer").objectReferenceValue = btnStack;
            so.FindProperty("playButton").objectReferenceValue = playBtn;
            so.FindProperty("settingsButton").objectReferenceValue = settingsBtn;
            so.FindProperty("creditsButton").objectReferenceValue = creditsBtn;
            so.FindProperty("quitButton").objectReferenceValue = quitBtn;
            so.FindProperty("subtitleText").objectReferenceValue = subTmp;
            so.FindProperty("playLabelText").objectReferenceValue = playBtn.GetComponentInChildren<TextMeshProUGUI>();
            so.FindProperty("settingsLabelText").objectReferenceValue = settingsBtn.GetComponentInChildren<TextMeshProUGUI>();
            so.FindProperty("creditsLabelText").objectReferenceValue = creditsBtn.GetComponentInChildren<TextMeshProUGUI>();
            so.FindProperty("quitLabelText").objectReferenceValue = quitBtn.GetComponentInChildren<TextMeshProUGUI>();
            so.FindProperty("versionLabelText").objectReferenceValue = verTmp;

            so.FindProperty("settingsOverlay").objectReferenceValue = setOverlay;
            so.FindProperty("settingsTitleText").objectReferenceValue = setTitleTmp;
            so.FindProperty("languageHeadingText").objectReferenceValue = langHeadTmp;
            so.FindProperty("langIdButton").objectReferenceValue = langIdBtn;
            so.FindProperty("langEnButton").objectReferenceValue = langEnBtn;
            so.FindProperty("langIdBg").objectReferenceValue = langIdBtn.GetComponent<Image>();
            so.FindProperty("langEnBg").objectReferenceValue = langEnBtn.GetComponent<Image>();
            so.FindProperty("langIdText").objectReferenceValue = langIdBtn.GetComponentInChildren<TextMeshProUGUI>();
            so.FindProperty("langEnText").objectReferenceValue = langEnBtn.GetComponentInChildren<TextMeshProUGUI>();
            so.FindProperty("volumeSlider").objectReferenceValue = volSlider;
            so.FindProperty("volumeLabelText").objectReferenceValue = volLabelTmp;
            so.FindProperty("sfxToggleButton").objectReferenceValue = sfxToggleBtn;
            so.FindProperty("sfxToggleBg").objectReferenceValue = sfxToggleBtn.GetComponent<Image>();
            so.FindProperty("sfxToggleText").objectReferenceValue = sfxToggleBtn.GetComponentInChildren<TextMeshProUGUI>();
            so.FindProperty("displayHeadingText").objectReferenceValue = dispHeadTmp;
            so.FindProperty("fullscreenToggleButton").objectReferenceValue = fsToggleBtn;
            so.FindProperty("fullscreenToggleBg").objectReferenceValue = fsToggleBtn.GetComponent<Image>();
            so.FindProperty("fullscreenToggleText").objectReferenceValue = fsToggleBtn.GetComponentInChildren<TextMeshProUGUI>();
            so.FindProperty("resolutionCycleButton").objectReferenceValue = resCycleBtn;
            so.FindProperty("resolutionText").objectReferenceValue = resCycleBtn.GetComponentInChildren<TextMeshProUGUI>();
            so.FindProperty("qualityCycleButton").objectReferenceValue = qualCycleBtn;
            so.FindProperty("qualityText").objectReferenceValue = qualCycleBtn.GetComponentInChildren<TextMeshProUGUI>();
            so.FindProperty("settingsBackButton").objectReferenceValue = setBackBtn;
            so.FindProperty("settingsBackText").objectReferenceValue = setBackBtn.GetComponentInChildren<TextMeshProUGUI>();

            so.FindProperty("settingsTabGeneralButton").objectReferenceValue = setTabGenBtn;
            so.FindProperty("settingsTabControllerButton").objectReferenceValue = setTabPadBtn;
            so.FindProperty("settingsTabGeneralBg").objectReferenceValue = setTabGenBtn.GetComponent<Image>();
            so.FindProperty("settingsTabControllerBg").objectReferenceValue = setTabPadBtn.GetComponent<Image>();
            so.FindProperty("settingsTabGeneralText").objectReferenceValue = setTabGenBtn.GetComponentInChildren<TextMeshProUGUI>();
            so.FindProperty("settingsTabControllerText").objectReferenceValue = setTabPadBtn.GetComponentInChildren<TextMeshProUGUI>();
            so.FindProperty("settingsGeneralContainer").objectReferenceValue = setGenRoot;
            so.FindProperty("settingsControllerContainer").objectReferenceValue = setPadRoot;
            so.FindProperty("padStatusText").objectReferenceValue = padStatusTmp;
            so.FindProperty("padVibrationButton").objectReferenceValue = padVibBtn;
            so.FindProperty("padVibrationBg").objectReferenceValue = padVibBtn.GetComponent<Image>();
            so.FindProperty("padVibrationText").objectReferenceValue = padVibBtn.GetComponentInChildren<TextMeshProUGUI>();
            so.FindProperty("padDeadzoneButton").objectReferenceValue = padDzBtn;
            so.FindProperty("padDeadzoneText").objectReferenceValue = padDzBtn.GetComponentInChildren<TextMeshProUGUI>();
            so.FindProperty("padSensitivityButton").objectReferenceValue = padSensBtn;
            so.FindProperty("padSensitivityText").objectReferenceValue = padSensBtn.GetComponentInChildren<TextMeshProUGUI>();

            var spRebindBtns = so.FindProperty("padRebindButtons");
            var spRebindIcons = so.FindProperty("padRebindIcons");
            var spRebindTexts = so.FindProperty("padRebindTexts");
            spRebindBtns.arraySize = 4;
            spRebindIcons.arraySize = 4;
            spRebindTexts.arraySize = 4;
            for (int i = 0; i < 4; i++)
            {
                spRebindBtns.GetArrayElementAtIndex(i).objectReferenceValue = padRebindBtns[i];
                var icTf = padRebindBtns[i].transform.Find("Icon");
                spRebindIcons.GetArrayElementAtIndex(i).objectReferenceValue = icTf != null ? icTf.GetComponent<Image>() : null;
                spRebindTexts.GetArrayElementAtIndex(i).objectReferenceValue = padRebindBtns[i].GetComponentInChildren<TextMeshProUGUI>();
            }
            so.FindProperty("padResetButton").objectReferenceValue = padResetBtn;
            so.FindProperty("padResetText").objectReferenceValue = padResetBtn.GetComponentInChildren<TextMeshProUGUI>();

            so.FindProperty("menuPadFooter").objectReferenceValue = menuFooterGo;
            so.FindProperty("menuPadConfirmIcon").objectReferenceValue = mfConfirmImg;
            so.FindProperty("menuPadBackIcon").objectReferenceValue = mfBackImg;
            so.FindProperty("menuPadFooterText").objectReferenceValue = mfTextTmp;

            so.FindProperty("creditsOverlay").objectReferenceValue = credOverlay;
            so.FindProperty("creditsTitleText").objectReferenceValue = credTitleTmp;
            so.FindProperty("creditsBodyText").objectReferenceValue = credBodyTmp;
            so.FindProperty("creditsBackButton").objectReferenceValue = credBackBtn;
            so.FindProperty("creditsBackText").objectReferenceValue = credBackBtn.GetComponentInChildren<TextMeshProUGUI>();

            so.FindProperty("exitConfirmOverlay").objectReferenceValue = exitOverlay;
            so.FindProperty("exitConfirmTitleText").objectReferenceValue = exitTitleTmp;
            so.FindProperty("exitConfirmBodyText").objectReferenceValue = exitBodyTmp;
            so.FindProperty("exitNoteText").objectReferenceValue = exitNoteTmp;
            so.FindProperty("exitYesButton").objectReferenceValue = exitYesBtn;
            so.FindProperty("exitCancelButton").objectReferenceValue = exitCancelBtn;
            so.FindProperty("exitYesText").objectReferenceValue = exitYesBtn.GetComponentInChildren<TextMeshProUGUI>();
            so.FindProperty("exitCancelText").objectReferenceValue = exitCancelBtn.GetComponentInChildren<TextMeshProUGUI>();

            so.FindProperty("nicknameOverlay").objectReferenceValue = nickOverlay;
            so.FindProperty("nicknameTitleText").objectReferenceValue = nickTitleTmp;
            so.FindProperty("nicknameSubtitleText").objectReferenceValue = nickSubTmp;
            so.FindProperty("nicknameInputField").objectReferenceValue = nickInput;
            so.FindProperty("nicknamePlaceholderText").objectReferenceValue = phTmp;
            so.FindProperty("nicknameErrorText").objectReferenceValue = nickErrTmp;
            so.FindProperty("nicknameStartButton").objectReferenceValue = nickStartBtn;
            so.FindProperty("nicknameCancelButton").objectReferenceValue = nickCancelBtn;
            so.FindProperty("nicknameStartText").objectReferenceValue = nickStartBtn.GetComponentInChildren<TextMeshProUGUI>();
            so.FindProperty("nicknameCancelText").objectReferenceValue = nickCancelBtn.GetComponentInChildren<TextMeshProUGUI>();

            so.FindProperty("leaderboardPanelRect").objectReferenceValue = lbRt;
            so.FindProperty("leaderboardPanelGroup").objectReferenceValue = lbCg;
            so.FindProperty("leaderboardTitleText").objectReferenceValue = lbTitleTmp;
            so.FindProperty("leaderboardColRankText").objectReferenceValue = lbColRankTmp;
            so.FindProperty("leaderboardColNickText").objectReferenceValue = lbColNickTmp;
            so.FindProperty("leaderboardColLumenText").objectReferenceValue = lbColLumenTmp;
            so.FindProperty("leaderboardRowsRoot").objectReferenceValue = lbRowsRoot;
            var spRowObj = so.FindProperty("lbRowObjects");
            var spRowBg = so.FindProperty("lbRowBackgrounds");
            var spRankT = so.FindProperty("lbRankTexts");
            var spNickT = so.FindProperty("lbNickTexts");
            var spScoreT = so.FindProperty("lbScoreTexts");
            spRowObj.arraySize = 10; spRowBg.arraySize = 10; spRankT.arraySize = 10; spNickT.arraySize = 10; spScoreT.arraySize = 10;
            for (int i = 0; i < 10; i++)
            {
                spRowObj.GetArrayElementAtIndex(i).objectReferenceValue = lbRowGos[i];
                spRowBg.GetArrayElementAtIndex(i).objectReferenceValue = lbRowImgs[i];
                spRankT.GetArrayElementAtIndex(i).objectReferenceValue = lbRankTmps[i];
                spNickT.GetArrayElementAtIndex(i).objectReferenceValue = lbNickTmps[i];
                spScoreT.GetArrayElementAtIndex(i).objectReferenceValue = lbScoreTmps[i];
            }
            so.FindProperty("lbStateBox").objectReferenceValue = lbStateBox;
            so.FindProperty("lbStateText").objectReferenceValue = lbStateTmp;
            so.FindProperty("lbResetButton").objectReferenceValue = lbResetBtn;
            so.FindProperty("lbResetText").objectReferenceValue = lbResetBtn.GetComponentInChildren<TextMeshProUGUI>();

            so.FindProperty("resetLeaderboardOverlay").objectReferenceValue = resetLbOverlay;
            so.FindProperty("resetLeaderboardTitleText").objectReferenceValue = resetLbTitleTmp;
            so.FindProperty("resetLeaderboardBodyText").objectReferenceValue = resetLbBodyTmp;
            so.FindProperty("resetLeaderboardYesButton").objectReferenceValue = resetLbYesBtn;
            so.FindProperty("resetLeaderboardCancelButton").objectReferenceValue = resetLbCancelBtn;
            so.FindProperty("resetLeaderboardYesText").objectReferenceValue = resetLbYesBtn.GetComponentInChildren<TextMeshProUGUI>();
            so.FindProperty("resetLeaderboardCancelText").objectReferenceValue = resetLbCancelBtn.GetComponentInChildren<TextMeshProUGUI>();

            so.FindProperty("fadeOverlayGroup").objectReferenceValue = fadeCg;
            so.FindProperty("loadingLabelText").objectReferenceValue = loadTmp;
            so.FindProperty("activeTabSprite").objectReferenceValue = panelTeal;
            so.FindProperty("inactiveTabSprite").objectReferenceValue = panelCream;
            so.FindProperty("sfxOnSprite").objectReferenceValue = panelMint;
            so.FindProperty("sfxOffSprite").objectReferenceValue = panelGrey;
            so.ApplyModifiedPropertiesWithoutUndo();

            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            var uiMod = esGo.AddComponent<InputSystemUIInputModule>();
            uiMod.AssignDefaultActions();

            Button[] allBtns =
            {
                playBtn, settingsBtn, creditsBtn, quitBtn,
                setTabGenBtn, setTabPadBtn, langIdBtn, langEnBtn, sfxToggleBtn, fsToggleBtn, resCycleBtn, qualCycleBtn,
                padVibBtn, padDzBtn, padSensBtn, padRebindBtns[0], padRebindBtns[1], padRebindBtns[2], padRebindBtns[3], padResetBtn,
                setBackBtn, credBackBtn, exitYesBtn, exitCancelBtn,
                nickStartBtn, nickCancelBtn, lbResetBtn, resetLbYesBtn, resetLbCancelBtn
            };
            for (int i = 0; i < allBtns.Length; i++)
            {
                UIButtonClickSfx.Attach(allBtns[i]);
                MenuButtonPolish.Attach(allBtns[i]);
            }
            EnsureUIClickAudioSystem();

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("[LootopiaSceneBuilder] Redesigned Urban Pixel Art Main Menu + Offline Leaderboard built.");
        }

        private static GameObject CreateSubmenuBackdrop(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            var img = go.AddComponent<Image>();
            img.color = new Color(0.14f, 0.13f, 0.25f, 0.70f);
            return go;
        }

        private static GameObject CreateSubmenuWindow(Transform parent, string name, Sprite sprite, Vector2 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f); rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            var img = go.AddComponent<Image>();
            img.sprite = sprite; img.type = Image.Type.Sliced;
            return go;
        }

        private static GameObject CreateSubmenuHeader(Transform parent, Sprite sprite, string title, TMP_FontAsset font, Color ink, out TextMeshProUGUI titleTmp)
        {
            var hdr = new GameObject("HeaderBar");
            hdr.transform.SetParent(parent, false);
            var rt = hdr.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(1f, 1f);
            rt.offsetMin = new Vector2(16f, -80f); rt.offsetMax = new Vector2(-16f, -16f);
            var img = hdr.AddComponent<Image>();
            img.sprite = sprite; img.type = Image.Type.Sliced;
            titleTmp = CreateTmpTextObject(hdr.transform, "HeaderTitle", title, font,
                LootopiaTextStyle.Heading, 30f, ink, TextAlignmentOptions.Center,
                new Vector2(0.5f, 0.5f), new Vector2(560f, 52f));
            return hdr;
        }

        private static GameObject CreateSubmenuCard(Transform parent, string name, Sprite sprite, float bottomOffset, float topOffset)
        {
            var card = new GameObject(name);
            card.transform.SetParent(parent, false);
            var rt = card.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(1f, 1f);
            rt.offsetMin = new Vector2(28f, bottomOffset); rt.offsetMax = new Vector2(-28f, topOffset);
            var img = card.AddComponent<Image>();
            img.sprite = sprite; img.type = Image.Type.Sliced;
            return card;
        }

        private static Sprite EnsureMenuSoftGlowSprite()
        {
            const string path = "Assets/Lootopia/Art/Generated/UI/ui_lamp_glow.png";
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) / size * 2f - 1f;
                    float dy = (y + 0.5f) / size * 2f - 1f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - r);
                    a = a * a;
                    tex.SetPixel(x, y, new Color(1f, 0.94f, 0.72f, a));
                }
            }
            tex.Apply();
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti != null)
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.filterMode = FilterMode.Bilinear;
                ti.mipmapEnabled = false;
                ti.textureCompression = TextureImporterCompression.Uncompressed;
                ti.spritePixelsPerUnit = 64f;
                ti.SaveAndReimport();
            }
            return LoadSprite(path);
        }

        private static Sprite EnsureMenuLeftGradientSprite()
        {
            const string path = "Assets/Lootopia/Art/Generated/UI/ui_left_scrim.png";
            const int w = 128;
            const int h = 8;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int x = 0; x < w; x++)
            {
                float t = x / (float)(w - 1);
                float a = Mathf.SmoothStep(0.42f, 0f, t);
                var col = new Color(0.13f, 0.12f, 0.24f, a);
                for (int y = 0; y < h; y++) tex.SetPixel(x, y, col);
            }
            tex.Apply();
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti != null)
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.filterMode = FilterMode.Bilinear;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.mipmapEnabled = false;
                ti.textureCompression = TextureImporterCompression.Uncompressed;
                ti.SaveAndReimport();
            }
            return LoadSprite(path);
        }

        [MenuItem("Lootopia/4. Populate Full Game Systems (Phases 2-6)")]
        public static void PopulateFullGameSystems()
        {
            EnsureSortingLayers();

            // 1. GameSystems (GameStateManager + SoundEffectsManager) & UIClickAudioSystem
            EnsureUIClickAudioSystem();
            var existingSys = GameObject.Find("GameSystems");
            if (existingSys != null) Object.DestroyImmediate(existingSys);
            var sysGo = new GameObject("GameSystems");
            var gsmComp = sysGo.AddComponent<GameStateManager>();
            var bossSpawnObj = GameObject.Find("BossSpawnPoint");
            if (bossSpawnObj == null)
            {
                var env = GameObject.Find("Environment");
                bossSpawnObj = new GameObject("BossSpawnPoint");
                if (env != null) bossSpawnObj.transform.SetParent(env.transform, false);
                bossSpawnObj.transform.position = LootopiaRules.DefaultBossSpawnPos;
            }
            var soGsm = new SerializedObject(gsmComp);
            soGsm.FindProperty("bossSpawnPoint").objectReferenceValue = bossSpawnObj.transform;
            soGsm.ApplyModifiedPropertiesWithoutUndo();
            var sfxMgr = sysGo.AddComponent<SoundEffectsManager>();
            var clickClip = AssetDatabase.LoadAssetAtPath<AudioClip>(UiClickSfxPath);
            var soSfx = new SerializedObject(sfxMgr);
            soSfx.FindProperty("uiClickClip").objectReferenceValue = clickClip;
            soSfx.FindProperty("uiClickVolume").floatValue = 0.72f;
            soSfx.ApplyModifiedPropertiesWithoutUndo();

            // 2. EventSystem (InputSystemUIInputModule)
            var existingEs = GameObject.Find("EventSystem");
            if (existingEs != null) Object.DestroyImmediate(existingEs);
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();

            // 3. Configure Julian on continuous ground plane (Characters sorting layer)
            var spawn = GameObject.Find("PlayerSpawn");
            Vector3 spawnPos = spawn != null ? spawn.transform.position : new Vector3(6.0f, RoadSurfaceY, 0f);

            var julian = GameObject.Find("Julian");
            if (julian != null)
            {
                julian.transform.position = spawnPos;
                julian.transform.localScale = Vector3.one;

                var jsr = julian.GetComponent<SpriteRenderer>();
                if (jsr != null)
                {
                    jsr.sortingLayerName = "Characters";
                    jsr.sortingOrder = 5;
                }

                // Match Julian's CapsuleCollider2D & GroundCheck precisely to the 32-PPU sprite boots on road plane
                var jCol = julian.GetComponent<CapsuleCollider2D>();
                if (jCol != null)
                {
                    jCol.size = new Vector2(0.58f, 1.40f);
                    jCol.offset = new Vector2(0f, 0.70f);
                    jCol.sharedMaterial = EnsureNoFrictionMaterial();
                }

                var gcTransform = julian.transform.Find("GroundCheck");
                if (gcTransform != null)
                {
                    gcTransform.localPosition = Vector3.zero;
                }

                var health = julian.GetComponent<PlayerHealth>();
                if (health == null)
                {
                    health = julian.AddComponent<PlayerHealth>();
                }
                var soHealth = new SerializedObject(health);
                soHealth.FindProperty("maxHp").intValue = LootopiaRules.PlayerMaxHp;
                soHealth.FindProperty("invulnerabilityDuration").floatValue = LootopiaRules.HitInvulnerabilitySeconds;
                soHealth.ApplyModifiedPropertiesWithoutUndo();

                var combat = julian.GetComponent<PlayerCombat>();
                if (combat == null)
                {
                    combat = julian.AddComponent<PlayerCombat>();
                }
                var soCombat = new SerializedObject(combat);
                soCombat.FindProperty("slashSprite").objectReferenceValue = LoadSprite($"{ArtDir}/VFX/vfx_slash.png");
                soCombat.FindProperty("powerStrikeSprite").objectReferenceValue = LoadSprite($"{ArtDir}/VFX/vfx_power_strike.png");
                soCombat.FindProperty("powerStrikeDamageMultiplier").intValue = LootopiaRules.PowerStrikeDamageMultiplier;
                soCombat.FindProperty("powerStrikeCooldown").floatValue = LootopiaRules.PowerStrikeCooldownSeconds;
                soCombat.ApplyModifiedPropertiesWithoutUndo();

                var ctrl = julian.GetComponent<PlayerController2D>();
                if (ctrl != null)
                {
                    var soCtrl = new SerializedObject(ctrl);
                    soCtrl.FindProperty("moveSpeed").floatValue = 6.5f;
                    soCtrl.FindProperty("allowJump").boolValue = true;
                    soCtrl.FindProperty("jumpVelocity").floatValue = 9.5f;
                    soCtrl.FindProperty("dashSpeed").floatValue = 16.5f;
                    soCtrl.FindProperty("dashDuration").floatValue = LootopiaRules.DashDurationSeconds;
                    soCtrl.FindProperty("dashCooldown").floatValue = LootopiaRules.DashCooldownSeconds;
                    soCtrl.FindProperty("maxDashCharges").intValue = LootopiaRules.DashMaxCharges;
                    soCtrl.FindProperty("groundCheckSize").vector2Value = new Vector2(0.52f, 0.12f);
                    soCtrl.FindProperty("spawnPoint").objectReferenceValue = null;
                    soCtrl.ApplyModifiedPropertiesWithoutUndo();
                }

                if (PrefabUtility.IsPartOfPrefabInstance(julian))
                {
                    PrefabUtility.ApplyPrefabInstance(julian, InteractionMode.AutomatedAction);
                }

                if (ctrl != null && spawn != null)
                {
                    var soCtrl = new SerializedObject(ctrl);
                    soCtrl.FindProperty("spawnPoint").objectReferenceValue = spawn.transform;
                    soCtrl.ApplyModifiedPropertiesWithoutUndo();
                }

                var camFollow = GameObject.Find("Main Camera")?.GetComponent<CameraFollow2D>();
                if (camFollow != null)
                {
                    var soCam = new SerializedObject(camFollow);
                    soCam.FindProperty("target").objectReferenceValue = julian.transform;
                    soCam.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            // 4. Merchant NPC at MarketStall on sidewalk (interactable from the road below)
            var existingMerchant = GameObject.Find("MerchantNPC");
            if (existingMerchant != null) Object.DestroyImmediate(existingMerchant);
            var merchGo = new GameObject("MerchantNPC");
            merchGo.transform.position = new Vector3(34.8f, SidewalkSurfaceY, 0f);
            merchGo.transform.localScale = Vector3.one;
            var merchSr = merchGo.AddComponent<SpriteRenderer>();
            var merch0 = LoadSprite($"{ArtDir}/Characters/npc_merchant_0.png");
            var merch1 = LoadSprite($"{ArtDir}/Characters/npc_merchant_1.png");
            merchSr.sprite = merch0;
            merchSr.sortingLayerName = "Characters";
            merchSr.sortingOrder = 1;
            var merchCtrl = merchGo.AddComponent<MerchantNPC>();
            var soMerch = new SerializedObject(merchCtrl);
            soMerch.FindProperty("interactRange").floatValue = 3.2f;
            var mFrames = soMerch.FindProperty("idleFrames");
            mFrames.arraySize = 2;
            mFrames.GetArrayElementAtIndex(0).objectReferenceValue = merch0;
            mFrames.GetArrayElementAtIndex(1).objectReferenceValue = merch1;
            soMerch.ApplyModifiedPropertiesWithoutUndo();

            Directory.CreateDirectory("Assets/Lootopia/Prefabs");
            PrefabUtility.SaveAsPrefabAssetAndConnect(merchGo, "Assets/Lootopia/Prefabs/MerchantNPC.prefab", InteractionMode.AutomatedAction);

            // 5. Enemies (All 4 monster types positioned on the exact same RoadSurfaceY = -0.50 ground plane as Julian!)
            var existingEnemies = GameObject.Find("Enemies");
            if (existingEnemies != null) Object.DestroyImmediate(existingEnemies);
            var enemiesRoot = new GameObject("Enemies");
            Directory.CreateDirectory("Assets/Lootopia/Prefabs/Enemies");

            // Colliders matched pixel-accurately to each enemy's visible sprite bounds (32 PPU, BottomCenter)
            GameObject slimePrefab = CreateOrUpdateEnemyPrefab(
                "Assets/Lootopia/Prefabs/Enemies/Slime.prefab", "Slime", EnemyType.Slime,
                40, 10, 2.0f, 4.5f, 5.0f, false, ItemId.SlimeGel, 1,
                new Vector2(0.81f, 0.68f), new Vector2(0f, 0.34f),
                $"{ArtDir}/Enemies/enemy_slime_0.png", $"{ArtDir}/Enemies/enemy_slime_1.png",
                $"{ArtDir}/Items/item_slime_gel.png", 3);

            GameObject daminPrefab = CreateOrUpdateEnemyPrefab(
                "Assets/Lootopia/Prefabs/Enemies/Damin.prefab", "Damin", EnemyType.Damin,
                55, 14, 2.7f, 5.5f, 7.5f, true, ItemId.CursedEye, 1,
                new Vector2(0.76f, 0.88f), new Vector2(0f, 0.52f),
                $"{ArtDir}/Enemies/enemy_damin_0.png", $"{ArtDir}/Enemies/enemy_damin_1.png",
                $"{ArtDir}/Items/item_cursed_eye.png", 4);

            GameObject goblinPrefab = CreateOrUpdateEnemyPrefab(
                "Assets/Lootopia/Prefabs/Enemies/Goblin.prefab", "Goblin", EnemyType.Goblin,
                75, 18, 3.1f, 5.5f, 6.8f, false, ItemId.RustyDagger, 1,
                new Vector2(0.80f, 1.14f), new Vector2(0f, 0.57f),
                $"{ArtDir}/Enemies/enemy_goblin_0.png", $"{ArtDir}/Enemies/enemy_goblin_1.png",
                $"{ArtDir}/Items/item_rusty_dagger.png", 3);

            // Boss Dragon: Maximum HP increased 3x (150 -> 450 HP) while regular monsters remain unchanged
            GameObject dragonPrefab = CreateOrUpdateEnemyPrefab(
                "Assets/Lootopia/Prefabs/Enemies/Dragon.prefab", "Dragon", EnemyType.Dragon,
                150 * LootopiaRules.BossMaxHpMultiplier, 25, 2.5f, 6.0f, 8.5f, false, ItemId.DragonBlood, 1,
                new Vector2(1.26f, 1.24f), new Vector2(0f, 0.62f),
                $"{ArtDir}/Enemies/enemy_dragon_0.png", $"{ArtDir}/Enemies/enemy_dragon_1.png",
                $"{ArtDir}/Items/item_dragon_blood.png", 4);

            // Road-plane enemy placements across all 3 urban districts (RoadSurfaceY = -0.50)
            SpawnEnemyInstance(slimePrefab, enemiesRoot.transform, "Slime_TownRoad", new Vector3(39.5f, RoadSurfaceY, 0f));
            SpawnEnemyInstance(slimePrefab, enemiesRoot.transform, "Slime_MidtownWest", new Vector3(58.0f, RoadSurfaceY, 0f));
            SpawnEnemyInstance(slimePrefab, enemiesRoot.transform, "Slime_MidtownEast", new Vector3(84.0f, RoadSurfaceY, 0f));

            // Damin hovers low squarely over the asphalt road lane (y = -0.36)
            SpawnEnemyInstance(daminPrefab, enemiesRoot.transform, "Damin_MidtownSky", new Vector3(68.5f, RoadSurfaceY + 0.14f, 0f));
            SpawnEnemyInstance(daminPrefab, enemiesRoot.transform, "Damin_EastTransit", new Vector3(111.0f, RoadSurfaceY + 0.14f, 0f));

            SpawnEnemyInstance(goblinPrefab, enemiesRoot.transform, "Goblin_Crossroad", new Vector3(98.0f, RoadSurfaceY, 0f));
            SpawnEnemyInstance(goblinPrefab, enemiesRoot.transform, "Goblin_EastQuarter", new Vector3(122.0f, RoadSurfaceY, 0f));

            // Dragon patrols the high-reward eastern city frontier
            SpawnEnemyInstance(dragonPrefab, enemiesRoot.transform, "Dragon_EastPlaza", new Vector3(134.0f, RoadSurfaceY, 0f));
            SpawnEnemyInstance(dragonPrefab, enemiesRoot.transform, "Dragon_EastGate", new Vector3(148.0f, RoadSurfaceY, 0f));

            ConfigureUIReferenceAssets();

            // 6. Wire LootopiaUIManager & update ControlsHint with Pocket GUI theme
            var hud = GameObject.Find("HUD_Canvas");
            if (hud != null)
            {
                var canvas = hud.GetComponent<Canvas>();
                if (canvas != null) canvas.pixelPerfect = false;
                var scaler = hud.GetComponent<CanvasScaler>();
                if (scaler != null)
                {
                    scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                    scaler.referenceResolution = new Vector2(1920f, 1080f);
                    scaler.matchWidthOrHeight = 0.5f;
                    scaler.referencePixelsPerUnit = 100f;
                    scaler.dynamicPixelsPerUnit = 2f;
                }

                var uiMgr = hud.GetComponent<LootopiaUIManager>();
                if (uiMgr == null) uiMgr = hud.AddComponent<LootopiaUIManager>();
                var soUi = new SerializedObject(uiMgr);
                soUi.FindProperty("panelSprite").objectReferenceValue = LoadSprite($"{UiRefDir}/ui_panel_cream.png");
                soUi.FindProperty("lumenIcon").objectReferenceValue = LoadSprite($"{UiRefDir}/ui_icon_coin.png");
                soUi.FindProperty("heartIcon").objectReferenceValue = LoadSprite($"{UiRefDir}/ui_icon_heart.png");
                soUi.FindProperty("slimeGelSprite").objectReferenceValue = LoadSprite($"{ArtDir}/Items/item_slime_gel.png");
                soUi.FindProperty("cursedEyeSprite").objectReferenceValue = LoadSprite($"{ArtDir}/Items/item_cursed_eye.png");
                soUi.FindProperty("rustyDaggerSprite").objectReferenceValue = LoadSprite($"{ArtDir}/Items/item_rusty_dagger.png");
                soUi.FindProperty("dragonBloodSprite").objectReferenceValue = LoadSprite($"{ArtDir}/Items/item_dragon_blood.png");
                soUi.FindProperty("merchantPortrait").objectReferenceValue = LoadSprite($"{ArtDir}/Characters/npc_merchant_0.png");

                soUi.FindProperty("panelCream").objectReferenceValue = LoadSprite($"{UiRefDir}/ui_panel_cream.png");
                soUi.FindProperty("panelPeach").objectReferenceValue = LoadSprite($"{UiRefDir}/ui_panel_peach.png");
                soUi.FindProperty("panelGold").objectReferenceValue = LoadSprite($"{UiRefDir}/ui_panel_gold.png");
                soUi.FindProperty("panelOrange").objectReferenceValue = LoadSprite($"{UiRefDir}/ui_panel_orange.png");
                soUi.FindProperty("panelPink").objectReferenceValue = LoadSprite($"{UiRefDir}/ui_panel_pink.png");
                soUi.FindProperty("panelBerry").objectReferenceValue = LoadSprite($"{UiRefDir}/ui_panel_berry.png");
                soUi.FindProperty("panelCyan").objectReferenceValue = LoadSprite($"{UiRefDir}/ui_panel_cyan.png");
                soUi.FindProperty("panelBlue").objectReferenceValue = LoadSprite($"{UiRefDir}/ui_panel_blue.png");
                soUi.FindProperty("panelMint").objectReferenceValue = LoadSprite($"{UiRefDir}/ui_panel_mint.png");
                soUi.FindProperty("panelTeal").objectReferenceValue = LoadSprite($"{UiRefDir}/ui_panel_teal.png");
                soUi.FindProperty("panelGrey").objectReferenceValue = LoadSprite($"{UiRefDir}/ui_panel_grey.png");
                soUi.FindProperty("panelNavy").objectReferenceValue = LoadSprite($"{UiRefDir}/ui_panel_navy.png");

                soUi.FindProperty("cardCream").objectReferenceValue = LoadSprite($"{UiRefDir}/ui_card_cream.png");
                soUi.FindProperty("cardPeach").objectReferenceValue = LoadSprite($"{UiRefDir}/ui_card_peach.png");
                soUi.FindProperty("cardGold").objectReferenceValue = LoadSprite($"{UiRefDir}/ui_card_gold.png");
                soUi.FindProperty("cardCyan").objectReferenceValue = LoadSprite($"{UiRefDir}/ui_card_cyan.png");

                soUi.FindProperty("hpFillSprite").objectReferenceValue = LoadSprite($"{UiRefDir}/ui_hp_fill_berry.png");
                soUi.FindProperty("sliderTrackSprite").objectReferenceValue = LoadSprite($"{UiRefDir}/ui_slider_track.png");
                soUi.FindProperty("sliderHandleSprite").objectReferenceValue = LoadSprite($"{UiRefDir}/ui_slider_handle.png");
                soUi.FindProperty("closeBtnSprite").objectReferenceValue = LoadSprite($"{UiRefDir}/ui_iconbtn_close.png");
                soUi.FindProperty("closeBtnHoverSprite").objectReferenceValue = LoadSprite($"{UiRefDir}/ui_iconbtn_close_hover.png");

                soUi.FindProperty("iconHeart").objectReferenceValue = LoadSprite($"{UiRefDir}/ui_icon_heart.png");
                soUi.FindProperty("iconCoin").objectReferenceValue = LoadSprite($"{UiRefDir}/ui_icon_coin.png");
                soUi.FindProperty("iconBag").objectReferenceValue = LoadSprite($"{UiRefDir}/ui_icon_bag.png");
                soUi.FindProperty("iconWallet").objectReferenceValue = LoadSprite($"{UiRefDir}/ui_icon_wallet.png");
                soUi.FindProperty("iconExchange").objectReferenceValue = LoadSprite($"{UiRefDir}/ui_icon_exchange.png");
                soUi.FindProperty("iconEdu").objectReferenceValue = LoadSprite($"{UiRefDir}/ui_icon_edu.png");
                soUi.FindProperty("iconSettings").objectReferenceValue = LoadSprite($"{UiRefDir}/ui_icon_settings.png");
                soUi.FindProperty("iconExit").objectReferenceValue = LoadSprite($"{UiRefDir}/ui_icon_exit.png");
                soUi.FindProperty("iconMail").objectReferenceValue = LoadSprite($"{UiRefDir}/ui_icon_mail.png");
                soUi.FindProperty("iconSkillDash").objectReferenceValue = LoadSprite($"{ArtDir}/UI/icon_skill_dash.png");
                soUi.FindProperty("iconSkillPowerStrike").objectReferenceValue = LoadSprite($"{ArtDir}/UI/icon_skill_power_strike.png");
                soUi.ApplyModifiedPropertiesWithoutUndo();

                // Style ControlsHint pill with Pocket GUI Navy frame + crisp TMP SDF text
                var hintObj = hud.transform.Find("ControlsHint");
                if (hintObj != null)
                {
                    var hintImg = hintObj.GetComponent<Image>();
                    if (hintImg != null)
                    {
                        hintImg.sprite = LoadSprite($"{UiRefDir}/ui_panel_navy.png");
                        hintImg.type = Image.Type.Sliced;
                        hintImg.color = Color.white;
                    }
                }

                var hintTextTransform = hud.transform.Find("ControlsHint/Text");
                if (hintTextTransform != null)
                {
                    var legacyText = hintTextTransform.GetComponent<Text>();
                    if (legacyText != null) Object.DestroyImmediate(legacyText);
                    var tmp = hintTextTransform.GetComponent<TextMeshProUGUI>();
                    if (tmp == null) tmp = hintTextTransform.gameObject.AddComponent<TextMeshProUGUI>();
                    var primaryFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(LootopiaTextOptimizer.PrimaryFontAssetPath);
                    tmp.text = "A/D: Jalan   Left Shift: Dash   J/Klik: Serang   Q: Power Strike   R: Potion   E: Merchant   I/X/H: Menu";
                    tmp.color = new Color32(255, 254, 230, 255);
                    tmp.alignment = TextAlignmentOptions.Center;
                    if (primaryFont != null) tmp.font = primaryFont;
                    LootopiaTypography.ApplyStyle(tmp, LootopiaTextStyle.Caption, 21f);
                }
            }

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("[LootopiaSceneBuilder] Full game systems populated on horizontal ground plane.");
        }

        private static GameObject CreateOrUpdateEnemyPrefab(
            string prefabPath, string name, EnemyType type,
            int maxHp, int dmg, float speed, float patrolRange, float detectRange, bool isFlying,
            ItemId dropItem, int dropQty, Vector2 colSize, Vector2 colOffset,
            string sprite0Path, string sprite1Path, string dropSpritePath, int sortingOrder)
        {
            var temp = new GameObject(name);
            var sr = temp.AddComponent<SpriteRenderer>();
            var sp0 = LoadSprite(sprite0Path);
            var sp1 = LoadSprite(sprite1Path);
            sr.sprite = sp0;
            sr.sortingLayerName = "Characters";
            sr.sortingOrder = sortingOrder;

            var rb = temp.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.freezeRotation = true;
            rb.gravityScale = isFlying ? 0f : 2.5f;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;

            var col = temp.AddComponent<BoxCollider2D>();
            col.size = colSize;
            col.offset = colOffset;
            col.isTrigger = isFlying;
            if (!isFlying)
            {
                col.sharedMaterial = EnsureNoFrictionMaterial();
            }

            var ctrl = temp.AddComponent<EnemyController2D>();
            var so = new SerializedObject(ctrl);
            so.FindProperty("enemyType").enumValueIndex = (int)type;
            so.FindProperty("maxHp").intValue = maxHp;
            so.FindProperty("contactDamage").intValue = dmg;
            so.FindProperty("moveSpeed").floatValue = speed;
            so.FindProperty("patrolRange").floatValue = patrolRange;
            so.FindProperty("detectRange").floatValue = detectRange;
            so.FindProperty("isFlying").boolValue = isFlying;
            so.FindProperty("dropItem").enumValueIndex = (int)dropItem;
            so.FindProperty("dropQuantity").intValue = dropQty;
            so.FindProperty("dropSprite").objectReferenceValue = LoadSprite(dropSpritePath);
            var frames = so.FindProperty("animFrames");
            frames.arraySize = 2;
            frames.GetArrayElementAtIndex(0).objectReferenceValue = sp0;
            frames.GetArrayElementAtIndex(1).objectReferenceValue = sp1;
            so.ApplyModifiedPropertiesWithoutUndo();

            var prefab = PrefabUtility.SaveAsPrefabAsset(temp, prefabPath);
            Object.DestroyImmediate(temp);
            return prefab;
        }

        private static void SpawnEnemyInstance(GameObject prefab, Transform parent, string instanceName, Vector3 position)
        {
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            inst.name = instanceName;
            inst.transform.position = position;
            inst.transform.localScale = Vector3.one;
        }

        private static Tile EnsureTile(string tileName, string spritePath, Tile.ColliderType colliderType)
        {
            Directory.CreateDirectory(TilesDir);
            string assetPath = $"{TilesDir}/{tileName}.asset";
            Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(assetPath);
            if (tile == null)
            {
                tile = ScriptableObject.CreateInstance<Tile>();
                AssetDatabase.CreateAsset(tile, assetPath);
            }

            tile.sprite = LoadSprite(spritePath);
            tile.colliderType = colliderType;
            EditorUtility.SetDirty(tile);
            AssetDatabase.SaveAssets();
            return tile;
        }

        private static PhysicsMaterial2D EnsureNoFrictionMaterial()
        {
            Directory.CreateDirectory(PhysicsDir);
            string assetPath = $"{PhysicsDir}/NoFriction.physicsMaterial2D";
            var mat = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(assetPath);
            if (mat == null)
            {
                mat = new PhysicsMaterial2D("NoFriction");
                AssetDatabase.CreateAsset(mat, assetPath);
            }
            mat.friction = 0f;
            mat.bounciness = 0f;
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssets();
            return mat;
        }

        [MenuItem("Lootopia/7. Apply New Monster Assets & Hitboxes")]
        public static void ApplyNewMonsterAssets()
        {
            const string monRoot = "Assets/Sprites/Characters/Monsters";

            // 1. Configure Slime PNGs (320x320, char=179x129, botPad=41, PPU=160 -> ~0.81u tall)
            ConfigurePlayerSpriteFolder($"{monRoot}/Slime/Idle", 160f, new Vector2(0.50f, 41f / 320f), 512);
            ConfigurePlayerSpriteFolder($"{monRoot}/Slime/Move", 160f, new Vector2(0.50f, 41f / 320f), 512);
            ConfigurePlayerSpriteFolder($"{monRoot}/Slime/Attack", 160f, new Vector2(0.50f, 41f / 320f), 512);
            ConfigurePlayerSpriteFolder($"{monRoot}/Slime/Hurt", 160f, new Vector2(0.50f, 41f / 320f), 512);
            ConfigurePlayerSpriteFolder($"{monRoot}/Slime/Death", 160f, new Vector2(0.50f, 41f / 320f), 512);

            // 2. Configure Red Dragon Boss PNGs (640x640, char=629x539, botPad=41, PPU=110 -> 2x scale ~4.90u tall)
            ConfigurePlayerSpriteFolder($"{monRoot}/Dragon/Idle", 110f, new Vector2(0.50f, 41f / 640f), 1024);
            ConfigurePlayerSpriteFolder($"{monRoot}/Dragon/Attack", 110f, new Vector2(0.50f, 41f / 640f), 1024);
            ConfigurePlayerSpriteFolder($"{monRoot}/Dragon/Hurt", 110f, new Vector2(0.50f, 41f / 640f), 1024);
            ConfigurePlayerSpriteFolder($"{monRoot}/Dragon/Death", 110f, new Vector2(0.50f, 41f / 640f), 1024);
            ConfigurePlayerSpriteFolder($"{monRoot}/Dragon/DeathExplosion", 30f, new Vector2(0.50f, 137f / 384f), 512);
            ConfigurePlayerSpriteFolder($"{monRoot}/Dragon/Fireball", 180f, new Vector2(0.50f, 0.50f), 512);

            // 3. Configure Damin & Goblin .aseprite importers (Goblin PPU=10 -> 2x scale ~2.50u tall)
            ConfigureAsepriteAsset($"{monRoot}/Damin/damin_idle.aseprite", 24f);
            ConfigureAsepriteAsset($"{monRoot}/Damin/damin_move.aseprite", 240f);
            ConfigureAsepriteAsset($"{monRoot}/Damin/damin_attack.aseprite", 24f);
            ConfigureAsepriteAsset($"{monRoot}/Damin/damin_fireball.aseprite", 240f);
            ConfigureAsepriteAsset($"{monRoot}/Damin/damin_hurt.aseprite", 24f);
            ConfigureAsepriteAsset($"{monRoot}/Damin/damin_death.aseprite", 24f);

            ConfigureAsepriteAsset($"{monRoot}/Goblin/goblin_idle.aseprite", 10f);
            ConfigureAsepriteAsset($"{monRoot}/Goblin/goblin_run.aseprite", 10f);
            ConfigureAsepriteAsset($"{monRoot}/Goblin/goblin_attack.aseprite", 10f);
            ConfigureAsepriteAsset($"{monRoot}/Goblin/goblin_hurt.aseprite", 10f);
            ConfigureAsepriteAsset($"{monRoot}/Goblin/goblin_death.aseprite", 10f);

            Sprite[] slimeIdle = LoadIndexedSprites($"{monRoot}/Slime/Idle/slime_idle_", 4);
            Sprite[] slimeMove = LoadIndexedSprites($"{monRoot}/Slime/Move/slime_move_", 6);
            Sprite[] slimeAtk = LoadIndexedSprites($"{monRoot}/Slime/Attack/slime_attack_", 5);
            Sprite[] slimeHurt = LoadIndexedSprites($"{monRoot}/Slime/Hurt/slime_hurt_", 4);
            Sprite[] slimeDeath = LoadIndexedSprites($"{monRoot}/Slime/Death/slime_death_", 6);

            Sprite[] dragonIdle = LoadIndexedSprites($"{monRoot}/Dragon/Idle/dragon_idle_", 4);
            Sprite[] dragonAtk = LoadIndexedSprites($"{monRoot}/Dragon/Attack/dragon_attack_", 6);
            Sprite[] dragonFire = LoadIndexedSprites($"{monRoot}/Dragon/Fireball/dragon_fireball_", 10);
            Sprite[] dragonHurt = LoadIndexedSprites($"{monRoot}/Dragon/Hurt/dragon_hurt_", 4);
            Sprite[] dragonDeathExp = LoadIndexedSprites($"{monRoot}/Dragon/DeathExplosion/dragon_death_exp_", 14);
            Sprite[] dragonDeath = dragonDeathExp.Length >= 14 ? dragonDeathExp : LoadIndexedSprites($"{monRoot}/Dragon/Death/dragon_death_", 6);

            Sprite[] daminIdle = LoadAsepriteSprites($"{monRoot}/Damin/damin_idle.aseprite");
            Sprite[] daminMove = LoadAsepriteSprites($"{monRoot}/Damin/damin_move.aseprite");
            Sprite[] daminAtk = LoadAsepriteSprites($"{monRoot}/Damin/damin_attack.aseprite");
            Sprite[] daminFire = LoadAsepriteSprites($"{monRoot}/Damin/damin_fireball.aseprite");
            Sprite[] daminHurt = LoadAsepriteSprites($"{monRoot}/Damin/damin_hurt.aseprite");
            Sprite[] daminDeath = LoadAsepriteSprites($"{monRoot}/Damin/damin_death.aseprite");

            Sprite[] gobIdle = LoadAsepriteSprites($"{monRoot}/Goblin/goblin_idle.aseprite");
            Sprite[] gobRun = LoadAsepriteSprites($"{monRoot}/Goblin/goblin_run.aseprite");
            Sprite[] gobAtk = LoadAsepriteSprites($"{monRoot}/Goblin/goblin_attack.aseprite");
            Sprite[] gobHurt = LoadAsepriteSprites($"{monRoot}/Goblin/goblin_hurt.aseprite");
            Sprite[] gobDeath = LoadAsepriteSprites($"{monRoot}/Goblin/goblin_death.aseprite");

            // Apply to Enemy Prefabs
            ApplyMonsterToPrefab("Assets/Lootopia/Prefabs/Enemies/Slime.prefab", slimeIdle, slimeMove, slimeAtk, slimeHurt, slimeDeath, null, new Vector2(0.95f, 0.75f), new Vector2(0f, 0.375f));
            ApplyMonsterToPrefab("Assets/Lootopia/Prefabs/Enemies/Damin.prefab", daminIdle, daminMove, daminAtk, daminHurt, daminDeath, daminFire, new Vector2(0.95f, 0.95f), new Vector2(0f, 0.55f));
            ApplyMonsterToPrefab("Assets/Lootopia/Prefabs/Enemies/Goblin.prefab", gobIdle, gobRun, gobAtk, gobHurt, gobDeath, null, new Vector2(1.55f, 2.20f), new Vector2(0f, 1.10f));
            ApplyMonsterToPrefab("Assets/Lootopia/Prefabs/Enemies/Dragon.prefab", dragonIdle, dragonIdle, dragonAtk, dragonHurt, dragonDeath, dragonFire, new Vector2(3.90f, 4.00f), new Vector2(0f, 2.00f));

            // Apply to all Enemy instances in LootopiaCity.unity
            string prevScene = EditorSceneManager.GetActiveScene().path;
            EditorSceneManager.OpenScene("Assets/Lootopia/Scenes/LootopiaCity.unity");
            var enemies = Object.FindObjectsByType<EnemyController2D>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            int updated = 0;
            for (int i = 0; i < enemies.Length; i++)
            {
                var e = enemies[i];
                if (e == null) continue;
                switch (e.Type)
                {
                    case EnemyType.Slime:
                        ApplyMonsterToObject(e.gameObject, slimeIdle, slimeMove, slimeAtk, slimeHurt, slimeDeath, null, new Vector2(0.95f, 0.75f), new Vector2(0f, 0.375f));
                        updated++;
                        break;
                    case EnemyType.Damin:
                        ApplyMonsterToObject(e.gameObject, daminIdle, daminMove, daminAtk, daminHurt, daminDeath, daminFire, new Vector2(0.95f, 0.95f), new Vector2(0f, 0.55f));
                        updated++;
                        break;
                    case EnemyType.Goblin:
                        ApplyMonsterToObject(e.gameObject, gobIdle, gobRun, gobAtk, gobHurt, gobDeath, null, new Vector2(1.55f, 2.20f), new Vector2(0f, 1.10f));
                        updated++;
                        break;
                    case EnemyType.Dragon:
                        ApplyMonsterToObject(e.gameObject, dragonIdle, dragonIdle, dragonAtk, dragonHurt, dragonDeath, dragonFire, new Vector2(3.90f, 4.00f), new Vector2(0f, 2.00f));
                        updated++;
                        break;
                }
            }
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());

            if (!string.IsNullOrEmpty(prevScene) && prevScene != "Assets/Lootopia/Scenes/LootopiaCity.unity")
            {
                EditorSceneManager.OpenScene(prevScene);
            }

            Debug.Log($"[LootopiaSceneBuilder] Applied new monster designs to {updated} scene instances + 4 prefabs (Slime={slimeIdle.Length}, Damin={daminIdle.Length}/{daminFire.Length}fb, Goblin={gobIdle.Length}, Dragon={dragonIdle.Length}/{dragonFire.Length}fb).");
        }

        private static void ConfigureAsepriteAsset(string assetPath, float ppu)
        {
            var importer = AssetImporter.GetAtPath(assetPath);
            if (importer == null) return;
            var so = new SerializedObject(importer);
            bool changed = false;
            var spPpu = so.FindProperty("m_TextureImporterSettings.m_SpritePixelsToUnits");
            if (spPpu != null && !Mathf.Approximately(spPpu.floatValue, ppu))
            {
                spPpu.floatValue = ppu;
                changed = true;
            }
            var spFilter = so.FindProperty("m_TextureImporterSettings.m_TextureSettings.m_FilterMode");
            if (spFilter != null && spFilter.intValue != (int)FilterMode.Point)
            {
                spFilter.intValue = (int)FilterMode.Point;
                changed = true;
            }
            if (changed)
            {
                so.ApplyModifiedPropertiesWithoutUndo();
                importer.SaveAndReimport();
            }
        }

        private static Sprite[] LoadAsepriteSprites(string assetPath)
        {
            var objs = AssetDatabase.LoadAllAssetsAtPath(assetPath);
            var list = new System.Collections.Generic.List<Sprite>();
            for (int i = 0; i < objs.Length; i++)
            {
                if (objs[i] is Sprite sp) list.Add(sp);
            }
            list.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            return list.ToArray();
        }

        private static void ApplyMonsterToPrefab(string prefabPath, Sprite[] idle, Sprite[] move, Sprite[] atk, Sprite[] hurt, Sprite[] death, Sprite[] proj, Vector2 colSize, Vector2 colOffset)
        {
            var root = PrefabUtility.LoadPrefabContents(prefabPath);
            if (root == null) return;
            ApplyMonsterToObject(root, idle, move, atk, hurt, death, proj, colSize, colOffset);
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            PrefabUtility.UnloadPrefabContents(root);
        }

        private static void ApplyMonsterToObject(GameObject go, Sprite[] idle, Sprite[] move, Sprite[] atk, Sprite[] hurt, Sprite[] death, Sprite[] proj, Vector2 colSize, Vector2 colOffset)
        {
            var sr = go.GetComponent<SpriteRenderer>();
            if (sr != null && idle != null && idle.Length > 0) sr.sprite = idle[0];

            var col = go.GetComponent<BoxCollider2D>();
            if (col != null)
            {
                col.size = colSize;
                col.offset = colOffset;
            }

            var ctrl = go.GetComponent<EnemyController2D>();
            if (ctrl != null)
            {
                var so = new SerializedObject(ctrl);
                SetSpriteArrayProp(so, "animFrames", idle);
                SetSpriteArrayProp(so, "idleFrames", idle);
                SetSpriteArrayProp(so, "moveFrames", move);
                SetSpriteArrayProp(so, "attackFrames", atk);
                SetSpriteArrayProp(so, "hurtFrames", hurt);
                SetSpriteArrayProp(so, "deathFrames", death);
                SetSpriteArrayProp(so, "projectileFrames", proj);
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(ctrl);
            }
        }

        [MenuItem("Lootopia/6. Apply New Player Character Sprites")]
        public static void ApplyNewPlayerCharacterSprites()
        {
            ConfigureNewPlayerSprites();

            const string baseDir = "Assets/Sprites/Characters/Player/Sprites";
            Sprite[] idle = LoadIndexedSprites($"{baseDir}/Idle/player_idle_", 5);
            Sprite[] run = LoadIndexedSprites($"{baseDir}/Run/player_run_", 4);
            Sprite[] jump = LoadIndexedSprites($"{baseDir}/Jump/player_jump_", 3);
            Sprite[] dash = LoadIndexedSprites($"{baseDir}/Dash/player_dash_", 3);
            Sprite[] hurt = LoadIndexedSprites($"{baseDir}/Hurt/player_hurt_", 5);
            Sprite[] death = LoadIndexedSprites($"{baseDir}/Death/player_death_", 10);
            Sprite[] atk1 = LoadIndexedSprites($"{baseDir}/Attack1/player_attack1_", 6);
            Sprite[] atk2 = LoadIndexedSprites($"{baseDir}/Attack2/player_attack2_", 6);
            Sprite[] ult = LoadIndexedSprites($"{baseDir}/Ultimate/player_ultimate_", 16);

            // 1. Update Julian.prefab directly
            const string prefabPath = "Assets/Lootopia/Prefabs/Julian.prefab";
            var prefabRoot = PrefabUtility.LoadPrefabContents(prefabPath);
            if (prefabRoot != null)
            {
                ApplySpritesToPlayerObject(prefabRoot, idle, run, jump, dash, hurt, death, atk1, atk2, ult);
                PrefabUtility.SaveAsPrefabAsset(prefabRoot, prefabPath);
                PrefabUtility.UnloadPrefabContents(prefabRoot);
            }

            // 2. Update Julian in LootopiaCity.unity
            var prevScene = EditorSceneManager.GetActiveScene().path;
            EditorSceneManager.OpenScene("Assets/Lootopia/Scenes/LootopiaCity.unity");
            var player = Object.FindFirstObjectByType<PlayerController2D>();
            if (player != null)
            {
                ApplySpritesToPlayerObject(player.gameObject, idle, run, jump, dash, hurt, death, atk1, atk2, ult);
                EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
                EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            }

            if (!string.IsNullOrEmpty(prevScene) && prevScene != "Assets/Lootopia/Scenes/LootopiaCity.unity")
            {
                EditorSceneManager.OpenScene(prevScene);
            }

            Debug.Log($"[LootopiaSceneBuilder] Applied new player sprites: idle={idle.Length}, run={run.Length}, jump={jump.Length}, dash={dash.Length}, hurt={hurt.Length}, death={death.Length}, atk1={atk1.Length}, atk2={atk2.Length}, ult={ult.Length}");
        }

        private static void ConfigureNewPlayerSprites()
        {
            const string baseDir = "Assets/Sprites/Characters/Player/Sprites";
            ConfigurePlayerSpriteFolder($"{baseDir}/Idle", 180f, new Vector2(0.50f, 20f / 320f), 512);
            ConfigurePlayerSpriteFolder($"{baseDir}/Run", 180f, new Vector2(0.50f, 20f / 320f), 512);
            ConfigurePlayerSpriteFolder($"{baseDir}/Jump", 180f, new Vector2(0.50f, 20f / 320f), 512);
            ConfigurePlayerSpriteFolder($"{baseDir}/Dash", 180f, new Vector2(0.50f, 20f / 320f), 512);
            ConfigurePlayerSpriteFolder($"{baseDir}/Hurt", 180f, new Vector2(0.50f, 20f / 320f), 512);
            ConfigurePlayerSpriteFolder($"{baseDir}/Death", 180f, new Vector2(0.50f, 20f / 320f), 512);
            ConfigurePlayerSpriteFolder($"{baseDir}/Attack1", 180f, new Vector2(160f / 800f, 90f / 640f), 1024);
            ConfigurePlayerSpriteFolder($"{baseDir}/Attack2", 180f, new Vector2(160f / 800f, 90f / 640f), 1024);
            ConfigurePlayerSpriteFolder($"{baseDir}/Ultimate", 180f, new Vector2(160f / 2960f, 110f / 800f), 4096);
        }

        private static void ConfigurePlayerSpriteFolder(string folderPath, float ppu, Vector2 pivot, int maxSize)
        {
            if (!Directory.Exists(folderPath)) return;
            string[] files = Directory.GetFiles(folderPath, "*.png");
            for (int i = 0; i < files.Length; i++)
            {
                string assetPath = files[i].Replace('\\', '/');
                var ti = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (ti == null) continue;

                var settings = new TextureImporterSettings();
                ti.ReadTextureSettings(settings);
                bool changed = false;

                if (ti.textureType != TextureImporterType.Sprite) { ti.textureType = TextureImporterType.Sprite; changed = true; }
                if (ti.spriteImportMode != SpriteImportMode.Single) { ti.spriteImportMode = SpriteImportMode.Single; settings.spriteMode = (int)SpriteImportMode.Single; changed = true; }
                if (ti.filterMode != FilterMode.Point) { ti.filterMode = FilterMode.Point; settings.filterMode = FilterMode.Point; changed = true; }
                if (ti.textureCompression != TextureImporterCompression.Uncompressed) { ti.textureCompression = TextureImporterCompression.Uncompressed; changed = true; }
                if (ti.mipmapEnabled) { ti.mipmapEnabled = false; settings.mipmapEnabled = false; changed = true; }
                if (ti.maxTextureSize != maxSize) { ti.maxTextureSize = maxSize; changed = true; }
                if (!Mathf.Approximately(ti.spritePixelsPerUnit, ppu)) { ti.spritePixelsPerUnit = ppu; settings.spritePixelsPerUnit = ppu; changed = true; }
                if (settings.spriteAlignment != (int)SpriteAlignment.Custom || Vector2.Distance(settings.spritePivot, pivot) > 0.002f)
                {
                    settings.spriteAlignment = (int)SpriteAlignment.Custom;
                    settings.spritePivot = pivot;
                    changed = true;
                }

                if (changed)
                {
                    ti.SetTextureSettings(settings);
                    ti.SaveAndReimport();
                }
            }
        }

        private static Sprite[] LoadIndexedSprites(string prefix, int count)
        {
            var list = new System.Collections.Generic.List<Sprite>(count);
            for (int i = 0; i < count; i++)
            {
                var sp = AssetDatabase.LoadAssetAtPath<Sprite>($"{prefix}{i}.png");
                if (sp != null) list.Add(sp);
            }
            return list.ToArray();
        }

        private static void ApplySpritesToPlayerObject(
            GameObject playerGo,
            Sprite[] idle, Sprite[] run, Sprite[] jump, Sprite[] dash,
            Sprite[] hurt, Sprite[] death, Sprite[] atk1, Sprite[] atk2, Sprite[] ult)
        {
            var sr = playerGo.GetComponent<SpriteRenderer>();
            if (sr != null && idle.Length > 0) sr.sprite = idle[0];

            var anim = playerGo.GetComponent<PlayerSpriteAnimator>();
            if (anim != null)
            {
                var so = new SerializedObject(anim);
                SetSpriteArrayProp(so, "idleFrames", idle);
                SetSpriteArrayProp(so, "runFrames", run);
                SetSpriteArrayProp(so, "jumpFrames", jump);
                so.FindProperty("jumpSprite").objectReferenceValue = jump.Length > 0 ? jump[0] : null;
                so.FindProperty("fallSprite").objectReferenceValue = jump.Length > 0 ? jump[jump.Length - 1] : null;
                SetSpriteArrayProp(so, "dashFrames", dash);
                SetSpriteArrayProp(so, "attack1Frames", atk1);
                SetSpriteArrayProp(so, "attack2Frames", atk2);
                SetSpriteArrayProp(so, "powerStrikeFrames", ult);
                SetSpriteArrayProp(so, "hurtFrames", hurt);
                SetSpriteArrayProp(so, "deathFrames", death);
                so.FindProperty("idleFps").floatValue = 6f;
                so.FindProperty("runFps").floatValue = 10f;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(anim);
            }
        }

        private static void SetSpriteArrayProp(SerializedObject so, string propName, Sprite[] sprites)
        {
            var sp = so.FindProperty(propName);
            if (sp == null) return;
            sp.arraySize = sprites != null ? sprites.Length : 0;
            for (int i = 0; i < sp.arraySize; i++)
            {
                sp.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
            }
        }

        private static Sprite LoadSprite(string assetPath)
        {
            Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
            if (sp == null)
            {
                Debug.LogWarning($"[LootopiaSceneBuilder] Sprite not found at '{assetPath}'. Run 'Lootopia/1. Generate Placeholder Art' first.");
            }
            return sp;
        }

        private static void CreateBuilding(Transform parent, string name, Sprite sprite, float x, float y, int sortingOrder, string rooftopSignText, float scale = 1f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(x, y, 0f);
            go.transform.localScale = Vector3.one * scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingLayerName = "Midground";
            sr.sortingOrder = sortingOrder;

            // Trigger footprint collider so building bounds/entrances are defined without blocking horizontal walking
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            if (sprite != null)
            {
                col.size = new Vector2(sprite.bounds.size.x * 0.85f, sprite.bounds.size.y * 0.65f);
                col.offset = new Vector2(0f, sprite.bounds.size.y * 0.325f);
            }

            if (!string.IsNullOrEmpty(rooftopSignText) && sprite != null)
            {
                var signGo = new GameObject("RooftopSign");
                signGo.transform.SetParent(go.transform, false);
                float signY = sprite.bounds.size.y - (rooftopSignText == "LOOTOPIA" ? 0.32f : 0.25f);
                signGo.transform.localPosition = new Vector3(0f, signY, 0f);
                var tmp = signGo.AddComponent<TextMeshPro>();
                tmp.text = rooftopSignText;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.color = rooftopSignText == "LOOTOPIA"
                    ? new Color(0.68f, 0.96f, 0.94f, 1f)
                    : new Color(0.45f, 0.22f, 0.32f, 1f);
                LootopiaTypography.ApplyStyle(tmp, LootopiaTextStyle.Heading, rooftopSignText == "LOOTOPIA" ? 3.2f : 2.6f);
                tmp.rectTransform.sizeDelta = new Vector2(3.0f, 0.8f);
                var mr = signGo.GetComponent<MeshRenderer>();
                if (mr != null)
                {
                    mr.sortingLayerName = "Midground";
                    mr.sortingOrder = sortingOrder + 1;
                }
            }
        }

        private static Sprite CreateSolidWhiteSprite()
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            var cols = new[] { Color.white, Color.white, Color.white, Color.white };
            tex.SetPixels(cols);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 2f);
        }

        private static GameObject CreateProp(Transform parent, string name, Sprite sprite, float x, float y, string sortingLayer, int sortingOrder, float scale = 1f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(x, y, 0f);
            go.transform.localScale = Vector3.one * scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingLayerName = sortingLayer;
            sr.sortingOrder = sortingOrder;
            return go;
        }

        private static void CreateLamp(Transform parent, Vector3 pos, Sprite sprite, int index, float scale = 1f)
        {
            var go = new GameObject($"StreetLamp_{index}");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingLayerName = "Midground";
            sr.sortingOrder = 6;

            var lightGo = new GameObject("LampLight");
            lightGo.transform.SetParent(go.transform, false);
            lightGo.transform.localPosition = new Vector3(0.28f, 2.78f, 0f);
            var light = lightGo.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.color = new Color(1f, 0.90f, 0.65f, 1f);
            light.pointLightOuterRadius = 4.5f;
            light.intensity = 0.45f;
            ApplyAllSortingLayersToLight(light);
        }

        private static void ApplyAllSortingLayersToLight(Light2D light)
        {
            if (light == null) return;
            var so = new SerializedObject(light);
            var prop = so.FindProperty("m_ApplyToSortingLayers");
            if (prop != null && prop.isArray)
            {
                var layers = SortingLayer.layers;
                prop.arraySize = layers.Length;
                for (int i = 0; i < layers.Length; i++)
                {
                    prop.GetArrayElementAtIndex(i).intValue = layers[i].id;
                }
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void CreateCrystal(Transform parent, Vector3 pos, Sprite sprite, float phaseOffset)
        {
            var go = new GameObject("CityCrystal");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingLayerName = "Midground";
            sr.sortingOrder = 5;
            var bob = go.AddComponent<FloatingBob>();
            var so = new SerializedObject(bob);
            so.FindProperty("phaseOffset").floatValue = phaseOffset;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CreateParallaxSprite(Transform parent, string name, string spritePath, Vector3 pos, Vector2 size, string sortingLayer, int order, float factorX, float factorY, float scaleY = 1f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(1f, scaleY, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = LoadSprite(spritePath);
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = size;
            sr.sortingLayerName = sortingLayer;
            sr.sortingOrder = order;

            var parallax = go.AddComponent<ParallaxLayer>();
            var so = new SerializedObject(parallax);
            so.FindProperty("factorX").floatValue = factorX;
            so.FindProperty("factorY").floatValue = factorY;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CreateWall(Transform parent, string name, Vector3 pos, Vector2 size, int layer)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.layer = layer;
            var col = go.AddComponent<BoxCollider2D>();
            col.size = size;
        }

        private static TextMeshProUGUI CreateTmpTextObject(
            Transform parent, string name, string textValue, TMP_FontAsset fontAsset,
            LootopiaTextStyle style, float fontSize, Color color, TextAlignmentOptions alignment,
            Vector2 anchorPos, Vector2 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorPos;
            rt.anchorMax = anchorPos;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = size;

            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = textValue;
            tmp.color = color;
            tmp.alignment = alignment;
            if (fontAsset != null) tmp.font = fontAsset;
            LootopiaTypography.ApplyStyle(tmp, style, fontSize);
            return tmp;
        }

        private static Button CreateMenuButton(
            Transform parent, string name, string label, TMP_FontAsset fontAsset,
            Sprite panelSprite, Color textColor, Vector2 anchorPos, Vector2 size, Sprite icon = null, float fontSize = 32f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorPos;
            rt.anchorMax = anchorPos;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = size;

            var img = go.AddComponent<Image>();
            img.sprite = panelSprite;
            img.type = Image.Type.Sliced;
            img.color = Color.white;

            var btn = go.AddComponent<Button>();
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.92f, 0.97f, 1f, 1f);
            colors.pressedColor = new Color(0.76f, 0.75f, 0.84f, 1f);
            colors.selectedColor = new Color(0.95f, 0.98f, 1f, 1f);
            colors.disabledColor = new Color(0.72f, 0.72f, 0.76f, 0.65f);
            btn.colors = colors;

            float leftPad = 16f;
            if (icon != null)
            {
                bool compact = size.y <= 58f;
                var iconGo = new GameObject("Icon");
                iconGo.transform.SetParent(go.transform, false);
                var irt = iconGo.AddComponent<RectTransform>();
                irt.anchorMin = new Vector2(0f, 0.5f);
                irt.anchorMax = new Vector2(0f, 0.5f);
                irt.offsetMin = compact ? new Vector2(14f, -13f) : new Vector2(24f, -20f);
                irt.offsetMax = compact ? new Vector2(40f, 13f) : new Vector2(64f, 20f);
                var iImg = iconGo.AddComponent<Image>();
                iImg.sprite = icon;
                iImg.preserveAspect = true;
                iImg.raycastTarget = false;
                leftPad = compact ? 46f : 70f;
            }

            var labelGo = new GameObject("Text");
            labelGo.transform.SetParent(go.transform, false);
            var labelRt = labelGo.AddComponent<RectTransform>();
            labelRt.anchorMin = Vector2.zero;
            labelRt.anchorMax = Vector2.one;
            labelRt.offsetMin = new Vector2(leftPad, 4f);
            labelRt.offsetMax = new Vector2(-16f, -4f);

            var tmp = labelGo.AddComponent<TextMeshProUGUI>();
            tmp.text = label;
            tmp.color = textColor;
            tmp.alignment = TextAlignmentOptions.Center;
            if (fontAsset != null) tmp.font = fontAsset;
            LootopiaTypography.ApplyStyle(tmp, LootopiaTextStyle.Button, fontSize);
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 13f;
            tmp.fontSizeMax = fontSize;

            return btn;
        }
    }
}
