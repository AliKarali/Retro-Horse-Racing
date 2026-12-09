using UnityEngine;

namespace HorseRacer
{
    /// <summary>A parallax background for one zone (city / forest / coast).</summary>
    public class Background
    {
        public string Name;
        public PixelBuffer Sky;      // screen-sized, static (contains sun)
        public PixelBuffer Clouds;   // wide, slow parallax
        public PixelBuffer Far;      // wide, medium parallax
        public PixelBuffer Near;     // wide, fast parallax
        public Color32 Ground;       // fill colour below the horizon
    }

    public static class Backgrounds
    {
        public const int BW = 768;
        static System.Random rng;
        static float R() { return (float)rng.NextDouble(); }
        static Color32 C(int hex) { return PixelBuffer.C(hex); }

        static readonly int[,] Bayer4 = { { 0, 8, 2, 10 }, { 12, 4, 14, 6 }, { 3, 11, 1, 9 }, { 15, 7, 13, 5 } };

        public static Background[] Build(int w, int horizon)
        {
            rng = new System.Random(99);
            return new[]
            {
                BuildCity(w, horizon), BuildForest(w, horizon), BuildCoast(w, horizon),
                BuildDesert(w, horizon), BuildDeadForest(w, horizon), BuildFacility(w, horizon),
                BuildNeon(w, horizon), BuildKingdom(w, horizon), BuildSpace(w, horizon), BuildMountains(w, horizon)
            };
        }

        /// <summary>Banded, ordered-dithered vertical gradient â€” very 16-bit.</summary>
        static PixelBuffer Gradient(int w, int h, int[] stops)
        {
            var b = new PixelBuffer(w, h);
            const int bands = 14;
            for (int y = 0; y < h; y++)
            {
                float t = (float)y / (h - 1);
                for (int x = 0; x < w; x++)
                {
                    float d = (Bayer4[y & 3, x & 3] + 0.5f) / 16f - 0.5f;
                    float tq = Mathf.Clamp01(Mathf.Floor(t * bands + d + 0.5f) / bands);
                    b.Px[y * w + x] = SampleStops(stops, tq);
                }
            }
            return b;
        }

        static Color32 SampleStops(int[] stops, float t)
        {
            float f = t * (stops.Length - 1);
            int i = Mathf.Clamp((int)f, 0, stops.Length - 2);
            return PixelBuffer.Lerp(C(stops[i]), C(stops[i + 1]), f - i);
        }

        static void Cloud(PixelBuffer b, float x, float y, float s, Color32 light, Color32 shade)
        {
            // draw at x and x-BW so it wraps seamlessly
            for (int k = -1; k <= 1; k++)
            {
                float ox = x + k * BW;
                b.FillEllipse(ox, y + 2 * s, 16 * s, 5 * s, shade);
                b.FillEllipse(ox - 8 * s, y, 9 * s, 6 * s, light);
                b.FillEllipse(ox + 3 * s, y - 3 * s, 10 * s, 7 * s, light);
                b.FillEllipse(ox + 12 * s, y + 1 * s, 8 * s, 5 * s, light);
            }
        }

        static void Wrapped(System.Action<float> draw, float x)
        {
            draw(x); draw(x - BW); draw(x + BW);
        }

        // ------------------------------------------------------------------ CITY
        static Background BuildCity(int w, int horizon)
        {
            var bg = new Background { Name = "SUNSET CITY", Ground = C(0x1f7a2a) };
            bg.Sky = Gradient(w, horizon, new[] { 0x140a33, 0x3b1460, 0x8e2a6b, 0xe0566a, 0xff9a3c });
            // big retro striped sun
            float sx = w * 0.62f, sy = horizon - 22, sr = 40;
            for (int y = (int)(sy - sr); y <= (int)(sy + sr); y++)
            {
                float dy = (y - sy) / sr;
                if (dy * dy > 1) continue;
                float t = (y - (sy - sr)) / (2 * sr);
                // horizontal gaps in the lower half
                if (t > 0.5f)
                {
                    float band = (t - 0.5f) * 14f;
                    if ((band - Mathf.Floor(band)) < (t - 0.45f) * 0.9f) continue;
                }
                float hw = sr * Mathf.Sqrt(1 - dy * dy);
                Color32 c = PixelBuffer.Lerp(C(0xfff176), C(0xff4f8b), t);
                bg.Sky.HLine((int)(sx - hw), (int)(sx + hw), y, c);
            }
            for (int i = 0; i < 40; i++) bg.Sky.Set((int)(R() * w), (int)(R() * horizon * 0.35f), C(0xffffff));

            bg.Clouds = new PixelBuffer(BW, horizon);
            for (int i = 0; i < 6; i++)
            {
                float x = R() * BW, y = 14 + R() * 30, len = 30 + R() * 20;
                Wrapped(ox =>
                {
                    bg.Clouds.FillEllipse(ox, y, len, 2.5f, C(0xb5487a));
                    bg.Clouds.FillEllipse(ox + 10, y + 3, 22, 1.5f, C(0xd8608a));
                }, x);
            }

            bg.Far = new PixelBuffer(BW, horizon);
            Color32 b1 = C(0x2a1747), b2 = C(0x3a2160), win = C(0xffd166);
            for (int pass = 0; pass < 2; pass++)
            {
                int x = 0;
                while (x < BW)
                {
                    int bw = 10 + (int)(R() * 26), bh = (pass == 0 ? 30 : 14) + (int)(R() * (pass == 0 ? 55 : 35));
                    Color32 col = pass == 0 ? b2 : b1;
                    int top = horizon - bh;
                    bg.Far.FillRect(x, top, bw, bh, col);
                    if (R() < 0.3f) bg.Far.FillRect(x + bw / 2, top - 8, 1, 8, col);
                    if (R() < 0.3f) bg.Far.FillTriangle(x, top, x + bw, top, x + bw / 2f, top - 6, col);
                    for (int wy = top + 4; wy < horizon - 3; wy += 4)
                        for (int wx = x + 2; wx < x + bw - 2; wx += 3)
                            if (R() < (pass == 0 ? 0.2f : 0.35f)) bg.Far.Set(wx, wy, win);
                    x += bw + (pass == 0 ? (int)(R() * 12) : 0);
                }
            }

            bg.Near = new PixelBuffer(BW, horizon);
            HillLine(bg.Near, horizon, 10, 6, 0.025f, C(0x14532d));
            TreeLine(bg.Near, horizon, 6, C(0x0f3f22), 40);
            return bg;
        }

        // ------------------------------------------------------------------ FOREST
        static Background BuildForest(int w, int horizon)
        {
            var bg = new Background { Name = "WHISPER FOREST", Ground = C(0x1c6b28) };
            bg.Sky = Gradient(w, horizon, new[] { 0x2b5fbf, 0x4f8fe0, 0x9cc9f2, 0xd6efff });
            bg.Sky.FillEllipse(w * 0.2f, 22, 9, 9, C(0xfffde7));

            bg.Clouds = new PixelBuffer(BW, horizon);
            for (int i = 0; i < 9; i++)
                Cloud(bg.Clouds, R() * BW, 12 + R() * 36, 0.7f + R() * 0.8f, C(0xffffff), C(0xc9def5));

            bg.Far = new PixelBuffer(BW, horizon);
            // two mountain ranges with snow caps
            Mountains(bg.Far, horizon, 6, 70, C(0x6c7fae), C(0xf1f5ff), 1.0f);
            Mountains(bg.Far, horizon, 9, 45, C(0x4b5f8f), C(0xdfe7ff), 0.7f);

            bg.Near = new PixelBuffer(BW, horizon);
            HillLine(bg.Near, horizon, 8, 5, 0.03f, C(0x1f5a30));
            TreeLine(bg.Near, horizon, 4, C(0x163f22), 110);
            TreeLine(bg.Near, horizon, 2, C(0x1e5c2e), 90);
            return bg;
        }

        // ------------------------------------------------------------------ COAST
        static Background BuildCoast(int w, int horizon)
        {
            var bg = new Background { Name = "SUNNY BEACH", Ground = C(0x1e6fb5) };
            bg.Sky = Gradient(w, horizon, new[] { 0x1e88e5, 0x42a5f5, 0x90caf9, 0xe3f6ff });
            // sun with glow
            float sx = w * 0.3f, sy = 30;
            bg.Sky.BlendEllipse(sx, sy, 26, 26, C(0xffffff), 0.18f);
            bg.Sky.BlendEllipse(sx, sy, 18, 18, C(0xfff9c4), 0.35f);
            bg.Sky.FillEllipse(sx, sy, 11, 11, C(0xfffde7));

            bg.Clouds = new PixelBuffer(BW, horizon);
            for (int i = 0; i < 7; i++)
                Cloud(bg.Clouds, R() * BW, 10 + R() * 34, 0.6f + R() * 0.7f, C(0xffffff), C(0xd4ecfb));

            bg.Far = new PixelBuffer(BW, horizon);
            // sea band
            int seaTop = horizon - 16;
            for (int y = seaTop; y < horizon; y++)
            {
                float t = (float)(y - seaTop) / 16f;
                bg.Far.HLine(0, BW - 1, y, PixelBuffer.Lerp(C(0x1565c0), C(0x1e88e5), t));
            }
            for (int i = 0; i < 140; i++)
            {
                int y = seaTop + 1 + (int)(R() * 15), x = (int)(R() * BW);
                bg.Far.HLine(x, x + 1 + (int)(R() * 4), y, C(0xbbdefb));
            }
            // islands
            for (int k = 0; k < 3; k++)
            {
                float ix = R() * BW, iw = 14 + R() * 18, ih = 4 + R() * 4;
                Wrapped(ox => bg.Far.FillEllipse(ox, seaTop + 1, iw, ih, C(0x2e7d5b)), ix);
                Wrapped(ox => bg.Far.FillEllipse(ox - iw * 0.2f, seaTop - ih * 0.4f, iw * 0.5f, ih * 0.6f, C(0x3a8f68)), ix);
            }
            // lighthouse
            float lx = BW * 0.75f;
            bg.Far.FillEllipse(lx, seaTop + 1, 22, 6, C(0x5d6d63));
            bg.Far.FillRect((int)lx - 3, seaTop - 26, 6, 26, C(0xffffff));
            for (int s = 0; s < 3; s++) bg.Far.FillRect((int)lx - 3, seaTop - 22 + s * 8, 6, 3, C(0xe53935));
            bg.Far.FillRect((int)lx - 4, seaTop - 30, 8, 4, C(0x37474f));
            bg.Far.FillRect((int)lx - 2, seaTop - 29, 4, 2, C(0xfff176));
            // distant boats
            for (int k = 0; k < 4; k++)
            {
                int bx = (int)(R() * BW), by = seaTop + 4 + (int)(R() * 8);
                bg.Far.FillRect(bx - 4, by, 9, 2, C(0x5d4037));
                bg.Far.FillTriangle(bx, by - 9, bx, by - 1, bx + 5, by - 1, C(0xffffff));
            }

            bg.Near = new PixelBuffer(BW, horizon);
            // a couple of seagulls
            for (int k = 0; k < 6; k++)
            {
                int gx = (int)(R() * BW), gy = 20 + (int)(R() * 40);
                bg.Near.Line(gx - 3, gy - 1, gx, gy + 1, C(0x37474f));
                bg.Near.Line(gx, gy + 1, gx + 3, gy - 1, C(0x37474f));
            }
            return bg;
        }


        // ------------------------------------------------------------------ DESERT
        static Background BuildDesert(int w, int horizon)
        {
            var bg = new Background { Name = "DESERT", Ground = C(0xe0b26a) };
            bg.Sky = Gradient(w, horizon, new[] { 0x3d7bd6, 0x7fb2e8, 0xf6c879, 0xffe2a8 });
            float sx = w * 0.7f, sy = 26;
            bg.Sky.BlendEllipse(sx, sy, 30, 30, C(0xffffff), 0.15f);
            bg.Sky.BlendEllipse(sx, sy, 20, 20, C(0xfff9c4), 0.3f);
            bg.Sky.FillEllipse(sx, sy, 12, 12, C(0xfffde7));

            bg.Clouds = new PixelBuffer(BW, horizon);
            for (int i = 0; i < 4; i++)
            {
                float x = R() * BW, y = 12 + R() * 20, len = 24 + R() * 20;
                Wrapped(ox => bg.Clouds.FillEllipse(ox, y, len, 2f, C(0xfff3e0)), x);
            }

            bg.Far = new PixelBuffer(BW, horizon);
            // flat-topped mesas
            for (int i = 0; i < 7; i++)
            {
                float x = R() * BW, tw = 18 + R() * 30, h = 18 + R() * 34;
                Color32 col = R() < 0.5f ? C(0xb5562f) : C(0xa14a28);
                Wrapped(ox =>
                {
                    bg.Far.FillQuad(ox - tw * 0.5f, horizon - h, ox + tw * 0.5f, horizon - h, ox + tw * 0.5f + h * 0.6f, horizon, ox - tw * 0.5f - h * 0.6f, horizon, col);
                    bg.Far.FillQuad(ox + tw * 0.2f, horizon - h, ox + tw * 0.5f, horizon - h, ox + tw * 0.5f + h * 0.6f, horizon, ox + tw * 0.3f, horizon, PixelBuffer.Shade(col, 0.78f));
                    for (int k = 1; k < 4; k++) bg.Far.HLine((int)(ox - tw * 0.5f - h * 0.15f * k), (int)(ox + tw * 0.5f + h * 0.15f * k), (int)(horizon - h + h * 0.25f * k), PixelBuffer.Shade(col, 1.12f));
                }, x);
            }

            bg.Near = new PixelBuffer(BW, horizon);
            HillLine(bg.Near, horizon, 7, 5, 0.03f, C(0xd9a35a));
            for (int i = 0; i < 26; i++)
            {
                float x = R() * BW, h = 6 + R() * 8;
                Wrapped(ox =>
                {
                    bg.Near.FillRect((int)ox, (int)(horizon - 6 - h), 2, (int)h, C(0x2e6b34));
                    bg.Near.FillRect((int)ox - 2, (int)(horizon - 6 - h * 0.7f), 2, 1, C(0x2e6b34));
                    bg.Near.FillRect((int)ox - 2, (int)(horizon - 6 - h * 0.9f), 1, 3, C(0x2e6b34));
                }, x);
            }
            return bg;
        }

        // ------------------------------------------------------------------ DEAD FOREST
        static Background BuildDeadForest(int w, int horizon)
        {
            var bg = new Background { Name = "DEAD FOREST", Ground = C(0x3b3a2e) };
            bg.Sky = Gradient(w, horizon, new[] { 0x120d1c, 0x2d2240, 0x5a4a66, 0x8f8396 });
            float mx = w * 0.25f, my = 26;
            bg.Sky.BlendEllipse(mx, my, 22, 22, C(0xd8e0ff), 0.12f);
            bg.Sky.FillEllipse(mx, my, 12, 12, C(0xe8ecff));
            bg.Sky.FillEllipse(mx - 4, my - 3, 3, 2, C(0xc5cbe0));
            bg.Sky.FillEllipse(mx + 4, my + 4, 2, 2, C(0xc5cbe0));
            for (int i = 0; i < 25; i++) bg.Sky.Set((int)(R() * w), (int)(R() * horizon * 0.4f), C(0xb8b0c8));

            bg.Clouds = new PixelBuffer(BW, horizon);
            for (int i = 0; i < 7; i++)
            {
                float x = R() * BW, y = 16 + R() * 36, len = 30 + R() * 30;
                Wrapped(ox =>
                {
                    bg.Clouds.FillEllipse(ox, y, len, 3f, C(0x4a3f58));
                    bg.Clouds.FillEllipse(ox + 12, y + 3, len * 0.6f, 2f, C(0x5d5070));
                }, x);
            }

            bg.Far = new PixelBuffer(BW, horizon);
            HillLine(bg.Far, horizon, 22, 10, 0.02f, C(0x2b2433));
            BareTrees(bg.Far, horizon - 18, 40, 12, 22, C(0x2b2433));

            bg.Near = new PixelBuffer(BW, horizon);
            HillLine(bg.Near, horizon, 6, 4, 0.03f, C(0x1c1822));
            BareTrees(bg.Near, horizon - 5, 26, 16, 30, C(0x14111a));
            return bg;
        }

        static void BareTrees(PixelBuffer b, int baseY, int count, float minH, float maxH, Color32 col)
        {
            for (int i = 0; i < count; i++)
            {
                float x = R() * BW, h = minH + R() * (maxH - minH);
                float lean = (R() - 0.5f) * 4f;
                Wrapped(ox =>
                {
                    b.ThickLine(ox, baseY + 1, ox + lean, baseY - h, 2, col);
                    b.Line(ox + lean * 0.5f, baseY - h * 0.5f, ox + lean * 0.5f - h * 0.3f, baseY - h * 0.85f, col);
                    b.Line(ox + lean * 0.7f, baseY - h * 0.65f, ox + lean * 0.7f + h * 0.3f, baseY - h * 0.95f, col);
                    b.Line(ox + lean, baseY - h, ox + lean - 3, baseY - h - 4, col);
                }, x);
            }
        }

        // ------------------------------------------------------------------ FACILITY
        static Background BuildFacility(int w, int horizon)
        {
            var bg = new Background { Name = "FACILITY", Ground = C(0x5a5a55) };
            bg.Sky = Gradient(w, horizon, new[] { 0x3c4a44, 0x6b7a64, 0xa3a88a, 0xcfcba6 });
            bg.Sky.BlendEllipse(w * 0.55f, 30, 14, 14, C(0xfff9c4), 0.5f);

            bg.Clouds = new PixelBuffer(BW, horizon);
            for (int i = 0; i < 8; i++)
            {
                float x = R() * BW, y = 10 + R() * 40, len = 30 + R() * 30;
                Wrapped(ox => bg.Clouds.FillEllipse(ox, y, len, 4f, C(0x8a8f78)), x);
            }

            bg.Far = new PixelBuffer(BW, horizon);
            Color32 f1 = C(0x3a403c), f2 = C(0x4a524c);
            int px = 0;
            while (px < BW)
            {
                int fw = 24 + (int)(R() * 40), fh = 14 + (int)(R() * 22);
                Color32 col = R() < 0.5f ? f1 : f2;
                bg.Far.FillRect(px, horizon - fh, fw, fh, col);
                // saw-tooth factory roof
                for (int k = 0; k + 8 <= fw; k += 8) bg.Far.FillTriangle(px + k, horizon - fh, px + k + 8, horizon - fh, px + k + 8, horizon - fh - 5, col);
                if (R() < 0.6f)
                {
                    int cx = px + 4 + (int)(R() * (fw - 8)), ch = 18 + (int)(R() * 22);
                    bg.Far.FillRect(cx, horizon - fh - ch, 4, ch, col);
                    bg.Far.FillRect(cx, horizon - fh - ch + 3, 4, 2, C(0xc62828));
                    for (int k = 0; k < 4; k++) bg.Far.FillEllipse(cx + 2 + k * 5, horizon - fh - ch - 4 - k * 4, 3 + k, 2 + k * 0.6f, C(0x9e9e8e));
                }
                if (R() < 0.35f) bg.Far.FillEllipse(px + fw / 2, horizon - fh, 10, 8, f2);
                for (int wy = horizon - fh + 4; wy < horizon - 3; wy += 5)
                    for (int wx = px + 3; wx < px + fw - 3; wx += 5)
                        if (R() < 0.2f) bg.Far.Set(wx, wy, C(0xffd54f));
                px += fw + (int)(R() * 6);
            }

            bg.Near = new PixelBuffer(BW, horizon);
            // chain link fence
            for (int x = 0; x < BW; x += 18) bg.Near.FillRect(x, horizon - 16, 2, 16, C(0x37403a));
            for (int x = 0; x < BW; x++)
            {
                bg.Near.Set(x, horizon - 15, C(0x37403a));
                if (((x / 3) % 2) == 0) bg.Near.Set(x, horizon - 8 - (x % 6 < 3 ? x % 3 : 2 - x % 3), C(0x4f5852));
            }
            return bg;
        }

        // ------------------------------------------------------------------ NEON CITY
        static Background BuildNeon(int w, int horizon)
        {
            var bg = new Background { Name = "NEON CITY", Ground = C(0x120a20) };
            bg.Sky = Gradient(w, horizon, new[] { 0x05010f, 0x1a0638, 0x4a0e5c, 0xb0207a });
            for (int i = 0; i < 60; i++) bg.Sky.Set((int)(R() * w), (int)(R() * horizon * 0.5f), C(0xffffff));
            bg.Sky.FillEllipse(w * 0.8f, 20, 8, 8, C(0xf8bbd0));

            bg.Clouds = new PixelBuffer(BW, horizon);
            for (int i = 0; i < 4; i++)
            {
                float x = R() * BW, y = 30 + R() * 30, len = 40 + R() * 30;
                Wrapped(ox => bg.Clouds.FillEllipse(ox, y, len, 1.5f, C(0x7b1fa2)), x);
            }

            bg.Far = new PixelBuffer(BW, horizon);
            int[] neon = { 0xff2bd6, 0x18ffff, 0xffea00, 0x76ff03 };
            for (int pass = 0; pass < 2; pass++)
            {
                int x = 0;
                while (x < BW)
                {
                    int bw = 12 + (int)(R() * 24), bh = (pass == 0 ? 40 : 18) + (int)(R() * (pass == 0 ? 50 : 30));
                    Color32 col = pass == 0 ? C(0x1c1030) : C(0x0c0618);
                    int top = horizon - bh;
                    bg.Far.FillRect(x, top, bw, bh, col);
                    Color32 n = C(neon[(int)(R() * neon.Length)]);
                    bg.Far.HLine(x, x + bw - 1, top, n);
                    if (R() < 0.4f) bg.Far.FillRect(x + bw / 2, top - 10, 1, 10, n);
                    for (int wy = top + 4; wy < horizon - 3; wy += 4)
                        for (int wx = x + 2; wx < x + bw - 2; wx += 3)
                            if (R() < (pass == 0 ? 0.25f : 0.3f)) bg.Far.Set(wx, wy, R() < 0.5f ? C(0xff80e5) : C(0x84ffff));
                    x += bw + (pass == 0 ? (int)(R() * 8) : 0);
                }
            }

            bg.Near = new PixelBuffer(BW, horizon);
            // glowing horizon grid line
            bg.Near.HLine(0, BW - 1, horizon - 1, C(0xff2bd6));
            for (int x = 0; x < BW; x += 24) bg.Near.FillRect(x, horizon - 4, 1, 4, C(0x18ffff));
            return bg;
        }

        // ------------------------------------------------------------------ KINGDOM
        static Background BuildKingdom(int w, int horizon)
        {
            var bg = new Background { Name = "KINGDOM", Ground = C(0x3a9a3a) };
            bg.Sky = Gradient(w, horizon, new[] { 0x3f8be0, 0x6fb0f0, 0xb8dcfa, 0xeef8ff });
            bg.Sky.FillEllipse(w * 0.15f, 24, 10, 10, C(0xfffde7));

            bg.Clouds = new PixelBuffer(BW, horizon);
            for (int i = 0; i < 8; i++)
                Cloud(bg.Clouds, R() * BW, 12 + R() * 30, 0.7f + R() * 0.7f, C(0xffffff), C(0xd6e8fb));

            bg.Far = new PixelBuffer(BW, horizon);
            Mountains(bg.Far, horizon - 10, 5, 30, C(0x7f9fc4), C(0xf1f5ff), 0.8f);
            HillLine(bg.Far, horizon, 18, 10, 0.02f, C(0x5aa04a));
            // the castle on the hill
            float cx = BW * 0.4f;
            Color32 st = C(0xc9c2b0), sd = C(0x9a927e), roof = C(0x3949ab);
            int baseY = horizon - 24;
            bg.Far.FillRect((int)cx - 40, baseY - 22, 80, 24, st);
            for (int x = (int)cx - 40; x < cx + 40; x += 6) bg.Far.FillRect(x, baseY - 26, 4, 4, st);
            float[] tx = { -44, -16, 14, 40 };
            float[] th = { 40, 54, 48, 36 };
            for (int k = 0; k < tx.Length; k++)
            {
                int x0 = (int)(cx + tx[k]) - 5, top = (int)(baseY - th[k]);
                bg.Far.FillRect(x0, top, 10, (int)th[k] + 2, k % 2 == 0 ? st : sd);
                bg.Far.FillTriangle(x0 - 2, top, x0 + 12, top, x0 + 5, top - 14, roof);
                bg.Far.FillRect(x0 + 5, top - 22, 1, 8, C(0x5d4037));
                bg.Far.FillTriangle(x0 + 6, top - 22, x0 + 6, top - 17, x0 + 12, top - 19, C(0xe53935));
                bg.Far.FillRect(x0 + 4, top + 8, 2, 4, C(0x263238));
            }
            bg.Far.FillRect((int)cx - 6, baseY - 12, 12, 14, C(0x4e342e));

            bg.Near = new PixelBuffer(BW, horizon);
            HillLine(bg.Near, horizon, 8, 5, 0.03f, C(0x2f7d32));
            TreeLine(bg.Near, horizon, 5, C(0x1f5e24), 50);
            return bg;
        }

        // ------------------------------------------------------------------ SPACE
        static Background BuildSpace(int w, int horizon)
        {
            var bg = new Background { Name = "SPACE", Ground = C(0x4a4a58) };
            bg.Sky = Gradient(w, horizon, new[] { 0x000000, 0x05030f, 0x0d0a24, 0x1a1440 });
            for (int i = 0; i < 160; i++)
            {
                int x = (int)(R() * w), y = (int)(R() * horizon);
                bg.Sky.Set(x, y, R() < 0.2f ? C(0xffe0b2) : C(0xffffff));
            }
            // ringed planet
            float px = w * 0.72f, py = 32;
            bg.Sky.FillEllipse(px, py, 18, 18, C(0xd98e4a));
            bg.Sky.FillEllipse(px - 4, py - 4, 12, 10, C(0xf0b070));
            bg.Sky.HLine((int)(px - 18), (int)(px + 18), (int)py + 3, C(0xb36b30));
            bg.Sky.EllipseRing(px, py + 2, 30, 6, 1, C(0xffe0b2), 1f);
            // earth
            bg.Sky.FillEllipse(w * 0.2f, 22, 9, 9, C(0x1e88e5));
            bg.Sky.FillEllipse(w * 0.2f - 3, 20, 4, 3, C(0x43a047));
            bg.Sky.FillEllipse(w * 0.2f + 3, 25, 3, 2, C(0x43a047));

            bg.Clouds = new PixelBuffer(BW, horizon);
            for (int i = 0; i < 3; i++)
            {
                float x = R() * BW, y = 20 + R() * 40;
                Wrapped(ox => bg.Clouds.BlendEllipse(ox, y, 50, 8, C(0x7c4dff), 0.25f), x);
            }

            bg.Far = new PixelBuffer(BW, horizon);
            // jagged lunar mountains
            for (int i = 0; i < 12; i++)
            {
                float x = R() * BW, h = 14 + R() * 36, hw = h * (0.6f + R() * 0.5f);
                Wrapped(ox =>
                {
                    bg.Far.FillTriangle(ox, horizon - h, ox - hw, horizon, ox + hw, horizon, C(0x6e6e80));
                    bg.Far.FillTriangle(ox, horizon - h, ox + hw, horizon, ox + hw * 0.2f, horizon, C(0x55556a));
                }, x);
            }

            bg.Near = new PixelBuffer(BW, horizon);
            HillLine(bg.Near, horizon, 6, 3, 0.03f, C(0x5a5a6c));
            for (int i = 0; i < 10; i++)
            {
                float x = R() * BW, cw = 6 + R() * 10;
                Wrapped(ox => bg.Near.FillEllipse(ox, horizon - 3, cw, 1.5f, C(0x3e3e4e)), x);
            }
            return bg;
        }

        // ------------------------------------------------------------------ MOUNTAINS
        static Background BuildMountains(int w, int horizon)
        {
            var bg = new Background { Name = "MOUNTAINS", Ground = C(0xe8f0f8) };
            bg.Sky = Gradient(w, horizon, new[] { 0x1f5fc0, 0x5a98e0, 0xa8d0f5, 0xe8f5ff });
            bg.Sky.FillEllipse(w * 0.8f, 20, 9, 9, C(0xfffde7));

            bg.Clouds = new PixelBuffer(BW, horizon);
            for (int i = 0; i < 9; i++)
                Cloud(bg.Clouds, R() * BW, 10 + R() * 30, 0.7f + R() * 0.8f, C(0xffffff), C(0xd0e4f7));

            bg.Far = new PixelBuffer(BW, horizon);
            Mountains(bg.Far, horizon, 5, 95, C(0x7a8fb8), C(0xffffff), 1.6f);
            Mountains(bg.Far, horizon, 8, 60, C(0x5a6f98), C(0xf1f5ff), 1.3f);

            bg.Near = new PixelBuffer(BW, horizon);
            HillLine(bg.Near, horizon, 8, 5, 0.03f, C(0xdce8f2));
            TreeLine(bg.Near, horizon, 4, C(0x1d4d32), 90);
            return bg;
        }

        // ------------------------------------------------------------------ helpers
        static void HillLine(PixelBuffer b, int horizon, float baseH, float amp, float freq, Color32 col)
        {
            float ph = R() * 10f;
            for (int x = 0; x < BW; x++)
            {
                // integer-cycle sines keep the strip seamless when wrapped
                float a = x * Mathf.PI * 2f / BW;
                float h = baseH + amp * (Mathf.Sin(a * 3 + ph) * 0.6f + Mathf.Sin(a * 7 + ph * 2) * 0.4f);
                for (int y = horizon - (int)h; y < horizon; y++) b.Set(x, y, col);
            }
        }

        static void TreeLine(PixelBuffer b, int horizon, int baseH, Color32 col, int count)
        {
            for (int i = 0; i < count; i++)
            {
                float x = R() * BW, h = 8 + R() * 16, hw = 3 + R() * 3;
                float by = horizon - baseH;
                Wrapped(ox =>
                {
                    b.FillTriangle(ox, by - h, ox - hw, by + 1, ox + hw, by + 1, col);
                    b.FillRect((int)(ox - hw), (int)by, (int)(hw * 2) + 1, baseH, col);
                }, x);
            }
        }

        static void Mountains(PixelBuffer b, int horizon, int peaks, float maxH, Color32 col, Color32 snow, float snowAmt)
        {
            for (int i = 0; i < peaks; i++)
            {
                float px = (i + R() * 0.6f) * BW / peaks, h = maxH * (0.55f + R() * 0.45f), hw = h * (1.1f + R() * 0.6f);
                float top = horizon - h;
                Wrapped(ox =>
                {
                    b.FillTriangle(ox, top, ox - hw, horizon, ox + hw, horizon, col);
                    b.FillTriangle(ox, top, ox + hw, horizon, ox + hw * 0.25f, horizon, PixelBuffer.Shade(col, 0.82f));
                    float sh = h * 0.22f * snowAmt;
                    float sw = hw * (sh / h);
                    b.FillTriangle(ox, top, ox - sw, top + sh, ox + sw, top + sh, snow);
                    b.FillTriangle(ox - sw, top + sh, ox - sw * 0.3f, top + sh, ox - sw * 0.6f, top + sh + 3, snow);
                    b.FillTriangle(ox + sw * 0.2f, top + sh, ox + sw, top + sh, ox + sw * 0.6f, top + sh + 3, snow);
                }, px);
            }
        }

        // ------------------------------------------------------------------ drawing
        public static void Draw(PixelBuffer dst, Background bg, float cloudOff, float farOff, float nearOff, int horizon)
        {
            int w = dst.W;
            // sky
            for (int y = 0; y < horizon && y < dst.H; y++)
                System.Array.Copy(bg.Sky.Px, y * bg.Sky.W, dst.Px, y * w, Mathf.Min(w, bg.Sky.W));
            // ground fill
            for (int y = horizon; y < dst.H; y++) dst.HLine(0, w - 1, y, bg.Ground);
            Layer(dst, bg.Clouds, cloudOff, horizon);
            Layer(dst, bg.Far, farOff, horizon);
            Layer(dst, bg.Near, nearOff, horizon);
        }

        static void Layer(PixelBuffer dst, PixelBuffer layer, float off, int horizon)
        {
            int ox = (int)(off * BW) % BW;
            if (ox < 0) ox += BW;
            int top = horizon - layer.H;
            for (int y = 0; y < layer.H; y++)
            {
                int dy = top + y;
                if ((uint)dy >= (uint)dst.H) continue;
                int srow = y * layer.W, drow = dy * dst.W;
                for (int x = 0; x < dst.W; x++)
                {
                    int sx = x + ox;
                    if (sx >= BW) sx -= BW;
                    Color32 c = layer.Px[srow + sx];
                    if (c.a > 127) dst.Px[drow + x] = c;
                }
            }
        }
    }
}
