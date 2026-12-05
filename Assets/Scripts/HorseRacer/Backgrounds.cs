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
            return new[] { BuildCity(w, horizon), BuildForest(w, horizon), BuildCoast(w, horizon) };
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
            var bg = new Background { Name = "SUNNY COAST", Ground = C(0x1e6fb5) };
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
