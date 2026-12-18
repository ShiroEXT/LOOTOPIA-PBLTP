using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Lootopia.Editor
{
    public static class LootopiaArtGenerator
    {
        private const string ArtRoot = "Assets/Lootopia/Art/Generated";
        private const float SpritePPU = 32f;

        // Harmonious Soft Pastel Urban-Fantasy Palette
        private static readonly Color32 Clear = new Color32(0, 0, 0, 0);
        private static readonly Color32 Outline = new Color32(42, 34, 38, 255);

        private static readonly Color32 Skin = new Color32(246, 206, 172, 255);
        private static readonly Color32 SkinShade = new Color32(216, 166, 132, 255);
        private static readonly Color32 HairDark = new Color32(84, 52, 36, 255);
        private static readonly Color32 Hair = new Color32(118, 76, 50, 255);
        private static readonly Color32 HairLight = new Color32(162, 112, 76, 255);
        private static readonly Color32 HoodieDark = new Color32(44, 114, 112, 255);
        private static readonly Color32 Hoodie = new Color32(72, 166, 158, 255);
        private static readonly Color32 HoodieLight = new Color32(124, 212, 202, 255);
        private static readonly Color32 ScarfDark = new Color32(186, 94, 56, 255);
        private static readonly Color32 Scarf = new Color32(230, 134, 84, 255);
        private static readonly Color32 ScarfLight = new Color32(250, 182, 132, 255);
        private static readonly Color32 Pants = new Color32(68, 80, 108, 255);
        private static readonly Color32 PantsShade = new Color32(48, 58, 82, 255);
        private static readonly Color32 Shoes = new Color32(74, 54, 44, 255);
        private static readonly Color32 ShoesHi = new Color32(112, 84, 66, 255);
        private static readonly Color32 Backpack = new Color32(150, 102, 64, 255);
        private static readonly Color32 BackpackDark = new Color32(108, 70, 44, 255);
        private static readonly Color32 BackpackTrim = new Color32(218, 174, 120, 255);

        // CityReference Matching Urban Pastel Palette
        private static readonly Color32 CityOutline = new Color32(54, 50, 94, 255);
        private static readonly Color32 BackOutline = new Color32(78, 76, 122, 255);
        private static readonly Color32 UrbanCream = new Color32(255, 254, 230, 255);
        private static readonly Color32 UrbanCreamShade = new Color32(233, 230, 204, 255);
        private static readonly Color32 UrbanTealLight = new Color32(128, 223, 223, 255);
        private static readonly Color32 UrbanTealMid = new Color32(95, 163, 171, 255);
        private static readonly Color32 UrbanTealDark = new Color32(61, 110, 125, 255);
        private static readonly Color32 UrbanPinkLight = new Color32(255, 173, 189, 255);
        private static readonly Color32 UrbanPinkMid = new Color32(232, 121, 155, 255);
        private static readonly Color32 UrbanPinkDark = new Color32(205, 94, 143, 255);
        private static readonly Color32 UrbanPurpleLight = new Color32(176, 152, 232, 255);
        private static readonly Color32 UrbanPurpleMid = new Color32(146, 118, 214, 255);
        private static readonly Color32 UrbanPurpleDark = new Color32(110, 88, 173, 255);
        private static readonly Color32 UrbanGlass = new Color32(117, 151, 213, 255);
        private static readonly Color32 UrbanGlassHi = new Color32(194, 224, 248, 255);
        private static readonly Color32 UrbanGlassDark = new Color32(76, 102, 156, 255);
        private static readonly Color32 SlateDark = new Color32(54, 57, 68, 255);
        private static readonly Color32 SlateMid = new Color32(94, 102, 118, 255);
        private static readonly Color32 SlateLight = new Color32(146, 156, 172, 255);
        private static readonly Color32 ConcreteMid = new Color32(142, 148, 158, 255);
        private static readonly Color32 ConcreteLight = new Color32(188, 194, 204, 255);
        private static readonly Color32 UrbanAmber = new Color32(255, 216, 118, 255);
        private static readonly Color32 UrbanWarmWin = new Color32(255, 240, 174, 255);

        [MenuItem("Lootopia/1. Generate Placeholder Art")]
        public static void GenerateAll()
        {
            GenerateJulianSprites();
            GenerateTiles();
            GenerateHighResBackgrounds();
            GenerateProps();
            GenerateUrbanAssets();
            GenerateUiSprites();
            GenerateEnemies();
            GenerateItems();
            GenerateVfx();
            GenerateMerchant();
            GenerateUiIcons();

            AssetDatabase.Refresh();
            Debug.Log("[LootopiaArtGenerator] High-fidelity 32-PPU sprites, urban district assets & HD backgrounds generated.");
        }

        // =========================================================================
        // A. HIGH-RESOLUTION SMOOTH PAINTERLY BACKGROUNDS (Bilinear, Uncompressed)
        // =========================================================================

        private static void GenerateHighResBackgrounds()
        {
            string folder = ArtRoot + "/Backgrounds";

            // 1. bg_sky (1024x512, seamless horizontal, PPU=45 => ~22.7 x 11.4 world units)
            var sky = CreateCanvas(1024, 512);
            PaintSmoothSky(sky, true);
            PaintSoftClouds(sky, 1024, 512, true);
            SaveTexture(sky, folder, "bg_sky", 45f, SpriteAlignment.BottomCenter, FilterMode.Bilinear, TextureWrapMode.Repeat, true, 2048);

            // 2. bg_mountains (1024x448, seamless 3-layer atmospheric mountain range, PPU=64 => 16 x 7.0 units)
            var mtn = CreateCanvas(1024, 448);
            PaintDetailedMountains(mtn, 1024, 448, true);
            SaveTexture(mtn, folder, "bg_mountains", 64f, SpriteAlignment.BottomCenter, FilterMode.Bilinear, TextureWrapMode.Repeat, true, 2048);

            // 3. bg_city_far (1024x320, detailed misty distant storybook town, PPU=64 => 16 x 5.0 units)
            var far = CreateCanvas(1024, 320);
            PaintDetailedDistantTown(far, 1024, 320, 2026);
            SaveTexture(far, folder, "bg_city_far", 64f, SpriteAlignment.BottomCenter, FilterMode.Bilinear, TextureWrapMode.Repeat, true, 2048);

            // 4. bg_city_near (1024x256, lush rolling pastel hills & distant foliage, PPU=64 => 16 x 4.0 units)
            var near = CreateCanvas(1024, 256);
            PaintSmoothRollingHills(near, 1024, 256);
            SaveTexture(near, folder, "bg_city_near", 64f, SpriteAlignment.BottomCenter, FilterMode.Bilinear, TextureWrapMode.Repeat, true, 2048);
        }

        private static void PaintSmoothSky(Texture2D tex, bool includeWarmHorizon)
        {
            int w = tex.width;
            int h = tex.height;
            Color[] pixels = new Color[w * h];

            Color cTop = new Color(0.41f, 0.57f, 0.65f, 1f);
            Color cMid = new Color(0.64f, 0.77f, 0.77f, 1f);
            Color cLow = new Color(0.88f, 0.87f, 0.79f, 1f);
            Color cHoriz = includeWarmHorizon ? new Color(0.96f, 0.88f, 0.76f, 1f) : cLow;

            // Gentle sunlit radial glow on upper-right horizon
            Vector2 sunPos = new Vector2(w * 0.76f, h * 0.44f);
            float sunRadius = h * 0.65f;

            for (int y = 0; y < h; y++)
            {
                float t = y / (float)(h - 1);
                Color rowCol;
                if (t < 0.25f) rowCol = Color.Lerp(cHoriz, cLow, SmoothStep(0f, 0.25f, t));
                else if (t < 0.62f) rowCol = Color.Lerp(cLow, cMid, SmoothStep(0.25f, 0.62f, t));
                else rowCol = Color.Lerp(cMid, cTop, SmoothStep(0.62f, 1f, t));

                for (int x = 0; x < w; x++)
                {
                    float dx = x - sunPos.x;
                    float dy = y - sunPos.y;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float glow = Mathf.Pow(Mathf.Clamp01(1f - dist / sunRadius), 2.4f) * 0.22f;
                    Color c = Color.Lerp(rowCol, new Color(1f, 0.96f, 0.86f, 1f), glow);
                    pixels[y * w + x] = c;
                }
            }

            tex.SetPixels(pixels);
        }

        private static void PaintSoftClouds(Texture2D tex, int w, int h, bool tileX)
        {
            Color[] pixels = tex.GetPixels();
            // Carefully composed billowing pastel clouds
            (float cx, float cy, float rx, float ry, float alpha)[] cloudClusters =
            {
                (0.14f, 0.78f, 0.085f, 0.065f, 0.88f),
                (0.39f, 0.84f, 0.105f, 0.072f, 0.92f),
                (0.66f, 0.75f, 0.090f, 0.062f, 0.86f),
                (0.89f, 0.82f, 0.080f, 0.058f, 0.90f),
                (0.25f, 0.62f, 0.065f, 0.042f, 0.60f),
                (0.54f, 0.64f, 0.070f, 0.045f, 0.62f),
                (0.80f, 0.60f, 0.060f, 0.038f, 0.55f)
            };

            Color cloudTop = new Color(0.99f, 0.97f, 0.93f, 1f);
            Color cloudMid = new Color(0.94f, 0.91f, 0.87f, 1f);
            Color cloudBot = new Color(0.77f, 0.79f, 0.82f, 1f);

            foreach (var cl in cloudClusters)
            {
                float baseCx = cl.cx * w;
                float baseCy = cl.cy * h;
                float rx = cl.rx * w;
                float ry = cl.ry * h;

                // 5 overlapping soft puffs per cloud for organic billowing silhouette
                (float ox, float oy, float sx, float sy)[] puffs =
                {
                    (-0.55f, -0.10f, 0.48f, 0.52f),
                    (-0.22f,  0.18f, 0.56f, 0.72f),
                    ( 0.08f,  0.26f, 0.62f, 0.80f),
                    ( 0.36f,  0.10f, 0.52f, 0.64f),
                    ( 0.60f, -0.12f, 0.44f, 0.46f),
                    ( 0.00f, -0.18f, 0.92f, 0.44f)
                };

                int minY = Mathf.Max(0, Mathf.FloorToInt(baseCy - ry * 1.1f));
                int maxY = Mathf.Min(h - 1, Mathf.CeilToInt(baseCy + ry * 1.3f));
                int spanX = Mathf.CeilToInt(rx * 1.4f);

                for (int y = minY; y <= maxY; y++)
                {
                    for (int dx = -spanX; dx <= spanX; dx++)
                    {
                        int px = Mathf.FloorToInt(baseCx) + dx;
                        if (tileX)
                        {
                            px = ((px % w) + w) % w;
                        }
                        else if (px < 0 || px >= w) continue;

                        float field = 0f;
                        for (int i = 0; i < puffs.Length; i++)
                        {
                            float pdx = (dx - puffs[i].ox * rx) / (puffs[i].sx * rx);
                            float pdy = ((y - baseCy) - puffs[i].oy * ry) / (puffs[i].sy * ry);
                            float d2 = pdx * pdx + pdy * pdy;
                            if (d2 < 1.2f)
                            {
                                field = Mathf.Max(field, 1f - d2);
                            }
                        }

                        // Flatten cloud base gently for realistic cumulus shape
                        float relY = (y - baseCy) / Mathf.Max(1f, ry);
                        if (relY < -0.25f)
                        {
                            field *= Mathf.Clamp01(1f - (-0.25f - relY) * 2.2f);
                        }

                        float a = SmoothStep(0.12f, 0.58f, field) * cl.alpha;
                        if (a <= 0.004f) continue;

                        float shadeT = Mathf.Clamp01((relY + 0.45f) / 1.15f);
                        Color cc = shadeT < 0.45f
                            ? Color.Lerp(cloudBot, cloudMid, shadeT / 0.45f)
                            : Color.Lerp(cloudMid, cloudTop, (shadeT - 0.45f) / 0.55f);

                        int idx = y * w + px;
                        pixels[idx] = Color.Lerp(pixels[idx], cc, a);
                        pixels[idx].a = 1f;
                    }
                }
            }

            tex.SetPixels(pixels);
        }

        private static void PaintDetailedMountains(Texture2D tex, int w, int h, bool transparentSky)
        {
            Color[] pixels = transparentSky ? new Color[w * h] : tex.GetPixels();
            if (transparentSky)
            {
                for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.clear;
            }

            Color mistCol = new Color(0.86f, 0.89f, 0.85f, 1f);

            // Layer 1: Distant majestic broad alpine range (soft misty sage-blue)
            PaintMountainLayer(pixels, w, h, 0.28f, 0.66f, 2, 0.6f,
                new Color(0.56f, 0.68f, 0.70f, 1f),
                new Color(0.71f, 0.80f, 0.79f, 1f),
                mistCol, 0.56f, transparentSky, false);

            // Layer 2: Mid-distance gently sculpted mountain ridges
            PaintMountainLayer(pixels, w, h, 0.18f, 0.50f, 3, 2.1f,
                new Color(0.45f, 0.59f, 0.57f, 1f),
                new Color(0.60f, 0.72f, 0.66f, 1f),
                mistCol, 0.40f, transparentSky, false);

            // Layer 3: Soft forested foothills with gentle pine canopy silhouettes
            PaintMountainLayer(pixels, w, h, 0.11f, 0.34f, 4, 3.8f,
                new Color(0.36f, 0.50f, 0.46f, 1f),
                new Color(0.49f, 0.63f, 0.54f, 1f),
                mistCol, 0.24f, transparentSky, true);

            tex.SetPixels(pixels);
        }

        private static void PaintMountainLayer(
            Color[] pixels, int w, int h,
            float minFrac, float maxFrac, int baseFreq, float phase,
            Color shadowCol, Color sunlitCol, Color mistCol, float mistStrength,
            bool transparentCanvas, bool pineDetail = false)
        {
            float[] heights = new float[w];
            for (int x = 0; x < w; x++)
            {
                float u = (x / (float)w) * Mathf.PI * 2f;
                // Broad, natural, seamless mountain silhouettes (no spiky needles!)
                float hWave =
                    (Mathf.Sin(u * baseFreq + phase) * 0.5f + 0.5f) * 0.52f +
                    (Mathf.Sin(u * (baseFreq + 1) + phase * 1.9f + 1.1f) * 0.5f + 0.5f) * 0.26f +
                    (Mathf.Cos(u * (baseFreq * 2 + 1) + phase * 2.7f) * 0.5f + 0.5f) * 0.15f +
                    (Mathf.Sin(u * (baseFreq * 4) + phase * 0.7f) * 0.5f + 0.5f) * 0.07f;

                if (pineDetail)
                {
                    float trees = (Mathf.Sin(u * 46f) * 0.5f + 0.5f) * 0.024f +
                                  (Mathf.Cos(u * 92f + 0.8f) * 0.5f + 0.5f) * 0.014f;
                    hWave = Mathf.Clamp01(hWave + trees);
                }

                heights[x] = Mathf.Lerp(minFrac * h, maxFrac * h, hWave);
            }

            // Smooth wide-window slope for natural diagonal shading (no vertical stripes!)
            int slopeSpan = Mathf.Max(6, w / 48);
            for (int x = 0; x < w; x++)
            {
                int prevX = (x - slopeSpan + w) % w;
                int nextX = (x + slopeSpan) % w;
                float slope = (heights[nextX] - heights[prevX]) / (slopeSpan * 2f);
                float lit = SmoothStep(-0.45f, 0.45f, -slope);
                float peakH = heights[x];

                int topY = Mathf.Min(h - 1, Mathf.CeilToInt(peakH + 1f));
                for (int y = 0; y <= topY; y++)
                {
                    float edgeAlpha = Mathf.Clamp01(peakH - y + 0.5f);
                    if (edgeAlpha <= 0.005f) continue;

                    float heightRatio = Mathf.Clamp01(y / Mathf.Max(1f, peakH));
                    // Soft height-based + directional sunlit gradient
                    float diagLight = Mathf.Clamp01(lit * 0.65f + heightRatio * 0.35f);
                    Color baseCol = Color.Lerp(shadowCol, sunlitCol, diagLight);

                    // Atmospheric valley mist fading smoothly toward base
                    float mist = Mathf.Pow(Mathf.Clamp01(1f - heightRatio), 1.6f) * mistStrength;
                    Color col = Color.Lerp(baseCol, mistCol, mist);

                    // Subtle warm sunlit crest highlight
                    float crestDist = Mathf.Max(0f, peakH - y);
                    if (crestDist < 4f)
                    {
                        float rim = Mathf.Clamp01(1f - crestDist / 4f) * (0.18f + 0.22f * lit);
                        col = Color.Lerp(col, new Color(0.92f, 0.95f, 0.89f, 1f), rim);
                    }

                    int idx = y * w + x;
                    Color dst = pixels[idx];
                    if (!transparentCanvas || dst.a > 0.99f)
                    {
                        Color outCol = Color.Lerp(dst, col, edgeAlpha);
                        outCol.a = 1f;
                        pixels[idx] = outCol;
                    }
                    else
                    {
                        // Clean straight-alpha composite over transparent canvas (zero dark halo!)
                        float outA = edgeAlpha + dst.a * (1f - edgeAlpha);
                        Color outCol = dst.a <= 0.001f
                            ? col
                            : Color.Lerp(dst, col, edgeAlpha / outA);
                        outCol.a = outA;
                        pixels[idx] = outCol;
                    }
                }
            }
        }

        private static void PaintDetailedDistantTown(Texture2D tex, int w, int h, int seed)
        {
            var rng = new System.Random(seed);
            Color[] pixels = new Color[w * h];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.clear;

            Color[] wallPalette =
            {
                new Color(0.64f, 0.68f, 0.65f, 1f),
                new Color(0.73f, 0.70f, 0.64f, 1f),
                new Color(0.58f, 0.64f, 0.64f, 1f),
                new Color(0.69f, 0.63f, 0.60f, 1f)
            };
            Color roofCol = new Color(0.55f, 0.44f, 0.42f, 1f);
            Color roofHi = new Color(0.64f, 0.52f, 0.48f, 1f);
            Color treeCol = new Color(0.44f, 0.58f, 0.46f, 1f);
            Color treeHi = new Color(0.55f, 0.69f, 0.54f, 1f);
            Color winCol = new Color(0.98f, 0.91f, 0.68f, 0.9f);
            Color mistCol = new Color(0.82f, 0.86f, 0.82f, 1f);

            // Soft continuous tree line along town base
            for (int x = 0; x < w; x++)
            {
                float u = (x / (float)w) * Mathf.PI * 2f;
                float th = 42f + Mathf.Sin(u * 12f) * 14f + Mathf.Sin(u * 29f + 1.1f) * 8f + Mathf.Cos(u * 53f) * 4f;
                int topY = Mathf.Min(h - 1, Mathf.CeilToInt(th));
                for (int y = 0; y <= topY; y++)
                {
                    float a = Mathf.Clamp01(th - y + 0.5f);
                    Color c = (th - y < 6f) ? treeHi : treeCol;
                    c = Color.Lerp(c, mistCol, Mathf.Pow(1f - y / 90f, 2f) * 0.28f);
                    c.a = a;
                    pixels[y * w + x] = c;
                }
            }

            // Distant town buildings, gable roofs, and occasional clock/spire tower
            int bx = 18;
            int idxB = 0;
            while (bx < w - 56)
            {
                bool isTower = (idxB % 5 == 2);
                int bw = isTower ? rng.Next(36, 50) : rng.Next(48, 86);
                int bh = isTower ? rng.Next(150, 215) : rng.Next(84, 150);
                Color wall = wallPalette[rng.Next(wallPalette.Length)];
                Color wallShade = Color.Lerp(wall, new Color(0.35f, 0.40f, 0.42f, 1f), 0.22f);

                for (int y = 0; y < bh && y < h; y++)
                {
                    float mist = Mathf.Pow(1f - Mathf.Clamp01(y / 140f), 2f) * 0.24f;
                    for (int x = bx; x < bx + bw && x < w; x++)
                    {
                        Color c = (x - bx < bw * 0.24f) ? wallShade : wall;
                        c = Color.Lerp(c, mistCol, mist);
                        pixels[y * w + x] = c;
                    }
                }

                // Pitched roof
                int roofH = isTower ? Mathf.Min(42, bw) : Mathf.Min(30, bw / 2);
                for (int r = 0; r < roofH && bh + r < h; r++)
                {
                    int inset = Mathf.RoundToInt((r / (float)roofH) * (bw * 0.5f));
                    int rx0 = bx + inset - 3;
                    int rx1 = bx + bw - inset + 3;
                    for (int x = Mathf.Max(0, rx0); x < Mathf.Min(w, rx1); x++)
                    {
                        Color rc = (x > bx + bw * 0.5f) ? roofHi : roofCol;
                        pixels[(bh + r) * w + x] = rc;
                    }
                }

                // Warm lit distant windows
                for (int wy = 28; wy < bh - 16; wy += 20)
                {
                    for (int wx = bx + 10; wx < bx + bw - 14; wx += 14)
                    {
                        if (rng.Next(100) < 42)
                        {
                            for (int dy = 0; dy < 9; dy++)
                                for (int dx = 0; dx < 6; dx++)
                                    if (wy + dy < h && wx + dx < w)
                                        pixels[(wy + dy) * w + (wx + dx)] = winCol;
                        }
                    }
                }

                bx += bw + rng.Next(18, 52);
                idxB++;
            }

            tex.SetPixels(pixels);
        }

        private static void PaintSmoothRollingHills(Texture2D tex, int w, int h)
        {
            Color[] pixels = new Color[w * h];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.clear;

            Color backDark = new Color(0.45f, 0.60f, 0.45f, 1f);
            Color backLit = new Color(0.56f, 0.72f, 0.52f, 1f);
            Color frontDark = new Color(0.37f, 0.53f, 0.37f, 1f);
            Color frontLit = new Color(0.50f, 0.67f, 0.46f, 1f);

            for (int x = 0; x < w; x++)
            {
                float u = (x / (float)w) * Mathf.PI * 2f;
                float h1 = 120f + Mathf.Sin(u * 2f + 0.4f) * 38f + Mathf.Sin(u * 5f + 1.2f) * 14f;
                float h2 = 68f + Mathf.Cos(u * 3f + 0.9f) * 24f + Mathf.Sin(u * 7f) * 8f;

                int top1 = Mathf.Min(h - 1, Mathf.CeilToInt(h1 + 1f));
                for (int y = 0; y <= top1; y++)
                {
                    float a = Mathf.Clamp01(h1 - y + 0.5f);
                    float rim = SmoothStep(h1 - 14f, h1, y);
                    Color c = Color.Lerp(backDark, backLit, rim);
                    c.a = a;
                    pixels[y * w + x] = c;
                }

                int top2 = Mathf.Min(h - 1, Mathf.CeilToInt(h2 + 1f));
                for (int y = 0; y <= top2; y++)
                {
                    float a = Mathf.Clamp01(h2 - y + 0.5f);
                    float rim = SmoothStep(h2 - 10f, h2, y);
                    Color c = Color.Lerp(frontDark, frontLit, rim);
                    int idx = y * w + x;
                    Color dst = pixels[idx];
                    Color blended = Color.Lerp(dst, c, a);
                    blended.a = Mathf.Max(dst.a, a);
                    pixels[idx] = blended;
                }
            }

            tex.SetPixels(pixels);
        }

        // =========================================================================
        // B. HIGH-CRAFT UI ASSETS (Full 1080p Menu BG + Crisp 64x64 9-Slice Panel)
        // =========================================================================

        private static void GenerateUiSprites()
        {
            string folder = ArtRoot + "/UI";

            // 1. Full 1920x1080 HD Menu Background (silky smooth pastel mountains, clouds, town & meadow)
            var bg = CreateCanvas(1920, 1080);
            PaintSmoothSky(bg, true);
            PaintSoftClouds(bg, 1920, 1080, false);
            PaintDetailedMountains(bg, 1920, 1080, false);

            // Overlay soft rolling green hills & cozy ground strip at bottom of menu
            Color[] pixels = bg.GetPixels();
            for (int x = 0; x < 1920; x++)
            {
                float u = (x / 1920f) * Mathf.PI * 2f;
                float hillY = 175f + Mathf.Sin(u * 1.8f + 0.5f) * 44f + Mathf.Cos(u * 4.2f) * 18f;
                int topY = Mathf.Min(1079, Mathf.CeilToInt(hillY + 1f));
                for (int y = 0; y <= topY; y++)
                {
                    float a = Mathf.Clamp01(hillY - y + 0.5f);
                    float rim = SmoothStep(hillY - 22f, hillY, y);
                    Color hc = Color.Lerp(new Color(0.36f, 0.52f, 0.37f, 1f), new Color(0.52f, 0.69f, 0.48f, 1f), rim);
                    int idx = y * 1920 + x;
                    pixels[idx] = Color.Lerp(pixels[idx], hc, a);
                }

                // Subtle foreground ground strip
                for (int y = 0; y < 78; y++)
                {
                    Color gc = y > 64
                        ? new Color(0.84f, 0.79f, 0.69f, 1f)
                        : Color.Lerp(new Color(0.34f, 0.25f, 0.19f, 1f), new Color(0.46f, 0.34f, 0.25f, 1f), y / 64f);
                    pixels[y * 1920 + x] = gc;
                }
            }
            bg.SetPixels(pixels);
            SaveTexture(bg, folder, "ui_menu_bg", 100f, SpriteAlignment.Center, FilterMode.Bilinear, TextureWrapMode.Clamp, true, 2048);

            // 2. Crisp 64x64 9-slice UI Panel with rounded corners, subtle bevel, and clean pastel-teal border
            var panel = CreateCanvas(64, 64);
            Color32 fillTop = new Color32(42, 44, 56, 236);
            Color32 fillBot = new Color32(28, 30, 40, 240);
            Color32 borderOuter = new Color32(118, 210, 200, 255);
            Color32 borderInner = new Color32(180, 240, 232, 120);
            Color32 darkEdge = new Color32(20, 22, 28, 255);

            for (int y = 0; y < 64; y++)
            {
                Color32 body = Color32.Lerp(fillBot, fillTop, y / 63f);
                for (int x = 0; x < 64; x++)
                {
                    int dx = Math.Min(x, 63 - x);
                    int dy = Math.Min(y, 63 - y);
                    // Clean 4px rounded corner cutout
                    if (dx + dy < 4) continue;
                    if (dx == 0 || dy == 0 || dx + dy == 4)
                    {
                        panel.SetPixel(x, y, darkEdge);
                    }
                    else if (dx <= 2 || dy <= 2 || dx + dy == 5)
                    {
                        panel.SetPixel(x, y, borderOuter);
                    }
                    else if (y == 60 && dx > 3)
                    {
                        panel.SetPixel(x, y, Color32.Lerp(body, borderInner, 0.45f));
                    }
                    else
                    {
                        panel.SetPixel(x, y, body);
                    }
                }
            }
            SaveTexture(panel, folder, "ui_panel", 64f, SpriteAlignment.Center, FilterMode.Bilinear, TextureWrapMode.Clamp, true, 256, new Vector4(10, 10, 10, 10));
        }

        // =========================================================================
        // C. HIGH-DETAIL 32-PPU PIXEL ART SPRITES (Point, Uncompressed, Crisp)
        // =========================================================================

        private static void GenerateJulianSprites()
        {
            string folder = ArtRoot + "/Characters";
            SaveJulianFrame(folder, "julian_idle_0", 0, 0, 0, false);
            SaveJulianFrame(folder, "julian_idle_1", -1, 0, 0, false);
            SaveJulianFrame(folder, "julian_run_0", 0, 2, -2, false);
            SaveJulianFrame(folder, "julian_run_1", -1, 0, 0, false);
            SaveJulianFrame(folder, "julian_run_2", 0, -2, 2, false);
            SaveJulianFrame(folder, "julian_run_3", -1, 0, 0, false);
            SaveJulianFrame(folder, "julian_jump", 2, 2, 2, true);
            SaveJulianFrame(folder, "julian_fall", 0, -2, 0, true);
        }

        private static void SaveJulianFrame(string folder, string name, int bodyYOffset, int legStep, int armSwing, bool airborne)
        {
            var tex = CreateCanvas(32, 48); // 32 PPU => exact 1.0 x 1.5 world units
            int by = bodyYOffset;

            // Detailed leather backpack on back
            FillRect(tex, 5, 18 + by, 7, 13, Backpack);
            FillRect(tex, 5, 18 + by, 2, 13, BackpackDark);
            FillRect(tex, 5, 27 + by, 7, 3, BackpackTrim);
            FillRect(tex, 7, 25 + by, 2, 2, new Color32(242, 210, 122, 255)); // brass buckle

            // Legs & Boots (grounded at y = 1..2)
            int leftLegX = airborne ? 9 : (10 - legStep);
            int rightLegX = airborne ? 17 : (17 + legStep);
            int leftFootY = airborne ? (legStep > 0 ? 6 : 3) : (legStep < 0 ? 3 : 2);
            int rightFootY = airborne ? (legStep > 0 ? 8 : 4) : (legStep > 0 ? 3 : 2);

            // Back leg
            FillRect(tex, leftLegX, leftFootY + 3, 5, 11, PantsShade);
            FillRect(tex, leftLegX - 1, leftFootY, 7, 4, Shoes);
            FillRect(tex, leftLegX + 1, leftFootY + 3, 4, 1, ShoesHi);

            // Front leg
            FillRect(tex, rightLegX, rightFootY + 3, 5, 11, Pants);
            FillRect(tex, rightLegX, rightFootY + 3, 2, 11, PantsShade);
            FillRect(tex, rightLegX - 1, rightFootY, 7, 4, Shoes);
            FillRect(tex, rightLegX + 1, rightFootY + 3, 4, 1, ShoesHi);

            // Torso (Shaded Pastel-Teal Hoodie)
            FillRect(tex, 10, 15 + by, 12, 15, Hoodie);
            FillRect(tex, 10, 15 + by, 4, 15, HoodieDark);
            FillRect(tex, 18, 18 + by, 4, 10, HoodieLight);
            FillRect(tex, 11, 16 + by, 10, 2, HoodieDark); // hem
            FillRect(tex, 14, 19 + by, 5, 4, HoodieDark);  // pocket shadow
            FillRect(tex, 15, 20 + by, 4, 3, Hoodie);

            // Front Arm with cuff & hand
            int armX = 14 + (armSwing > 0 ? 2 : (armSwing < 0 ? -1 : 0));
            int armY = 17 + by + (airborne ? 4 : armSwing);
            FillRect(tex, armX, armY, 4, 9, HoodieLight);
            FillRect(tex, armX, armY, 1, 9, Hoodie);
            FillRect(tex, armX, armY - 2, 4, 3, Skin);

            // Flowing Terracotta Scarf
            FillRect(tex, 9, 28 + by, 14, 4, Scarf);
            FillRect(tex, 11, 30 + by, 10, 2, ScarfLight);
            FillRect(tex, 10, 28 + by, 12, 1, ScarfDark);
            int tailY = airborne ? 27 + by : 23 + by;
            FillRect(tex, 5, tailY, 5, 5, Scarf);
            FillRect(tex, 5, tailY, 2, 5, ScarfDark);

            // Head & Expressive Face
            FillRect(tex, 10, 32 + by, 12, 11, Skin);
            FillRect(tex, 10, 32 + by, 3, 10, SkinShade);
            FillRect(tex, 12, 32 + by, 9, 1, SkinShade);
            // Eyes with crisp white glint
            FillRect(tex, 16, 35 + by, 2, 3, Outline);
            SetPixelSafe(tex, 16, 37 + by, new Color32(255, 255, 255, 255));
            FillRect(tex, 20, 35 + by, 2, 3, Outline);
            SetPixelSafe(tex, 20, 37 + by, new Color32(255, 255, 255, 255));

            // Layered Tousled Brown Hair
            FillRect(tex, 8, 40 + by, 16, 6, Hair);
            FillRect(tex, 8, 34 + by, 4, 8, HairDark);
            FillRect(tex, 10, 44 + by, 11, 2, HairLight);
            FillRect(tex, 14, 41 + by, 8, 2, HairLight);
            FillRect(tex, 21, 38 + by, 3, 4, Hair);
            FillRect(tex, 9, 39 + by, 3, 3, HairDark);

            ApplyOutline(tex, Outline);
            SavePixelSprite(tex, folder, name, SpriteAlignment.BottomCenter);
        }

        private static void GenerateTiles()
        {
            string folder = ArtRoot + "/Tiles";
            var rng = new System.Random(1001);

            Color32 grassHi = new Color32(174, 216, 148, 255);
            Color32 grassMid = new Color32(126, 178, 112, 255);
            Color32 grassDark = new Color32(84, 134, 82, 255);
            Color32 stoneHi = new Color32(240, 230, 208, 255);
            Color32 stoneMid = new Color32(210, 194, 170, 255);
            Color32 stoneDark = new Color32(162, 144, 122, 255);
            Color32 mortar = new Color32(118, 96, 78, 255);
            Color32 soilHi = new Color32(138, 102, 76, 255);
            Color32 soilMid = new Color32(114, 82, 60, 255);
            Color32 soilDark = new Color32(88, 62, 46, 255);
            Color32 pebble = new Color32(168, 144, 120, 255);
            Color32 rootCol = new Color32(68, 46, 34, 255);

            // 1. tile_ground_top (32x32 @ 32 PPU = 1x1 world unit)
            var top = CreateCanvas(32, 32);
            FillRect(top, 0, 0, 32, 20, soilMid);
            for (int i = 0; i < 42; i++)
            {
                Color32 c = (i % 5 == 0) ? pebble : ((i % 2 == 0) ? soilHi : soilDark);
                FillRect(top, rng.Next(0, 30), rng.Next(0, 18), rng.Next(2, 4), rng.Next(2, 3), c);
            }
            // Cobblestone road band (y = 20..27) with hand-beveled stones
            FillRect(top, 0, 20, 32, 8, mortar);
            int[] stoneWidths = { 8, 7, 9, 8 };
            int sx = 0;
            for (int i = 0; i < stoneWidths.Length; i++)
            {
                int sw = stoneWidths[i];
                FillRect(top, sx + 1, 21, sw - 2, 6, stoneMid);
                FillRect(top, sx + 1, 26, sw - 2, 1, stoneHi);
                FillRect(top, sx + 1, 21, sw - 2, 1, stoneDark);
                sx += sw;
            }
            // Organic pastel grass top border (y = 28..31) with drooping grass tufts
            FillRect(top, 0, 28, 32, 4, grassMid);
            FillRect(top, 0, 30, 32, 2, grassHi);
            for (int x = 0; x < 32; x += 3)
            {
                int drop = rng.Next(1, 5);
                FillRect(top, x, 28 - drop, 2, drop, grassDark);
                if (rng.Next(3) == 0) SetPixelSafe(top, x + 1, 29, grassHi);
            }
            SavePixelSprite(top, folder, "tile_ground_top", SpriteAlignment.Center);

            // 2. tile_ground_fill (32x32)
            var fill = CreateCanvas(32, 32);
            FillRect(fill, 0, 0, 32, 32, soilMid);
            for (int i = 0; i < 65; i++)
            {
                Color32 c = (i % 6 == 0) ? pebble : ((i % 2 == 0) ? soilHi : soilDark);
                FillRect(fill, rng.Next(0, 30), rng.Next(0, 30), rng.Next(2, 5), rng.Next(2, 4), c);
            }
            // Subtle earthy root tendrils
            FillRect(fill, 6, 12, 2, 14, rootCol);
            FillRect(fill, 8, 8, 3, 5, rootCol);
            FillRect(fill, 22, 4, 2, 18, rootCol);
            FillRect(fill, 19, 18, 4, 3, rootCol);
            SavePixelSprite(fill, folder, "tile_ground_fill", SpriteAlignment.Center);

            // 3. tile_ground_deep (32x32)
            var deep = CreateCanvas(32, 32);
            Color32 dA = new Color32(76, 54, 42, 255);
            Color32 dB = new Color32(58, 40, 32, 255);
            Color32 dRoot = new Color32(98, 72, 54, 255);
            FillRect(deep, 0, 0, 32, 32, dB);
            for (int i = 0; i < 55; i++)
            {
                FillRect(deep, rng.Next(0, 30), rng.Next(0, 30), rng.Next(2, 5), rng.Next(2, 4), dA);
            }
            FillRect(deep, 9, 5, 3, 20, dRoot);
            FillRect(deep, 23, 8, 2, 16, dRoot);
            SavePixelSprite(deep, folder, "tile_ground_deep", SpriteAlignment.Center);

            // Keep tile_platform asset intact
            var plat = CreateCanvas(32, 32);
            FillRect(plat, 0, 22, 32, 10, soilHi);
            FillRect(plat, 0, 30, 32, 2, stoneHi);
            SavePixelSprite(plat, folder, "tile_platform", SpriteAlignment.Center);
        }

        private static void GenerateProps()
        {
            string folder = ArtRoot + "/Props";
            Color32 wood = new Color32(140, 96, 68, 255);
            Color32 woodDark = new Color32(94, 62, 46, 255);
            Color32 creamShade = new Color32(218, 204, 180, 255);
            Color32 awningB = new Color32(255, 254, 230, 255);
            Color32 canopyTeal = UrbanTealMid;
            Color32 canopyDark = UrbanTealDark;

            // 1. prop_market_stall (96x72 @ 32 PPU = 3.0 x 2.25 units)
            var stall = CreateCanvas(96, 72);
            FillRect(stall, 8, 1, 80, 22, wood);
            FillRect(stall, 8, 1, 80, 4, woodDark);
            for (int x = 16; x < 84; x += 12) FillRect(stall, x, 5, 2, 18, woodDark);
            FillRect(stall, 6, 22, 84, 5, UrbanCreamShade);
            FillRect(stall, 6, 22, 84, 1, woodDark);
            // Posts
            FillRect(stall, 10, 27, 4, 26, woodDark);
            FillRect(stall, 11, 27, 2, 26, wood);
            FillRect(stall, 82, 27, 4, 26, woodDark);
            FillRect(stall, 83, 27, 2, 26, wood);
            // Wares on counter (Slime Gel jar, Goblin Ore, Shadow Crystal)
            FillRect(stall, 18, 27, 9, 8, UrbanTealLight);
            FillRect(stall, 20, 32, 3, 2, UrbanCream);
            FillRect(stall, 33, 27, 10, 7, UrbanAmber);
            FillRect(stall, 64, 27, 8, 10, UrbanPinkMid);
            // Draped canopy in Lootopia pastel teal & cream
            for (int x = 6; x < 90; x += 12)
            {
                FillRect(stall, x, 52, 6, 14, canopyTeal);
                FillRect(stall, x + 6, 52, 6, 14, awningB);
                FillRect(stall, x + 1, 49, 4, 3, canopyDark);
                FillRect(stall, x + 7, 49, 4, 3, creamShade);
            }
            FillRect(stall, 4, 51, 88, 2, woodDark);
            ApplyOutline(stall, CityOutline);
            SavePixelSprite(stall, folder, "prop_market_stall", SpriteAlignment.BottomCenter);

            // 2. prop_crate (32x28)
            var crate = CreateCanvas(32, 28);
            FillRect(crate, 4, 1, 24, 23, Backpack);
            FillRect(crate, 7, 4, 18, 17, BackpackTrim);
            FillRect(crate, 4, 1, 24, 4, woodDark);
            FillRect(crate, 4, 20, 24, 4, woodDark);
            FillRect(crate, 4, 1, 4, 23, woodDark);
            FillRect(crate, 24, 1, 4, 23, woodDark);
            FillRect(crate, 7, 11, 18, 3, wood);
            for (int i = 0; i < 14; i++) FillRect(crate, 8 + i, 5 + i, 3, 2, wood);
            ApplyOutline(crate, CityOutline);
            SavePixelSprite(crate, folder, "prop_crate", SpriteAlignment.BottomCenter);
        }

        private static void GenerateUrbanAssets()
        {
            string folder = ArtRoot + "/Urban";

            // Atmospheric muted colors for back-row mid-rise buildings
            Color32 mutePurple = new Color32(162, 144, 206, 255);
            Color32 mutePurpleDark = new Color32(130, 114, 176, 255);
            Color32 mutePurpleLight = new Color32(194, 180, 230, 255);
            Color32 muteTeal = new Color32(124, 172, 184, 255);
            Color32 muteTealDark = new Color32(94, 138, 152, 255);
            Color32 muteTealLight = new Color32(158, 204, 212, 255);
            Color32 muteCream = new Color32(226, 224, 216, 255);
            Color32 muteCreamShade = new Color32(196, 194, 188, 255);
            Color32 mutePink = new Color32(218, 152, 174, 255);
            Color32 muteWinDark = new Color32(102, 122, 168, 255);
            Color32 muteWinHi = new Color32(174, 204, 236, 255);

            // -----------------------------------------------------------------
            // 1. BACK-ROW MULTI-STORY URBAN BUILDINGS (32 PPU, BottomCenter)
            // -----------------------------------------------------------------

            // 1a. urban_back_apt_purple (120x192 px = 3.75 x 6.00 u)
            var aptP = CreateCanvas(120, 192);
            FillRect(aptP, 6, 1, 108, 172, mutePurple);
            FillRect(aptP, 6, 1, 14, 172, mutePurpleDark); // left shade
            FillRect(aptP, 102, 1, 12, 172, mutePurpleLight); // right rim
            FillRect(aptP, 6, 1, 108, 26, muteTealDark); // ground floor lobby base
            FillRect(aptP, 4, 26, 112, 4, BackOutline); // trim band
            FillRect(aptP, 4, 171, 112, 7, mutePurpleDark); // parapet coping
            FillRect(aptP, 4, 178, 112, 2, BackOutline);
            // Rooftop HVAC & water tank
            FillRect(aptP, 20, 180, 22, 10, ConcreteMid);
            FillRect(aptP, 22, 182, 18, 6, SlateMid);
            FillRect(aptP, 78, 180, 18, 11, muteTealDark);
            FillRect(aptP, 76, 189, 22, 2, SlateLight);
            // 3 upper floors of framed apartment windows + slim balconies
            int[] aptFloors = { 42, 86, 130 };
            for (int f = 0; f < aptFloors.Length; f++)
            {
                int fy = aptFloors[f];
                FillRect(aptP, 8, fy - 5, 104, 2, mutePurpleDark);
                for (int col = 0; col < 3; col++)
                {
                    int wx = 18 + col * 32;
                    bool lit = (f + col) % 2 == 0;
                    DrawUrbanWindow(aptP, wx, fy, 20, 26, BackOutline, muteCreamShade,
                        lit ? UrbanWarmWin : muteWinDark, lit ? UrbanCream : muteWinHi);
                    // Slim steel railing on middle balcony
                    if (col == 1)
                    {
                        FillRect(aptP, wx - 2, fy - 2, 24, 6, Clear);
                        FillRect(aptP, wx - 3, fy - 2, 26, 2, BackOutline);
                        FillRect(aptP, wx - 3, fy + 4, 26, 2, SlateMid);
                        for (int bx = wx - 2; bx <= wx + 22; bx += 4)
                            FillRect(aptP, bx, fy, 1, 4, SlateMid);
                    }
                }
            }
            ApplyOutline(aptP, BackOutline);
            SavePixelSprite(aptP, folder, "urban_back_apt_purple", SpriteAlignment.BottomCenter);

            // 1b. urban_back_office_teal (136x216 px = 4.25 x 6.75 u)
            var offT = CreateCanvas(136, 216);
            FillRect(offT, 6, 1, 124, 194, muteTeal);
            FillRect(offT, 6, 1, 16, 194, muteTealDark);
            FillRect(offT, 118, 1, 12, 194, muteTealLight);
            FillRect(offT, 4, 194, 128, 6, SlateMid); // roof crown
            // Penthouse & antenna mast
            FillRect(offT, 28, 200, 56, 12, muteTealDark);
            FillRect(offT, 32, 202, 48, 8, muteCreamShade);
            FillRect(offT, 104, 200, 2, 15, SlateLight);
            FillRect(offT, 101, 206, 8, 2, SlateLight);
            // Ground arcade pillars
            FillRect(offT, 14, 1, 108, 24, UrbanGlassDark);
            for (int px = 12; px <= 116; px += 26)
                FillRect(offT, px, 1, 8, 28, muteCreamShade);
            // 4 glass curtain wall strips with mullions
            for (int f = 0; f < 4; f++)
            {
                int fy = 38 + f * 38;
                FillRect(offT, 16, fy, 104, 24, UrbanGlassDark);
                for (int c = 0; c < 4; c++)
                {
                    int gx = 20 + c * 25;
                    bool lit = (f == 1 && c == 2) || (f == 2 && c == 1) || (f == 0 && c == 3);
                    FillRect(offT, gx, fy + 2, 20, 20, lit ? UrbanAmber : muteWinDark);
                    FillRect(offT, gx + 2, fy + 12, 16, 8, lit ? UrbanCream : muteWinHi);
                    // Diagonal specular glass glint
                    FillRect(offT, gx + 3, fy + 4, 4, 14, UrbanGlassHi);
                }
            }
            ApplyOutline(offT, BackOutline);
            SavePixelSprite(offT, folder, "urban_back_office_teal", SpriteAlignment.BottomCenter);

            // 1c. urban_back_tower_cream (104x200 px = 3.25 x 6.25 u)
            var twrC = CreateCanvas(104, 200);
            FillRect(twrC, 6, 1, 92, 178, muteCream);
            FillRect(twrC, 6, 1, 12, 178, muteCreamShade);
            FillRect(twrC, 6, 1, 92, 28, mutePink); // pastel pink lower facade band
            FillRect(twrC, 4, 29, 96, 4, mutePurpleDark);
            FillRect(twrC, 4, 176, 96, 7, mutePink); // cornice
            FillRect(twrC, 22, 183, 60, 12, muteCreamShade); // rooftop sign housing
            FillRect(twrC, 26, 185, 52, 8, UrbanPinkDark);
            FillRect(twrC, 30, 187, 44, 4, UrbanPinkLight);
            for (int f = 0; f < 4; f++)
            {
                int fy = 40 + f * 34;
                FillRect(twrC, 12, fy - 4, 80, 2, muteCreamShade);
                for (int c = 0; c < 3; c++)
                {
                    int wx = 16 + c * 26;
                    bool lit = (f + c) % 3 == 1;
                    DrawUrbanWindow(twrC, wx, fy, 18, 22, BackOutline, muteCreamShade,
                        lit ? UrbanWarmWin : muteWinDark, lit ? UrbanCream : muteWinHi);
                }
            }
            ApplyOutline(twrC, BackOutline);
            SavePixelSprite(twrC, folder, "urban_back_tower_cream", SpriteAlignment.BottomCenter);

            // 1d. urban_back_rooftop_billboard (112x56 px = 3.50 x 1.75 u)
            var bb = CreateCanvas(112, 56);
            // Steel lattice support legs
            FillRect(bb, 16, 1, 6, 15, SlateDark);
            FillRect(bb, 53, 1, 6, 15, SlateDark);
            FillRect(bb, 90, 1, 6, 15, SlateDark);
            FillRect(bb, 6, 14, 100, 38, SlateDark);
            FillRect(bb, 9, 17, 94, 32, UrbanPurpleDark);
            // Pastel billboard poster art (stylized coin & city chart)
            FillRect(bb, 12, 20, 88, 26, UrbanPurpleLight);
            FillRect(bb, 16, 24, 20, 18, UrbanAmber); // coin badge
            FillRect(bb, 20, 27, 12, 12, UrbanCream);
            FillRect(bb, 24, 29, 4, 8, UrbanAmber);
            // Rising crypto bar graph motif
            FillRect(bb, 44, 24, 10, 6, UrbanTealLight);
            FillRect(bb, 56, 24, 10, 10, UrbanTealLight);
            FillRect(bb, 68, 24, 10, 14, UrbanPinkLight);
            FillRect(bb, 80, 24, 12, 18, UrbanAmber);
            // Top lamps on billboard
            FillRect(bb, 24, 52, 8, 3, SlateLight);
            FillRect(bb, 52, 52, 8, 3, SlateLight);
            FillRect(bb, 80, 52, 8, 3, SlateLight);
            ApplyOutline(bb, CityOutline);
            SavePixelSprite(bb, folder, "urban_back_rooftop_billboard", SpriteAlignment.BottomCenter);

            // -----------------------------------------------------------------
            // 2. STREET INFRASTRUCTURE
            // -----------------------------------------------------------------

            // 2a. urban_bg_sky (480x270 @ 24 PPU, seamless Repeat U, no baked duplicate sun)
            var uSky = CreateCanvas(480, 270);
            Color32 skyBand0 = new Color32(223, 246, 234, 255);
            Color32 skyBand1 = new Color32(184, 238, 236, 255);
            Color32 skyBand2 = new Color32(128, 223, 223, 255);
            Color32 skyBand3 = new Color32(123, 174, 217, 255);
            Color32 skyBand4 = new Color32(117, 151, 213, 255);
            for (int y = 0; y < 270; y++)
            {
                Color32 sc = y < 28 ? skyBand0
                    : y < 74 ? skyBand1
                    : y < 130 ? skyBand2
                    : y < 204 ? skyBand3
                    : skyBand4;
                FillRect(uSky, 0, y, 480, 1, sc);
            }
            SaveTexture(uSky, folder, "urban_bg_sky", 24f, SpriteAlignment.BottomCenter, FilterMode.Point, TextureWrapMode.Repeat, true, 1024);

            // 2a-bis. urban_bg_sun (96x96 @ 24 PPU, standalone celestial sun with stepped pastel halo)
            var uSun = CreateCanvas(96, 96);
            FillCircle(uSun, 48, 48, 44, new Color32(223, 246, 234, 65));
            FillCircle(uSun, 48, 48, 35, new Color32(255, 250, 214, 120));
            FillCircle(uSun, 48, 48, 27, new Color32(255, 252, 220, 225));
            FillCircle(uSun, 48, 48, 21, new Color32(255, 254, 238, 255));
            SaveTexture(uSun, folder, "urban_bg_sun", 24f, SpriteAlignment.Center, FilterMode.Point, TextureWrapMode.Clamp, true, 256);

            // 2b. urban_crosswalk (96x38 px = 3.00 x 1.1875 u, asphalt-masked zebra stripes so lane dash stops cleanly)
            var cw = CreateCanvas(96, 38);
            FillRect(cw, 2, 0, 92, 38, new Color32(54, 57, 61, 255)); // clean asphalt patch masking dashed line
            Color32 stripeMain = new Color32(238, 242, 248, 250);
            Color32 stripeEdge = new Color32(174, 182, 196, 235);
            for (int band = 0; band < 4; band++)
            {
                int by = 3 + band * 9;
                int shiftX = band * 3;
                FillRect(cw, 10 + shiftX, by, 68, 6, stripeMain);
                FillRect(cw, 10 + shiftX, by, 68, 1, stripeEdge);
            }
            SaveTexture(cw, folder, "urban_crosswalk", SpritePPU, SpriteAlignment.BottomCenter, FilterMode.Point, TextureWrapMode.Clamp, true, 512);

            // 2c. urban_road_markings (128x8 px, Repeat U / Clamp V, dashed center lane)
            var roadDash = CreateCanvas(128, 8);
            FillRect(roadDash, 16, 2, 72, 4, UrbanAmber);
            FillRect(roadDash, 16, 2, 72, 1, new Color32(184, 146, 74, 255));
            SaveTexture(roadDash, folder, "urban_road_markings", SpritePPU, SpriteAlignment.Center, FilterMode.Point, TextureWrapMode.Repeat, true, 512);

            // 2d. urban_storm_drain (36x12 px)
            var drain = CreateCanvas(36, 12);
            FillRect(drain, 2, 1, 32, 9, ConcreteMid);
            FillRect(drain, 4, 2, 28, 6, SlateDark);
            for (int sx = 6; sx < 30; sx += 4)
                FillRect(drain, sx, 3, 2, 4, new Color32(24, 26, 32, 255));
            FillRect(drain, 2, 9, 32, 2, ConcreteLight);
            ApplyOutline(drain, new Color32(34, 36, 42, 255));
            SavePixelSprite(drain, folder, "urban_storm_drain", SpriteAlignment.BottomCenter);

            // 2e. urban_manhole (32x12 px, oval utility cover)
            var manhole = CreateCanvas(32, 12);
            for (int y = 1; y < 11; y++)
            {
                for (int x = 2; x < 30; x++)
                {
                    float nx = (x - 16f) / 13f;
                    float ny = (y - 5.5f) / 4.2f;
                    float d = nx * nx + ny * ny;
                    if (d <= 1f)
                    {
                        Color32 c = d > 0.72f ? SlateLight : ((x % 4 == 0 || y % 3 == 0) ? SlateDark : SlateMid);
                        SetPixelSafe(manhole, x, y, c);
                    }
                }
            }
            ApplyOutline(manhole, new Color32(30, 32, 38, 255));
            SavePixelSprite(manhole, folder, "urban_manhole", SpriteAlignment.Center);

            // 2f. urban_parking_bay (112x20 px, crisp white/teal scooter parking stall box up to curb)
            var pbay = CreateCanvas(112, 20);
            FillRect(pbay, 4, 2, 104, 16, new Color32(92, 100, 112, 200));
            FillRect(pbay, 4, 2, 104, 2, UrbanCream);
            FillRect(pbay, 4, 16, 104, 2, UrbanCream);
            FillRect(pbay, 4, 2, 2, 16, UrbanCream);
            FillRect(pbay, 55, 2, 2, 16, UrbanTealLight);
            FillRect(pbay, 106, 2, 2, 16, UrbanCream);
            SaveTexture(pbay, folder, "urban_parking_bay", SpritePPU, SpriteAlignment.BottomCenter, FilterMode.Point, TextureWrapMode.Clamp, true, 512);

            // 2g. urban_traffic_light (32x112 px = 1.00 x 3.50 u)
            var tlight = CreateCanvas(32, 112);
            FillRect(tlight, 10, 1, 12, 6, SlateDark);
            FillRect(tlight, 12, 7, 8, 5, SlateMid);
            FillRect(tlight, 14, 12, 4, 92, SlateDark);
            FillRect(tlight, 16, 12, 2, 92, SlateLight);
            // Pedestrian push button & box mid-pole
            FillRect(tlight, 11, 44, 10, 12, SlateMid);
            FillRect(tlight, 14, 48, 4, 4, UrbanAmber);
            // Top signal mast head
            FillRect(tlight, 4, 96, 16, 6, SlateDark); // arm
            FillRect(tlight, 4, 72, 14, 34, SlateDark);
            FillRect(tlight, 6, 74, 10, 30, new Color32(34, 36, 44, 255));
            FillCircle(tlight, 11, 98, 3, new Color32(246, 86, 108, 255)); // red
            FillCircle(tlight, 11, 89, 3, UrbanAmber); // yellow
            FillCircle(tlight, 11, 80, 3, new Color32(102, 224, 152, 255)); // green
            ApplyOutline(tlight, CityOutline);
            SavePixelSprite(tlight, folder, "urban_traffic_light", SpriteAlignment.BottomCenter);

            // 2h. urban_street_sign (26x72 px)
            var ssign = CreateCanvas(26, 72);
            FillRect(ssign, 11, 1, 4, 52, SlateMid);
            FillRect(ssign, 13, 1, 1, 52, SlateLight);
            // Pastel teal rectangular street name sign + diamond crossing plate
            FillRect(ssign, 2, 54, 22, 10, UrbanTealDark);
            FillRect(ssign, 4, 56, 18, 6, UrbanCream);
            FillRect(ssign, 6, 58, 14, 2, UrbanTealDark);
            FillRect(ssign, 6, 38, 14, 12, UrbanAmber);
            FillRect(ssign, 9, 41, 8, 6, CityOutline);
            ApplyOutline(ssign, CityOutline);
            SavePixelSprite(ssign, folder, "urban_street_sign", SpriteAlignment.BottomCenter);

            // 2i. urban_utility_pole (34x144 px = 1.06 x 4.50 u)
            var pole = CreateCanvas(34, 144);
            FillRect(pole, 13, 1, 8, 138, SlateDark);
            FillRect(pole, 16, 1, 3, 138, SlateMid);
            FillRect(pole, 18, 1, 1, 138, SlateLight);
            // Crossarms & porcelain insulators
            FillRect(pole, 4, 126, 26, 4, SlateMid);
            FillRect(pole, 6, 130, 3, 4, UrbanTealLight);
            FillRect(pole, 25, 130, 3, 4, UrbanTealLight);
            FillRect(pole, 6, 114, 22, 3, SlateMid);
            // Mounted cylindrical transformer drum
            FillRect(pole, 21, 90, 9, 18, ConcreteMid);
            FillRect(pole, 23, 92, 5, 14, ConcreteLight);
            ApplyOutline(pole, BackOutline);
            SavePixelSprite(pole, folder, "urban_utility_pole", SpriteAlignment.BottomCenter);

            // 2j. urban_overhead_wires (128x24 px, Repeat U / Clamp V, drooping catenary cables)
            var wires = CreateCanvas(128, 24);
            for (int x = 0; x < 128; x++)
            {
                float t = (x % 64) / 64f; // 0..1 across half tile
                float sag = 4f * t * (1f - t);
                int yUpper = Mathf.RoundToInt(19f - sag * 5.5f);
                int yLower = Mathf.RoundToInt(12f - sag * 7.0f);
                SetPixelSafe(wires, x, yUpper, CityOutline);
                SetPixelSafe(wires, x, yUpper - 1, BackOutline);
                SetPixelSafe(wires, x, yLower, CityOutline);
            }
            SaveTexture(wires, folder, "urban_overhead_wires", SpritePPU, SpriteAlignment.Center, FilterMode.Point, TextureWrapMode.Repeat, true, 512);

            // 2k. urban_streetlamp (28x104 px = 0.875 x 3.25 u)
            var lamp = CreateCanvas(28, 104);
            FillRect(lamp, 9, 1, 10, 6, SlateDark);
            FillRect(lamp, 11, 7, 6, 6, UrbanTealDark);
            FillRect(lamp, 12, 13, 4, 78, SlateDark);
            FillRect(lamp, 14, 13, 2, 78, UrbanTealMid);
            // Modern curved arm & glowing warm-cream LED lantern
            FillRect(lamp, 12, 90, 12, 4, SlateDark);
            FillRect(lamp, 16, 86, 9, 6, UrbanWarmWin);
            FillRect(lamp, 18, 88, 5, 3, UrbanCream);
            FillRect(lamp, 14, 92, 12, 3, UrbanTealLight);
            ApplyOutline(lamp, CityOutline);
            SavePixelSprite(lamp, folder, "urban_streetlamp", SpriteAlignment.BottomCenter);

            // 2l. urban_barricade (44x32 px = 1.375 x 1.00 u)
            var bar = CreateCanvas(44, 32);
            FillRect(bar, 4, 1, 5, 28, SlateDark);
            FillRect(bar, 35, 1, 5, 28, SlateDark);
            FillRect(bar, 3, 14, 38, 12, UrbanCream);
            for (int x = 5; x < 38; x += 10)
                FillRect(bar, x, 14, 5, 12, UrbanPinkMid);
            FillRect(bar, 6, 26, 6, 4, UrbanAmber); // warning beacon
            FillRect(bar, 32, 26, 6, 4, UrbanAmber);
            ApplyOutline(bar, CityOutline);
            SavePixelSprite(bar, folder, "urban_barricade", SpriteAlignment.BottomCenter);

            // -----------------------------------------------------------------
            // 3. URBAN DECORATIONS & COMMERCIAL PROPS
            // -----------------------------------------------------------------

            // 3a. urban_bus_stop (108x82 px = 3.375 x 2.56 u)
            var bus = CreateCanvas(108, 82);
            // Glass shelter walls
            FillRect(bus, 12, 6, 82, 60, new Color32(146, 198, 224, 150));
            FillRect(bus, 18, 14, 24, 46, new Color32(214, 240, 250, 140));
            // Steel & pastel teal frame posts
            FillRect(bus, 10, 1, 5, 68, UrbanTealDark);
            FillRect(bus, 44, 1, 4, 68, SlateMid);
            FillRect(bus, 74, 1, 5, 68, UrbanTealDark);
            // Illuminated route map light-box panel on right bay
            FillRect(bus, 78, 8, 20, 56, SlateDark);
            FillRect(bus, 81, 12, 14, 48, UrbanCream);
            FillRect(bus, 83, 46, 10, 6, UrbanPinkMid); // BUS header
            FillRect(bus, 83, 28, 10, 14, UrbanTealLight); // route map
            FillRect(bus, 83, 16, 10, 8, UrbanAmber);
            // Curved cantilevered roof canopy
            FillRect(bus, 4, 68, 100, 7, UrbanTealMid);
            FillRect(bus, 6, 73, 96, 4, UrbanTealLight);
            FillRect(bus, 8, 66, 92, 2, SlateDark);
            // Integrated transit bench inside shelter
            FillRect(bus, 18, 1, 4, 11, SlateDark);
            FillRect(bus, 64, 1, 4, 11, SlateDark);
            FillRect(bus, 16, 12, 54, 5, UrbanPinkLight);
            FillRect(bus, 16, 12, 54, 2, UrbanPinkDark);
            ApplyOutline(bus, CityOutline);
            SavePixelSprite(bus, folder, "urban_bus_stop", SpriteAlignment.BottomCenter);

            // 3b. urban_bench (48x28 px)
            var bench = CreateCanvas(48, 28);
            FillRect(bench, 6, 1, 4, 12, SlateDark);
            FillRect(bench, 38, 1, 4, 12, SlateDark);
            FillRect(bench, 4, 11, 40, 4, BackpackTrim);
            FillRect(bench, 4, 11, 40, 1, BackpackDark);
            FillRect(bench, 4, 15, 4, 9, SlateDark); // armrests
            FillRect(bench, 40, 15, 4, 9, SlateDark);
            FillRect(bench, 6, 17, 36, 4, Backpack);
            FillRect(bench, 6, 22, 36, 4, BackpackTrim);
            ApplyOutline(bench, CityOutline);
            SavePixelSprite(bench, folder, "urban_bench", SpriteAlignment.BottomCenter);

            // 3c. urban_trash_bin (22x30 px) - dual waste/recycle unit
            var bin = CreateCanvas(22, 30);
            FillRect(bin, 2, 1, 9, 24, UrbanTealMid);
            FillRect(bin, 11, 1, 9, 24, ConcreteMid);
            FillRect(bin, 2, 22, 18, 5, SlateDark);
            FillRect(bin, 4, 18, 5, 3, SlateDark); // chutes
            FillRect(bin, 13, 18, 5, 3, SlateDark);
            FillRect(bin, 4, 10, 5, 5, UrbanCream); // recycle icon dot
            FillRect(bin, 13, 10, 5, 5, UrbanPinkLight);
            ApplyOutline(bin, CityOutline);
            SavePixelSprite(bin, folder, "urban_trash_bin", SpriteAlignment.BottomCenter);

            // 3d. urban_mailbox (22x34 px)
            var mbox = CreateCanvas(22, 34);
            FillRect(mbox, 4, 1, 14, 24, UrbanPinkDark);
            FillRect(mbox, 6, 24, 10, 7, UrbanPinkMid);
            FillRect(mbox, 7, 1, 8, 6, SlateDark);
            FillRect(mbox, 6, 19, 10, 3, SlateDark); // mail slot
            FillRect(mbox, 7, 11, 8, 5, UrbanCream); // white emblem
            ApplyOutline(mbox, CityOutline);
            SavePixelSprite(mbox, folder, "urban_mailbox", SpriteAlignment.BottomCenter);

            // 3e. urban_bollard (12x22 px)
            var bollard = CreateCanvas(12, 22);
            FillRect(bollard, 3, 1, 6, 18, SlateDark);
            FillRect(bollard, 5, 2, 2, 16, SlateLight);
            FillRect(bollard, 3, 13, 6, 3, UrbanAmber); // reflective band
            FillRect(bollard, 4, 19, 4, 2, UrbanTealLight);
            ApplyOutline(bollard, CityOutline);
            SavePixelSprite(bollard, folder, "urban_bollard", SpriteAlignment.BottomCenter);

            // 3f. urban_info_board (48x64 px)
            var info = CreateCanvas(48, 64);
            FillRect(info, 6, 1, 5, 56, SlateDark);
            FillRect(info, 37, 1, 5, 56, SlateDark);
            FillRect(info, 4, 18, 40, 40, UrbanTealDark);
            FillRect(info, 7, 21, 34, 34, UrbanCream);
            FillRect(info, 9, 46, 30, 6, UrbanPurpleMid); // city guide banner
            FillRect(info, 10, 24, 16, 18, UrbanTealLight); // district map
            FillRect(info, 14, 28, 6, 6, UrbanPinkMid);
            FillRect(info, 28, 36, 10, 4, SlateMid);
            FillRect(info, 28, 29, 10, 4, SlateMid);
            FillRect(info, 28, 24, 8, 3, UrbanAmber);
            FillRect(info, 3, 57, 42, 4, UrbanTealLight);
            ApplyOutline(info, CityOutline);
            SavePixelSprite(info, folder, "urban_info_board", SpriteAlignment.BottomCenter);

            // 3g. urban_electric_box (30x38 px)
            var ebox = CreateCanvas(30, 38);
            FillRect(ebox, 3, 1, 24, 3, SlateDark);
            FillRect(ebox, 4, 4, 22, 30, ConcreteLight);
            FillRect(ebox, 4, 4, 5, 30, ConcreteMid);
            FillRect(ebox, 14, 4, 1, 30, SlateDark); // double cabinet seam
            FillRect(ebox, 17, 22, 7, 6, SlateMid); // vent louvers
            FillRect(ebox, 6, 18, 6, 6, UrbanAmber); // high-voltage decal
            FillRect(ebox, 8, 20, 2, 2, UrbanPinkDark);
            FillRect(ebox, 3, 33, 24, 3, SlateMid);
            ApplyOutline(ebox, CityOutline);
            SavePixelSprite(ebox, folder, "urban_electric_box", SpriteAlignment.BottomCenter);

            // 3h. urban_atm (34x56 px = 1.06 x 1.75 u)
            var atm = CreateCanvas(34, 56);
            FillRect(atm, 4, 1, 26, 50, UrbanPurpleDark);
            FillRect(atm, 6, 3, 22, 46, UrbanPurpleMid);
            FillRect(atm, 6, 44, 22, 8, UrbanTealDark); // header marquee
            FillRect(atm, 9, 46, 16, 4, UrbanTealLight);
            FillRect(atm, 7, 26, 20, 15, SlateDark); // screen bezel
            FillRect(atm, 9, 28, 16, 11, UrbanTealLight); // bright ATM UI glow
            FillRect(atm, 11, 31, 8, 5, UrbanCream);
            FillRect(atm, 6, 19, 22, 5, ConcreteLight); // keypad shelf
            FillRect(atm, 22, 21, 4, 2, UrbanPinkMid); // card slot
            FillRect(atm, 9, 10, 16, 5, SlateDark); // cash dispenser
            ApplyOutline(atm, CityOutline);
            SavePixelSprite(atm, folder, "urban_atm", SpriteAlignment.BottomCenter);

            // 3i. urban_neon_open (32x18 px) & urban_neon_loot (40x20 px)
            var nOpen = CreateCanvas(32, 18);
            FillRect(nOpen, 2, 2, 28, 14, SlateDark);
            FillRect(nOpen, 4, 4, 24, 10, UrbanPinkDark);
            FillRect(nOpen, 6, 6, 20, 6, UrbanPinkLight);
            FillRect(nOpen, 8, 7, 4, 4, UrbanTealLight);
            FillRect(nOpen, 14, 7, 10, 4, UrbanCream);
            ApplyOutline(nOpen, CityOutline);
            SavePixelSprite(nOpen, folder, "urban_neon_open", SpriteAlignment.Center);

            var nLoot = CreateCanvas(40, 20);
            FillRect(nLoot, 2, 2, 36, 16, SlateDark);
            FillRect(nLoot, 4, 4, 32, 12, UrbanTealDark);
            FillRect(nLoot, 6, 6, 28, 8, UrbanTealLight);
            FillRect(nLoot, 8, 8, 6, 4, UrbanAmber);
            FillRect(nLoot, 16, 8, 16, 4, UrbanCream);
            ApplyOutline(nLoot, CityOutline);
            SavePixelSprite(nLoot, folder, "urban_neon_loot", SpriteAlignment.Center);

            // 3j. urban_scooter (44x32 px = 1.375 x 1.00 u)
            var scoot = CreateCanvas(44, 32);
            // Wheels
            FillCircle(scoot, 11, 7, 5, SlateDark);
            FillCircle(scoot, 11, 7, 2, ConcreteLight);
            FillCircle(scoot, 33, 7, 5, SlateDark);
            FillCircle(scoot, 33, 7, 2, ConcreteLight);
            // Pastel teal vespa body
            FillRect(scoot, 8, 10, 22, 8, UrbanTealMid);
            FillRect(scoot, 6, 12, 14, 7, UrbanTealLight);
            FillRect(scoot, 28, 8, 6, 16, UrbanTealMid); // front shield
            FillRect(scoot, 30, 10, 4, 14, UrbanCream);
            // Seat & handlebar + headlight
            FillRect(scoot, 10, 18, 12, 4, UrbanPinkDark);
            FillRect(scoot, 29, 24, 5, 4, SlateDark);
            FillRect(scoot, 34, 24, 4, 4, UrbanWarmWin);
            ApplyOutline(scoot, CityOutline);
            SavePixelSprite(scoot, folder, "urban_scooter", SpriteAlignment.BottomCenter);

            // 3k. urban_bicycle (38x28 px)
            var bike = CreateCanvas(38, 28);
            FillCircle(bike, 9, 7, 5, SlateDark);
            FillCircle(bike, 9, 7, 3, Clear);
            FillCircle(bike, 29, 7, 5, SlateDark);
            FillCircle(bike, 29, 7, 3, Clear);
            // Pastel pink frame
            FillRect(bike, 9, 7, 10, 2, UrbanPinkMid);
            FillRect(bike, 16, 7, 2, 13, UrbanPinkMid);
            FillRect(bike, 11, 14, 15, 2, UrbanPinkLight);
            FillRect(bike, 25, 7, 3, 15, UrbanPinkMid);
            FillRect(bike, 14, 20, 6, 2, SlateDark); // saddle
            FillRect(bike, 24, 22, 6, 2, SlateDark); // handlebars
            FillRect(bike, 29, 17, 6, 5, BackpackTrim); // front basket
            ApplyOutline(bike, CityOutline);
            SavePixelSprite(bike, folder, "urban_bicycle", SpriteAlignment.BottomCenter);

            // 3l. urban_vending (32x54 px = 1.00 x 1.69 u) - pastel pink & teal beverage vending machine
            var vend = CreateCanvas(32, 54);
            FillRect(vend, 4, 1, 5, 4, SlateDark);
            FillRect(vend, 23, 1, 5, 4, SlateDark);
            FillRect(vend, 3, 4, 26, 48, UrbanPinkMid);
            FillRect(vend, 3, 4, 4, 48, UrbanPinkDark);
            FillRect(vend, 5, 44, 22, 6, UrbanTealDark); // illuminated marquee
            FillRect(vend, 7, 45, 18, 4, UrbanCream);
            FillRect(vend, 6, 22, 16, 20, SlateDark); // glass showcase
            FillRect(vend, 8, 24, 12, 16, UrbanGlassHi);
            // Tiny colorful cans on 3 shelves
            for (int r = 0; r < 3; r++)
            {
                int sy = 25 + r * 5;
                FillRect(vend, 8, sy, 12, 1, SlateMid);
                FillRect(vend, 9, sy + 1, 3, 3, UrbanTealMid);
                FillRect(vend, 13, sy + 1, 3, 3, UrbanPinkLight);
                FillRect(vend, 17, sy + 1, 2, 3, UrbanAmber);
            }
            FillRect(vend, 23, 25, 4, 12, ConcreteLight); // coin panel
            FillRect(vend, 24, 32, 2, 3, UrbanTealLight);
            FillRect(vend, 6, 10, 16, 7, SlateDark); // pickup flap
            FillRect(vend, 8, 12, 12, 3, SlateMid);
            ApplyOutline(vend, CityOutline);
            SavePixelSprite(vend, folder, "urban_vending", SpriteAlignment.BottomCenter);

            // 3m. urban_shade_tree (56x92 px = 1.75 x 2.875 u) - formal city sidewalk tree in concrete planter curb
            var uTree = CreateCanvas(56, 92);
            Color32 barkMid = new Color32(142, 98, 76, 255);
            Color32 barkDark = new Color32(102, 68, 56, 255);
            Color32 leafDeep = new Color32(60, 122, 104, 255);
            Color32 leafMid = new Color32(124, 196, 123, 255);
            Color32 leafHi = new Color32(170, 223, 138, 255);
            // Rectangular architectural sidewalk planter border
            FillRect(uTree, 10, 1, 36, 9, ConcreteMid);
            FillRect(uTree, 10, 8, 36, 3, ConcreteLight);
            FillRect(uTree, 13, 10, 30, 3, SlateDark);
            // Neat upright pruned trunk
            FillRect(uTree, 25, 11, 6, 34, barkMid);
            FillRect(uTree, 25, 11, 2, 34, barkDark);
            // Sculpted trimmed street canopy
            FillCircle(uTree, 19, 54, 13, leafDeep);
            FillCircle(uTree, 37, 54, 13, leafDeep);
            FillCircle(uTree, 28, 64, 15, leafDeep);
            FillCircle(uTree, 20, 56, 11, leafMid);
            FillCircle(uTree, 36, 56, 11, leafMid);
            FillCircle(uTree, 28, 66, 13, leafMid);
            FillCircle(uTree, 29, 71, 8, leafHi);
            FillCircle(uTree, 21, 61, 6, leafHi);
            ApplyOutline(uTree, CityOutline);
            SavePixelSprite(uTree, folder, "urban_shade_tree", SpriteAlignment.BottomCenter);
        }

        private static void DrawUrbanWindow(Texture2D tex, int x, int y, int w, int h, Color32 frame, Color32 sill, Color32 glass, Color32 hi)
        {
            FillRect(tex, x - 1, y - 2, w + 2, 2, sill);
            FillRect(tex, x, y, w, h, frame);
            FillRect(tex, x + 2, y + 2, w - 4, h - 4, glass);
            FillRect(tex, x + 3, y + h / 2, w - 6, 1, frame);
            FillRect(tex, x + w / 2, y + 2, 1, h - 4, frame);
            FillRect(tex, x + 3, y + 3, (w - 6) / 2, (h - 6) / 2, hi);
        }

        private static void GenerateEnemies()
        {
            string folder = ArtRoot + "/Enemies";

            // 1. Slime (32x32, 2 frames) - glossy pastel emerald dome
            Color32 slimeDark = new Color32(58, 146, 118, 255);
            Color32 slimeMid = new Color32(102, 206, 164, 255);
            Color32 slimeHi = new Color32(166, 236, 206, 255);
            Color32 slimeSpec = new Color32(236, 255, 246, 255);
            for (int f = 0; f < 2; f++)
            {
                var tex = CreateCanvas(32, 32);
                int sq = f == 0 ? 0 : 2;
                FillCircle(tex, 16, 10 - sq / 2, 11 + sq / 2, slimeDark);
                FillRect(tex, 4 - sq / 2, 2, 24 + sq, 9, slimeDark);
                FillCircle(tex, 16, 12 - sq / 2, 9 + sq / 2, slimeMid);
                FillRect(tex, 6 - sq / 2, 4, 20 + sq, 8, slimeMid);
                FillCircle(tex, 13, 16 - sq / 2, 4, slimeHi);
                FillRect(tex, 10, 17 - sq / 2, 3, 3, slimeSpec);
                // Eyes
                FillRect(tex, 10, 8, 3, 4, Outline);
                SetPixelSafe(tex, 10, 11, slimeSpec);
                FillRect(tex, 19, 8, 3, 4, Outline);
                SetPixelSafe(tex, 19, 11, slimeSpec);
                FillRect(tex, 0, 0, 32, 2, Clear);
                ApplyOutline(tex, Outline);
                SavePixelSprite(tex, folder, $"enemy_slime_{f}", SpriteAlignment.BottomCenter);
            }

            // 2. Goblin (32x40, 2 frames)
            Color32 gobSkin = new Color32(132, 178, 104, 255);
            Color32 gobSkinDark = new Color32(94, 136, 74, 255);
            Color32 gobCloak = new Color32(148, 86, 98, 255);
            Color32 gobCloakDark = new Color32(102, 58, 70, 255);
            Color32 gobEye = new Color32(254, 222, 116, 255);
            Color32 blade = new Color32(226, 232, 238, 255);
            for (int f = 0; f < 2; f++)
            {
                var tex = CreateCanvas(32, 40);
                int step = f == 0 ? 0 : 2;
                FillRect(tex, 10 - step, 2, 4, 8, gobCloakDark);
                FillRect(tex, 18 + step, 2, 4, 8, gobCloakDark);
                FillRect(tex, 8, 10, 16, 14, gobCloak);
                FillRect(tex, 8, 10, 5, 14, gobCloakDark);
                FillRect(tex, 8, 14, 16, 3, BackpackDark); // belt
                FillRect(tex, 15, 14, 3, 3, gobEye);       // buckle
                FillRect(tex, 10, 24, 12, 10, gobSkin);
                FillRect(tex, 5, 28, 5, 4, gobSkinDark);
                FillRect(tex, 22, 28, 5, 4, gobSkin);
                FillRect(tex, 8, 32, 16, 5, gobCloak);
                FillRect(tex, 13, 28, 3, 3, gobEye);
                FillRect(tex, 19, 28, 3, 3, gobEye);
                // Curved bronze-steel dagger
                FillRect(tex, 24, 14 + step, 6, 4, blade);
                FillRect(tex, 28, 16 + step, 3, 3, blade);
                ApplyOutline(tex, Outline);
                SavePixelSprite(tex, folder, $"enemy_goblin_{f}", SpriteAlignment.BottomCenter);
            }

            // 3. Damin (32x36, 2 frames) - flying one-eyed monster with small back wings
            Color32 daminDark = new Color32(78, 52, 118, 255);
            Color32 daminMid = new Color32(138, 92, 184, 255);
            Color32 daminHi = new Color32(198, 152, 232, 255);
            Color32 wingCol = new Color32(106, 76, 148, 255);
            Color32 wingHi = new Color32(174, 134, 214, 255);
            Color32 eyeWhite = new Color32(252, 248, 236, 255);
            Color32 eyeIris = new Color32(236, 86, 132, 255);
            for (int f = 0; f < 2; f++)
            {
                var tex = CreateCanvas(32, 36);
                int bob = f == 0 ? 0 : 2;
                int flap = f == 0 ? 0 : 3;
                // Small back wings (left & right behind body)
                FillRect(tex, 2, 18 + bob + flap, 7, 6, wingCol);
                FillRect(tex, 4, 20 + bob + flap, 4, 3, wingHi);
                FillRect(tex, 23, 18 + bob + flap, 7, 6, wingCol);
                FillRect(tex, 24, 20 + bob + flap, 4, 3, wingHi);
                // Small wispy tail
                FillRect(tex, 13, 6 + bob, 6, 5, daminDark);
                // Round flying body
                FillCircle(tex, 16, 19 + bob, 9, daminDark);
                FillCircle(tex, 16, 20 + bob, 8, daminMid);
                FillCircle(tex, 14, 23 + bob, 4, daminHi);
                // Single large central eye
                FillCircle(tex, 16, 19 + bob, 5, eyeWhite);
                FillCircle(tex, 16, 19 + bob, 3, eyeIris);
                FillRect(tex, 15, 18 + bob, 2, 2, Outline);
                SetPixelSafe(tex, 14, 21 + bob, eyeWhite);
                ApplyOutline(tex, Outline);
                SavePixelSprite(tex, folder, $"enemy_damin_{f}", SpriteAlignment.BottomCenter);
            }

            // 4. Dragon (48x44, 2 frames) - formidable pastel crimson/gold urban-fantasy dragon
            Color32 dragDark = new Color32(138, 42, 68, 255);
            Color32 dragMid = new Color32(204, 72, 98, 255);
            Color32 dragBelly = new Color32(246, 210, 134, 255);
            Color32 dragWing = new Color32(114, 52, 96, 255);
            Color32 dragHorn = new Color32(248, 236, 196, 255);
            Color32 dragEye = new Color32(142, 246, 224, 255);
            for (int f = 0; f < 2; f++)
            {
                var tex = CreateCanvas(48, 44);
                int step = f == 0 ? 0 : 2;
                int wingY = f == 0 ? 0 : 3;
                // Tail extending back-left
                FillRect(tex, 4, 8, 12, 5, dragDark);
                FillRect(tex, 2, 11, 5, 4, dragBelly);
                // Wings
                FillRect(tex, 8, 22 + wingY, 14, 10, dragWing);
                FillRect(tex, 6, 28 + wingY, 10, 6, dragDark);
                // Legs
                FillRect(tex, 16 - step, 2, 6, 9, dragDark);
                FillRect(tex, 27 + step, 2, 6, 9, dragDark);
                // Torso & belly scales
                FillCircle(tex, 24, 16, 10, dragDark);
                FillCircle(tex, 25, 17, 9, dragMid);
                FillRect(tex, 24, 10, 8, 12, dragBelly);
                // Neck & fierce horned head
                FillRect(tex, 28, 22, 13, 11, dragMid);
                FillRect(tex, 34, 22, 10, 6, dragDark); // snout
                FillRect(tex, 28, 33, 3, 6, dragHorn);  // back horn
                FillRect(tex, 33, 33, 3, 5, dragHorn);  // front horn
                // Glowing turquoise eye
                FillRect(tex, 34, 28, 4, 3, dragEye);
                SetPixelSafe(tex, 36, 29, Outline);
                // Flame ember at snout tip
                FillRect(tex, 43, 23 + step / 2, 3, 3, dragBelly);
                ApplyOutline(tex, Outline);
                SavePixelSprite(tex, folder, $"enemy_dragon_{f}", SpriteAlignment.BottomCenter);
            }
        }

        private static void GenerateItems()
        {
            string folder = ArtRoot + "/Items";

            // 1. Slime Gel (10 LMN)
            var gel = CreateCanvas(24, 24);
            FillCircle(gel, 12, 10, 7, new Color32(98, 204, 162, 255));
            FillCircle(gel, 10, 13, 3, new Color32(204, 250, 230, 255));
            ApplyOutline(gel, Outline);
            SavePixelSprite(gel, folder, "item_slime_gel", SpriteAlignment.Center);

            // 2. Cursed Eye (25 LMN - Damin drop)
            var eye = CreateCanvas(24, 24);
            FillCircle(eye, 12, 12, 8, new Color32(138, 92, 184, 255));
            FillCircle(eye, 12, 12, 6, new Color32(252, 248, 236, 255));
            FillCircle(eye, 12, 12, 3, new Color32(226, 74, 128, 255));
            FillRect(eye, 11, 11, 2, 2, Outline);
            SetPixelSafe(eye, 10, 14, new Color32(255, 255, 255, 255));
            ApplyOutline(eye, Outline);
            SavePixelSprite(eye, folder, "item_cursed_eye", SpriteAlignment.Center);

            // 3. Rusty Dagger (60 LMN - Goblin drop)
            var dagger = CreateCanvas(24, 24);
            Color32 rustDark = new Color32(134, 78, 52, 255);
            Color32 rustBlade = new Color32(194, 134, 96, 255);
            Color32 steelHi = new Color32(226, 218, 206, 255);
            Color32 grip = new Color32(92, 64, 54, 255);
            // Diagonal blade from bottom-left to top-right
            for (int i = 0; i < 11; i++)
            {
                FillRect(dagger, 9 + i, 9 + i, 3, 3, rustBlade);
                SetPixelSafe(dagger, 9 + i, 11 + i, steelHi);
                if (i % 3 == 0) SetPixelSafe(dagger, 10 + i, 9 + i, rustDark);
            }
            // Crossguard & handle
            FillRect(dagger, 6, 10, 6, 2, rustDark);
            FillRect(dagger, 8, 6, 2, 6, rustDark);
            FillRect(dagger, 4, 4, 4, 4, grip);
            ApplyOutline(dagger, Outline);
            SavePixelSprite(dagger, folder, "item_rusty_dagger", SpriteAlignment.Center);

            // 4. Dragon Blood (150 LMN - Dragon drop)
            var blood = CreateCanvas(24, 24);
            // Glass vial with glowing crimson essence
            FillRect(blood, 9, 18, 6, 3, new Color32(182, 132, 86, 255)); // cork
            FillRect(blood, 8, 15, 8, 3, new Color32(214, 232, 242, 255)); // neck
            FillCircle(blood, 12, 9, 7, new Color32(168, 34, 62, 255));
            FillCircle(blood, 12, 9, 5, new Color32(232, 64, 92, 255));
            FillCircle(blood, 10, 11, 2, new Color32(255, 198, 208, 255));
            ApplyOutline(blood, Outline);
            SavePixelSprite(blood, folder, "item_dragon_blood", SpriteAlignment.Center);
        }

        private static void GenerateVfx()
        {
            string folder = ArtRoot + "/VFX";

            var slash = CreateCanvas(32, 32);
            Color32 arcOuter = new Color32(124, 226, 214, 210);
            Color32 arcCore = new Color32(248, 255, 252, 255);
            for (int y = 0; y < 32; y++)
            {
                for (int x = 0; x < 32; x++)
                {
                    float dx = (x - 10f) / 16f;
                    float dy = (y - 16f) / 14f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (dx > 0f && r > 0.72f && r < 1.05f)
                    {
                        slash.SetPixel(x, y, (r > 0.84f && r < 0.96f) ? arcCore : arcOuter);
                    }
                }
            }
            SavePixelSprite(slash, folder, "vfx_slash", SpriteAlignment.Center);

            var pt = CreateCanvas(8, 8);
            FillRect(pt, 1, 1, 6, 6, new Color32(255, 255, 255, 255));
            SavePixelSprite(pt, folder, "vfx_particle", SpriteAlignment.Center);

            // Golden-turquoise radiant crescent shockwave for Power Strike (48x40)
            var wave = CreateCanvas(48, 40);
            Color32 waveCyan = new Color32(114, 232, 224, 235);
            Color32 waveGold = new Color32(252, 206, 92, 255);
            Color32 waveCore = new Color32(255, 252, 228, 255);
            for (int y = 2; y < 38; y++)
            {
                for (int x = 2; x < 46; x++)
                {
                    float dx = (x - 10f) / 30f;
                    float dy = (y - 20f) / 17f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (dx > 0.08f && r > 0.62f && r < 1.04f)
                    {
                        Color32 c = (r > 0.81f && r < 0.93f) ? waveCore : (r > 0.72f ? waveGold : waveCyan);
                        wave.SetPixel(x, y, c);
                    }
                }
            }
            ApplyOutline(wave, Outline);
            SavePixelSprite(wave, folder, "vfx_power_strike", SpriteAlignment.Center);
        }

        private static void GenerateMerchant()
        {
            string folder = ArtRoot + "/Characters";
            Color32 robe = new Color32(218, 170, 86, 255);
            Color32 robeShade = new Color32(168, 122, 60, 255);
            Color32 robeTrim = new Color32(104, 196, 186, 255);
            Color32 hat = new Color32(92, 74, 112, 255);
            Color32 tablet = new Color32(142, 228, 220, 255);

            for (int f = 0; f < 2; f++)
            {
                var tex = CreateCanvas(32, 48);
                int by = f == 0 ? 0 : -1;
                FillRect(tex, 8, 2, 16, 26 + by, robe);
                FillRect(tex, 8, 2, 5, 26 + by, robeShade);
                FillRect(tex, 14, 3, 4, 24 + by, robeTrim);
                FillRect(tex, 10, 28 + by, 12, 10, Skin);
                FillRect(tex, 10, 28 + by, 3, 9, SkinShade);
                FillRect(tex, 14, 32 + by, 2, 3, Outline);
                FillRect(tex, 19, 32 + by, 2, 3, Outline);
                FillRect(tex, 6, 38 + by, 20, 5, hat);
                FillRect(tex, 10, 42 + by, 12, 4, hat);
                FillRect(tex, 20, 40 + by, 4, 4, robe);
                FillRect(tex, 22, 18 + by, 6, 8, tablet);
                ApplyOutline(tex, Outline);
                SavePixelSprite(tex, folder, $"npc_merchant_{f}", SpriteAlignment.BottomCenter);
            }
        }

        private static void GenerateUiIcons()
        {
            string folder = ArtRoot + "/UI";

            var coin = CreateCanvas(32, 32);
            FillCircle(coin, 16, 16, 12, new Color32(236, 188, 78, 255));
            FillCircle(coin, 16, 16, 9, new Color32(252, 228, 138, 255));
            FillRect(coin, 13, 10, 6, 12, new Color32(104, 204, 194, 255));
            ApplyOutline(coin, Outline);
            SavePixelSprite(coin, folder, "icon_lumen", SpriteAlignment.Center);

            var heart = CreateCanvas(32, 32);
            Color32 red = new Color32(226, 96, 114, 255);
            Color32 hi = new Color32(252, 184, 192, 255);
            FillCircle(heart, 11, 20, 6, red);
            FillCircle(heart, 21, 20, 6, red);
            for (int y = 5; y <= 19; y++)
            {
                int halfW = Mathf.RoundToInt(((y - 5f) / 14f) * 11f);
                FillRect(heart, 16 - halfW, y, halfW * 2, 1, red);
            }
            FillCircle(heart, 10, 21, 2, hi);
            ApplyOutline(heart, Outline);
            SavePixelSprite(heart, folder, "icon_heart", SpriteAlignment.Center);

            // Skill 1 Icon: Dash (32x32 pastel cyan speed chevrons + winged boot motif)
            var dashIcon = CreateCanvas(32, 32);
            Color32 dashCyan = new Color32(96, 224, 216, 255);
            Color32 dashHi = new Color32(218, 255, 248, 255);
            Color32 dashTrail = new Color32(142, 188, 246, 255);
            // Trailing speed lines
            FillRect(dashIcon, 3, 19, 8, 3, dashTrail);
            FillRect(dashIcon, 5, 13, 7, 3, dashTrail);
            FillRect(dashIcon, 3, 8, 9, 2, dashTrail);
            // Double forward speed chevrons
            for (int i = 0; i < 7; i++)
            {
                FillRect(dashIcon, 12 + i, 9 + i, 4, 3, dashCyan);
                FillRect(dashIcon, 12 + i, 21 - i, 4, 3, dashCyan);
                FillRect(dashIcon, 19 + i, 9 + i, 4, 3, dashHi);
                FillRect(dashIcon, 19 + i, 21 - i, 4, 3, dashHi);
            }
            ApplyOutline(dashIcon, Outline);
            SavePixelSprite(dashIcon, folder, "icon_skill_dash", SpriteAlignment.Center);

            // Skill 2 Icon: Power Strike (32x32 radiant golden heavy blade & crimson shockwave)
            var strikeIcon = CreateCanvas(32, 32);
            Color32 strikeGold = new Color32(252, 206, 88, 255);
            Color32 strikeCore = new Color32(255, 250, 216, 255);
            Color32 strikeAura = new Color32(236, 92, 122, 255);
            // Shockwave arc
            FillCircle(strikeIcon, 18, 16, 10, strikeAura);
            FillCircle(strikeIcon, 14, 16, 9, Clear);
            // Diagonal heavy sword blade
            for (int i = 0; i < 14; i++)
            {
                FillRect(strikeIcon, 9 + i, 9 + i, 5, 4, strikeGold);
                SetPixelSafe(strikeIcon, 10 + i, 11 + i, strikeCore);
            }
            // Crossguard & hilt
            FillRect(strikeIcon, 6, 11, 7, 3, strikeAura);
            FillRect(strikeIcon, 9, 6, 3, 7, strikeAura);
            FillRect(strikeIcon, 5, 5, 4, 4, new Color32(118, 78, 66, 255));
            ApplyOutline(strikeIcon, Outline);
            SavePixelSprite(strikeIcon, folder, "icon_skill_power_strike", SpriteAlignment.Center);
        }

        // =========================================================================
        // HELPERS
        // =========================================================================

        private static void DrawDetailedWindow(Texture2D tex, int x, int y, int w, int h, Color32 frame, Color32 shutter, Color32 glass, Color32 glassHi)
        {
            FillRect(tex, x - 3, y, 3, h, shutter);
            FillRect(tex, x + w, y, 3, h, shutter);
            FillRect(tex, x, y, w, h, frame);
            FillRect(tex, x + 2, y + 2, w - 4, h - 4, glass);
            FillRect(tex, x + 3, y + h - 5, w - 6, 2, glassHi);
            FillRect(tex, x + w / 2 - 1, y + 2, 2, h - 4, frame);
            FillRect(tex, x + 2, y + h / 2 - 1, w - 4, 2, frame);
        }

        private static void FillCircle(Texture2D tex, int cx, int cy, int r, Color32 col)
        {
            int r2 = r * r;
            for (int y = cy - r; y <= cy + r; y++)
            {
                for (int x = cx - r; x <= cx + r; x++)
                {
                    int dx = x - cx;
                    int dy = y - cy;
                    if (dx * dx + dy * dy <= r2)
                    {
                        SetPixelSafe(tex, x, y, col);
                    }
                }
            }
        }

        private static float SmoothStep(float edge0, float edge1, float x)
        {
            float t = Mathf.Clamp01((x - edge0) / Mathf.Max(0.0001f, edge1 - edge0));
            return t * t * (3f - 2f * t);
        }

        private static Texture2D CreateCanvas(int width, int height)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var pixels = new Color32[width * height];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = Clear;
            tex.SetPixels32(pixels);
            return tex;
        }

        private static void FillRect(Texture2D tex, int x, int y, int w, int h, Color32 color)
        {
            for (int py = y; py < y + h; py++)
            {
                for (int px = x; px < x + w; px++)
                {
                    SetPixelSafe(tex, px, py, color);
                }
            }
        }

        private static void SetPixelSafe(Texture2D tex, int x, int y, Color32 color)
        {
            if (x < 0 || x >= tex.width || y < 0 || y >= tex.height) return;
            tex.SetPixel(x, y, color);
        }

        private static void ApplyOutline(Texture2D tex, Color32 outlineColor)
        {
            int w = tex.width;
            int h = tex.height;
            Color32[] src = tex.GetPixels32();
            Color32[] dst = (Color32[])src.Clone();

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    if (src[y * w + x].a != 0) continue;
                    bool touchesOpaque =
                        (x > 0 && src[y * w + (x - 1)].a > 0) ||
                        (x < w - 1 && src[y * w + (x + 1)].a > 0) ||
                        (y > 0 && src[(y - 1) * w + x].a > 0) ||
                        (y < h - 1 && src[(y + 1) * w + x].a > 0);
                    if (touchesOpaque)
                    {
                        dst[y * w + x] = outlineColor;
                    }
                }
            }

            tex.SetPixels32(dst);
        }

        private static void SavePixelSprite(Texture2D tex, string folder, string name, SpriteAlignment alignment)
        {
            SaveTexture(tex, folder, name, SpritePPU, alignment, FilterMode.Point, TextureWrapMode.Clamp, false, 512);
        }

        private static void SaveTexture(
            Texture2D tex,
            string folder,
            string name,
            float ppu,
            SpriteAlignment alignment,
            FilterMode filterMode,
            TextureWrapMode wrapMode,
            bool fullRectMesh,
            int maxTextureSize,
            Vector4? spriteBorder = null)
        {
            Directory.CreateDirectory(folder);
            string assetPath = $"{folder}/{name}.png";
            tex.Apply();
            byte[] png = tex.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(tex);
            File.WriteAllBytes(assetPath, png);

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = ppu;
            importer.filterMode = filterMode;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.anisoLevel = 0;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = maxTextureSize;
            importer.alphaIsTransparency = true;
            importer.wrapModeU = wrapMode;
            importer.wrapModeV = TextureWrapMode.Clamp;
            if (spriteBorder.HasValue)
            {
                importer.spriteBorder = spriteBorder.Value;
            }

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)alignment;
            if (fullRectMesh)
            {
                settings.spriteMeshType = SpriteMeshType.FullRect;
            }
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
        }
    }
}
