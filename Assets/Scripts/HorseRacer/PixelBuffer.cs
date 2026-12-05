using UnityEngine;

namespace HorseRacer
{
    /// <summary>
    /// A simple CPU-side pixel buffer (top-down rows) with drawing primitives.
    /// Used both for the main frame buffer and for procedurally generated sprites.
    /// </summary>
    public class PixelBuffer
    {
        public readonly int W, H;
        public readonly Color32[] Px;

        public PixelBuffer(int w, int h)
        {
            W = w; H = h;
            Px = new Color32[w * h];
        }

        public static Color32 C(int hex, byte a = 255)
        {
            return new Color32((byte)((hex >> 16) & 0xFF), (byte)((hex >> 8) & 0xFF), (byte)(hex & 0xFF), a);
        }

        public static Color32 Lerp(Color32 a, Color32 b, float t)
        {
            if (t <= 0f) return a;
            if (t >= 1f) return b;
            return new Color32(
                (byte)(a.r + (b.r - a.r) * t),
                (byte)(a.g + (b.g - a.g) * t),
                (byte)(a.b + (b.b - a.b) * t),
                (byte)(a.a + (b.a - a.a) * t));
        }

        public static Color32 Shade(Color32 c, float f)
        {
            return new Color32(
                (byte)Mathf.Clamp(c.r * f, 0, 255),
                (byte)Mathf.Clamp(c.g * f, 0, 255),
                (byte)Mathf.Clamp(c.b * f, 0, 255), c.a);
        }

        public void Clear(Color32 c)
        {
            for (int i = 0; i < Px.Length; i++) Px[i] = c;
        }

        public void Set(int x, int y, Color32 c)
        {
            if ((uint)x >= (uint)W || (uint)y >= (uint)H) return;
            Px[y * W + x] = c;
        }

        public Color32 Get(int x, int y)
        {
            if ((uint)x >= (uint)W || (uint)y >= (uint)H) return new Color32(0, 0, 0, 0);
            return Px[y * W + x];
        }

        /// <summary>Alpha blend a colour onto the buffer. alpha 0..1</summary>
        public void Blend(int x, int y, Color32 c, float alpha)
        {
            if ((uint)x >= (uint)W || (uint)y >= (uint)H) return;
            int i = y * W + x;
            Color32 d = Px[i];
            if (d.a == 0) { c.a = (byte)(alpha * 255); Px[i] = c; return; }
            Px[i] = new Color32(
                (byte)(d.r + (c.r - d.r) * alpha),
                (byte)(d.g + (c.g - d.g) * alpha),
                (byte)(d.b + (c.b - d.b) * alpha), d.a);
        }

        public void HLine(int x0, int x1, int y, Color32 c)
        {
            if ((uint)y >= (uint)H) return;
            if (x0 > x1) { int t = x0; x0 = x1; x1 = t; }
            if (x0 < 0) x0 = 0;
            if (x1 > W - 1) x1 = W - 1;
            int row = y * W;
            for (int x = x0; x <= x1; x++) Px[row + x] = c;
        }

        public void HLineBlend(int x0, int x1, int y, Color32 c, float a)
        {
            if ((uint)y >= (uint)H) return;
            if (x0 > x1) { int t = x0; x0 = x1; x1 = t; }
            if (x0 < 0) x0 = 0;
            if (x1 > W - 1) x1 = W - 1;
            for (int x = x0; x <= x1; x++) Blend(x, y, c, a);
        }

        public void FillRect(int x, int y, int w, int h, Color32 c)
        {
            for (int j = y; j < y + h; j++) HLine(x, x + w - 1, j, c);
        }

        public void BlendRect(int x, int y, int w, int h, Color32 c, float a)
        {
            for (int j = y; j < y + h; j++) HLineBlend(x, x + w - 1, j, c, a);
        }

        public void RectOutline(int x, int y, int w, int h, Color32 c)
        {
            HLine(x, x + w - 1, y, c);
            HLine(x, x + w - 1, y + h - 1, c);
            for (int j = y; j < y + h; j++) { Set(x, j, c); Set(x + w - 1, j, c); }
        }

        public void FillEllipse(float cx, float cy, float rx, float ry, Color32 c)
        {
            if (rx <= 0 || ry <= 0) return;
            int y0 = Mathf.FloorToInt(cy - ry), y1 = Mathf.CeilToInt(cy + ry);
            for (int y = y0; y <= y1; y++)
            {
                float dy = (y + 0.5f - cy) / ry;
                float k = 1f - dy * dy;
                if (k < 0) continue;
                float hw = rx * Mathf.Sqrt(k);
                int xa = Mathf.RoundToInt(cx - hw), xb = Mathf.RoundToInt(cx + hw) - 1;
                if (xb >= xa) HLine(xa, xb, y, c);
            }
        }

        public void BlendEllipse(float cx, float cy, float rx, float ry, Color32 c, float a)
        {
            if (rx <= 0 || ry <= 0 || a <= 0) return;
            int y0 = Mathf.FloorToInt(cy - ry), y1 = Mathf.CeilToInt(cy + ry);
            for (int y = y0; y <= y1; y++)
            {
                float dy = (y + 0.5f - cy) / ry;
                float k = 1f - dy * dy;
                if (k < 0) continue;
                float hw = rx * Mathf.Sqrt(k);
                int xa = Mathf.RoundToInt(cx - hw), xb = Mathf.RoundToInt(cx + hw) - 1;
                if (xb >= xa) HLineBlend(xa, xb, y, c, a);
            }
        }

        public void EllipseRing(float cx, float cy, float rx, float ry, float thickness, Color32 c, float a)
        {
            int steps = Mathf.Max(16, (int)((rx + ry) * 3));
            for (int i = 0; i < steps; i++)
            {
                float ang = i * Mathf.PI * 2f / steps;
                float px = cx + Mathf.Cos(ang) * rx, py = cy + Mathf.Sin(ang) * ry;
                if (thickness <= 1.2f) Blend(Mathf.RoundToInt(px), Mathf.RoundToInt(py), c, a);
                else BlendEllipse(px, py, thickness * 0.5f, thickness * 0.5f, c, a);
            }
        }

        public void Line(float x0, float y0, float x1, float y1, Color32 c)
        {
            float dx = x1 - x0, dy = y1 - y0;
            int steps = Mathf.Max(1, Mathf.CeilToInt(Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy))));
            for (int i = 0; i <= steps; i++)
            {
                float t = (float)i / steps;
                Set(Mathf.RoundToInt(x0 + dx * t), Mathf.RoundToInt(y0 + dy * t), c);
            }
        }

        /// <summary>Thick line made of stamped discs.</summary>
        public void ThickLine(float x0, float y0, float x1, float y1, float width, Color32 c)
        {
            if (width <= 1.1f) { Line(x0, y0, x1, y1, c); return; }
            float dx = x1 - x0, dy = y1 - y0;
            int steps = Mathf.Max(1, Mathf.CeilToInt(Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy))));
            float r = width * 0.5f;
            for (int i = 0; i <= steps; i++)
            {
                float t = (float)i / steps;
                FillEllipse(x0 + dx * t, y0 + dy * t, r, r, c);
            }
        }

        public void ThickLineBlend(float x0, float y0, float x1, float y1, float width, Color32 c, float a)
        {
            // Stamp along the line but only blend each pixel once by drawing a polygon-ish approximation.
            float dx = x1 - x0, dy = y1 - y0;
            float len = Mathf.Sqrt(dx * dx + dy * dy);
            if (len < 0.001f) { BlendEllipse(x0, y0, width * 0.5f, width * 0.5f, c, a); return; }
            float nx = -dy / len * width * 0.5f, ny = dx / len * width * 0.5f;
            FillQuadBlend(x0 + nx, y0 + ny, x1 + nx, y1 + ny, x1 - nx, y1 - ny, x0 - nx, y0 - ny, c, a);
        }

        public void FillTriangle(float ax, float ay, float bx, float by, float cx, float cy, Color32 col)
        {
            FillPolyInternal(new float[] { ax, bx, cx }, new float[] { ay, by, cy }, col, 1f, false);
        }

        public void FillQuad(float ax, float ay, float bx, float by, float cx, float cy, float dx, float dy, Color32 col)
        {
            FillPolyInternal(new float[] { ax, bx, cx, dx }, new float[] { ay, by, cy, dy }, col, 1f, false);
        }

        public void FillQuadBlend(float ax, float ay, float bx, float by, float cx, float cy, float dx, float dy, Color32 col, float a)
        {
            FillPolyInternal(new float[] { ax, bx, cx, dx }, new float[] { ay, by, cy, dy }, col, a, true);
        }

        void FillPolyInternal(float[] xs, float[] ys, Color32 col, float a, bool blend)
        {
            int n = xs.Length;
            float minY = ys[0], maxY = ys[0];
            for (int i = 1; i < n; i++) { minY = Mathf.Min(minY, ys[i]); maxY = Mathf.Max(maxY, ys[i]); }
            int y0 = Mathf.Max(0, Mathf.FloorToInt(minY)), y1 = Mathf.Min(H - 1, Mathf.CeilToInt(maxY));
            for (int y = y0; y <= y1; y++)
            {
                float sy = y + 0.5f;
                float xl = float.MaxValue, xr = float.MinValue;
                for (int i = 0; i < n; i++)
                {
                    int j = (i + 1) % n;
                    float ya = ys[i], yb = ys[j];
                    if ((sy >= ya && sy < yb) || (sy >= yb && sy < ya))
                    {
                        float t = (sy - ya) / (yb - ya);
                        float x = xs[i] + (xs[j] - xs[i]) * t;
                        if (x < xl) xl = x;
                        if (x > xr) xr = x;
                    }
                }
                if (xl > xr) continue;
                int xa = Mathf.RoundToInt(xl), xb = Mathf.RoundToInt(xr) - 1;
                if (xb < xa) continue;
                if (blend) HLineBlend(xa, xb, y, col, a); else HLine(xa, xb, y, col);
            }
        }

        /// <summary>
        /// Draws a sprite scaled (nearest neighbour). Rows at or below clipY are not drawn
        /// (used for hills hiding sprites). fog: 0 = none, 1 = fully fog coloured.
        /// </summary>
        public void DrawSprite(PixelBuffer s, float dx, float dy, float dw, float dh, float clipY, float fog, Color32 fogColor, bool flip = false, float alpha = 1f)
        {
            if (dw < 0.5f || dh < 0.5f) return;
            int x0 = Mathf.FloorToInt(dx), y0 = Mathf.FloorToInt(dy);
            int x1 = Mathf.CeilToInt(dx + dw), y1 = Mathf.CeilToInt(dy + dh);
            int yEnd = Mathf.Min(y1, Mathf.Min(H, Mathf.CeilToInt(clipY)));
            int xs = Mathf.Max(0, x0), xe = Mathf.Min(W, x1);
            if (xs >= xe) return;
            float invW = s.W / dw, invH = s.H / dh;
            for (int y = Mathf.Max(0, y0); y < yEnd; y++)
            {
                int sy = (int)((y + 0.5f - dy) * invH);
                if (sy < 0 || sy >= s.H) continue;
                int srow = sy * s.W;
                int drow = y * W;
                for (int x = xs; x < xe; x++)
                {
                    int sx = (int)((x + 0.5f - dx) * invW);
                    if (sx < 0 || sx >= s.W) continue;
                    if (flip) sx = s.W - 1 - sx;
                    Color32 c = s.Px[srow + sx];
                    if (c.a < 128) continue;
                    if (fog > 0.01f) c = Lerp(c, fogColor, fog);
                    if (alpha >= 0.999f) { c.a = 255; Px[drow + x] = c; }
                    else Blend(x, y, c, alpha);
                }
            }
        }

        /// <summary>Copy another buffer 1:1 with alpha test.</summary>
        public void Blit(PixelBuffer s, int dx, int dy)
        {
            DrawSprite(s, dx, dy, s.W, s.H, H, 0, new Color32(0, 0, 0, 0));
        }

        // ---------------- Text ----------------
        public int TextWidth(string text, int scale)
        {
            return PixelFont.Width(text) * scale;
        }

        public void Text(string text, int x, int y, int scale, Color32 c)
        {
            PixelFont.Draw(this, text, x, y, scale, c);
        }

        public void TextShadow(string text, int x, int y, int scale, Color32 c, Color32 shadow)
        {
            PixelFont.Draw(this, text, x + scale, y + scale, scale, shadow);
            PixelFont.Draw(this, text, x, y, scale, c);
        }

        public void TextOutline(string text, int x, int y, int scale, Color32 c, Color32 outline)
        {
            for (int oy = -1; oy <= 1; oy++)
                for (int ox = -1; ox <= 1; ox++)
                    if (ox != 0 || oy != 0) PixelFont.Draw(this, text, x + ox, y + oy, scale, outline);
            PixelFont.Draw(this, text, x + scale, y + scale + 1, scale, outline);
            PixelFont.Draw(this, text, x, y, scale, c);
        }

        public void TextCentered(string text, int cx, int y, int scale, Color32 c, Color32 outline)
        {
            int w = TextWidth(text, scale);
            TextOutline(text, cx - w / 2, y, scale, c, outline);
        }
    }

    /// <summary>The main frame buffer that is uploaded into a texture every frame.</summary>
    public class PixelCanvas : PixelBuffer
    {
        public readonly Texture2D Tex;
        readonly Color32[] upload;

        public PixelCanvas(int w, int h) : base(w, h)
        {
            upload = new Color32[w * h];
            Tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Tex.filterMode = FilterMode.Point;
            Tex.wrapMode = TextureWrapMode.Clamp;
        }

        public void Upload()
        {
            // Our rows are top-down, textures are bottom-up.
            for (int y = 0; y < H; y++)
                System.Array.Copy(Px, y * W, upload, (H - 1 - y) * W, W);
            Tex.SetPixels32(upload);
            Tex.Apply(false);
        }
    }
}
