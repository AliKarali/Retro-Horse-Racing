using UnityEngine;

namespace HorseRacer
{
    /// <summary>Everything needed to draw the player horse this frame.</summary>
    public struct HorsePose
    {
        public float LegPhase;   // radians, legs rotate like wheels
        public float SpeedPct;   // 0..1
        public float Steer;      // -1..1
        public bool Braking;
        public float Time;
        public float Soot;       // 0..1 blackened after an explosion
        public float Alpha;      // 0..1 for blinking / fade
    }

    /// <summary>
    /// Procedurally draws the horse "car": viewed from behind with legs that spin like wheels,
    /// brake lights on the rump and a chrome exhaust pipe under the tail.
    /// </summary>
    public static class HorseDrawer
    {
        static Color32 C(int hex) { return PixelBuffer.C(hex); }

        static readonly Color32 Coat = PixelBuffer.C(0x9c5a2c);
        static readonly Color32 CoatLight = PixelBuffer.C(0xc27a3e);
        static readonly Color32 CoatDark = PixelBuffer.C(0x6e3b1a);
        static readonly Color32 Mane = PixelBuffer.C(0x2b1a10);
        static readonly Color32 Hoof = PixelBuffer.C(0x262626);
        static readonly Color32 Outline = PixelBuffer.C(0x1e0f06);

        static Color32 Tint(Color32 c, float soot)
        {
            return PixelBuffer.Lerp(c, C(0x1a1a1a), soot * 0.85f);
        }

        /// <summary>Returns exhaust pipe position (for smoke particles).</summary>
        public static Vector2 DrawRear(PixelBuffer b, float cx, float by, float s, HorsePose p)
        {
            float a = Mathf.Clamp01(p.Alpha);
            Vector2 exhaust = new Vector2(cx + 9 * s, by - 17 * s);
            if (a <= 0.01f) return exhaust;

            Color32 coat = Tint(Coat, p.Soot), coatL = Tint(CoatLight, p.Soot), coatD = Tint(CoatDark, p.Soot);
            Color32 mane = Tint(Mane, p.Soot * 0.5f), outline = Outline;

            float steer = p.Steer;
            float lean = steer * 3f * s;
            float bob = Mathf.Abs(Mathf.Sin(p.LegPhase)) * 1.5f * s * p.SpeedPct;
            float bodyY = by - 34 * s - bob;

            // ---- far (front) legs: smaller, visible between the hind legs
            DrawLegWheel(b, cx - 7 * s + lean * 0.5f, by - 25 * s - bob, 14 * s, p.LegPhase + Mathf.PI * 0.5f, 3.5f * s, coatD, p, a, true);
            DrawLegWheel(b, cx + 7 * s + lean * 0.5f, by - 25 * s - bob, 14 * s, p.LegPhase + Mathf.PI * 1.5f, 3.5f * s, coatD, p, a, true);

            // ---- hind legs sit at the sides like rear wheels; the half pointing up is hidden behind the body
            float hipY = by - 19 * s - bob;
            float hipL = cx - 17 * s, hipR = cx + 17 * s;
            float phL = p.LegPhase, phR = p.LegPhase + Mathf.PI;
            const float hindLen = 18f, hindW = 5.5f;
            if (Mathf.Cos(phL) < 0) DrawLegWheel(b, hipL, hipY, hindLen * s, phL, hindW * s, coat, p, a, false);
            if (Mathf.Cos(phR) < 0) DrawLegWheel(b, hipR, hipY, hindLen * s, phR, hindW * s, coat, p, a, false);

            // ---- neck & head (seen from behind, above the body)
            float hx = cx + steer * 6f * s;
            Ell(b, hx + 1 * s, bodyY - 14 * s, 7.5f * s, 10 * s, outline, a);
            Ell(b, hx, bodyY - 14 * s, 6.5f * s, 9 * s, coat, a);
            Ell(b, hx + steer * 2 * s, bodyY - 24 * s, 7 * s, 6.5f * s, outline, a);
            Ell(b, hx + steer * 2 * s, bodyY - 24 * s, 6 * s, 5.5f * s, coatL, a);
            // ears
            Tri(b, hx - 5 * s, bodyY - 33 * s, hx - 6 * s, bodyY - 26 * s, hx - 2 * s, bodyY - 27 * s, coatD, a);
            Tri(b, hx + 5 * s, bodyY - 33 * s, hx + 6 * s, bodyY - 26 * s, hx + 2 * s, bodyY - 27 * s, coatD, a);
            // mane down the neck
            for (int i = 0; i < 6; i++)
            {
                float t = i / 5f;
                float wob = Mathf.Sin(p.Time * 18f + i) * p.SpeedPct * 1.5f * s;
                Ell(b, hx + wob + steer * 2 * s * (1 - t), bodyY - 28 * s + t * 18 * s, 2.2f * s, 2.6f * s, mane, a);
            }

            // ---- body / rump (heart-shaped rear)
            Ell(b, cx, bodyY, 18 * s, 13 * s, outline, a);
            Ell(b, cx - 8 * s, bodyY + 4 * s, 11 * s, 13 * s, outline, a);
            Ell(b, cx + 8 * s, bodyY + 4 * s, 11 * s, 13 * s, outline, a);
            Ell(b, cx, bodyY, 17 * s, 12 * s, coat, a);
            Ell(b, cx - 8 * s, bodyY + 4 * s, 10 * s, 12 * s, coat, a);
            Ell(b, cx + 8 * s, bodyY + 4 * s, 10 * s, 12 * s, coat, a);
            Ell(b, cx - 10 * s, bodyY - 1 * s, 5 * s, 5 * s, coatL, a);
            Ell(b, cx + 6 * s, bodyY - 1 * s, 4 * s, 4 * s, coatL, a);
            Ell(b, cx, bodyY + 10 * s, 2.5f * s, 6 * s, coatD, a);

            // ---- racing saddle blanket with number
            Ell(b, cx, bodyY - 10 * s, 13 * s, 4.5f * s, Tint(C(0xd32f2f), p.Soot), a);
            Ell(b, cx, bodyY - 11 * s, 11 * s, 2.5f * s, Tint(C(0xffffff), p.Soot), a);
            if (s >= 0.9f && a > 0.5f) PixelFont.Draw(b, "7", (int)(cx - 2), (int)(bodyY - 14 * s), 1, Tint(C(0x1a237e), p.Soot));

            // ---- brake lights (it IS a car, after all)
            Color32 lightOff = Tint(C(0x8b1a1a), p.Soot), lightOn = C(0xff3b3b);
            Color32 lc = p.Braking ? lightOn : lightOff;
            Ell(b, cx - 13 * s, bodyY + 1 * s, 3 * s, 2 * s, lc, a);
            Ell(b, cx + 13 * s, bodyY + 1 * s, 3 * s, 2 * s, lc, a);
            if (p.Braking)
            {
                b.BlendEllipse(cx - 13 * s, bodyY + 1 * s, 7 * s, 5 * s, lightOn, 0.35f * a);
                b.BlendEllipse(cx + 13 * s, bodyY + 1 * s, 7 * s, 5 * s, lightOn, 0.35f * a);
            }

            // ---- tail swishing
            float sw = Mathf.Sin(p.Time * 7f) * 3f * s - steer * 5f * s;
            Vector2 t0 = new Vector2(cx, bodyY - 4 * s);
            Vector2 t1 = new Vector2(cx + sw * 0.5f, bodyY + 6 * s);
            Vector2 t2 = new Vector2(cx + sw, bodyY + 16 * s + p.SpeedPct * -4 * s);
            Thick(b, t0, t1, 4.5f * s, mane, a);
            Thick(b, t1, t2, 3.5f * s, mane, a);
            Thick(b, t1 + new Vector2(-1.5f * s, 0), t2 + new Vector2(-2 * s, 1 * s), 2f * s, Tint(C(0x4a2e1c), p.Soot), a);

            // ---- exhaust pipe
            exhaust = new Vector2(cx + 9 * s, by - 17 * s - bob);
            Ell(b, exhaust.x, exhaust.y, 3 * s, 2.2f * s, C(0x9e9e9e), a);
            Ell(b, exhaust.x, exhaust.y, 1.8f * s, 1.2f * s, C(0x212121), a);

            // ---- hind legs pointing down are in front of the body
            if (Mathf.Cos(phL) >= 0) DrawLegWheel(b, hipL, hipY, hindLen * s, phL, hindW * s, coat, p, a, false);
            if (Mathf.Cos(phR) >= 0) DrawLegWheel(b, hipR, hipY, hindLen * s, phR, hindW * s, coat, p, a, false);

            return exhaust;
        }

        /// <summary>
        /// A leg rotating around its hip like a wheel spoke. Seen slightly from the side, so the hoof
        /// traces an ellipse. At speed, a translucent "wheel blur" ring and ghost legs appear.
        /// </summary>
        static void DrawLegWheel(PixelBuffer b, float px, float py, float len, float phase, float width, Color32 col, HorsePose p, float a, bool far)
        {
            float rx = len * 0.38f, ry = len * 0.95f;
            if (p.SpeedPct > 0.35f)
            {
                float blur = Mathf.InverseLerp(0.35f, 1f, p.SpeedPct);
                b.EllipseRing(px, py, rx, ry, Mathf.Max(1f, width * 0.6f), C(0x3a2a20), 0.35f * blur * a);
                for (int g = 1; g <= 2; g++)
                {
                    float gp = phase - g * 0.45f;
                    Vector2 gh = new Vector2(px + Mathf.Sin(gp) * rx, py + Mathf.Cos(gp) * ry);
                    b.ThickLineBlend(px, py, gh.x, gh.y, width * 0.8f, col, 0.28f * blur * a / g);
                }
            }
            Vector2 hoof = new Vector2(px + Mathf.Sin(phase) * rx, py + Mathf.Cos(phase) * ry);
            Thick(b, new Vector2(px, py), hoof, width + 1.5f, Outline, a);
            Thick(b, new Vector2(px, py), hoof, width, col, a);
            Ell(b, hoof.x, hoof.y, width * 0.75f, width * 0.6f, Hoof, a);
            // hub cap at the hip: it's a wheel!
            if (!far)
            {
                Ell(b, px, py, width * 0.8f, width * 0.8f, C(0xbdbdbd), a);
                Ell(b, px, py, width * 0.35f, width * 0.35f, C(0x616161), a);
            }
        }

        // -------- side view (title screen) : legs are literal wheels
        public static void DrawSide(PixelBuffer b, float cx, float by, float s, float legPhase, float time)
        {
            Color32 coat = Coat, coatL = CoatLight, coatD = CoatDark, mane = Mane;
            float bob = Mathf.Abs(Mathf.Sin(legPhase)) * 1.5f * s;
            float bodyY = by - 34 * s - bob;
            Vector2 hindHub = new Vector2(cx - 20 * s, by - 18 * s);
            Vector2 frontHub = new Vector2(cx + 20 * s, by - 18 * s);
            float L = 17 * s;

            // far legs
            SideWheel(b, hindHub + new Vector2(3 * s, -2 * s), L, legPhase + 0.8f, coatD, s);
            SideWheel(b, frontHub + new Vector2(3 * s, -2 * s), L, legPhase + 0.8f, coatD, s);

            // tail
            float tw = Mathf.Sin(time * 9f) * 3 * s;
            b.ThickLine(cx - 30 * s, bodyY - 4 * s, cx - 44 * s, bodyY + 4 * s + tw, 5 * s, Outline);
            b.ThickLine(cx - 30 * s, bodyY - 4 * s, cx - 44 * s, bodyY + 4 * s + tw, 3.5f * s, mane);
            b.ThickLine(cx - 44 * s, bodyY + 4 * s + tw, cx - 50 * s, bodyY + 14 * s + tw, 3 * s, mane);

            // body
            b.FillEllipse(cx, bodyY, 32 * s, 15 * s, Outline);
            b.FillEllipse(cx, bodyY, 31 * s, 14 * s, coat);
            b.FillEllipse(cx - 4 * s, bodyY - 5 * s, 22 * s, 6 * s, coatL);
            // neck + head
            b.ThickLine(cx + 22 * s, bodyY - 4 * s, cx + 34 * s, bodyY - 26 * s, 13 * s, Outline);
            b.ThickLine(cx + 22 * s, bodyY - 4 * s, cx + 34 * s, bodyY - 26 * s, 11 * s, coat);
            b.FillEllipse(cx + 42 * s, bodyY - 26 * s, 13 * s, 7 * s, Outline);
            b.FillEllipse(cx + 42 * s, bodyY - 26 * s, 12 * s, 6 * s, coatL);
            b.FillEllipse(cx + 52 * s, bodyY - 24 * s, 4 * s, 4 * s, coatD);
            b.Set((int)(cx + 54 * s), (int)(bodyY - 25 * s), Outline);
            b.FillEllipse(cx + 40 * s, bodyY - 29 * s, 2 * s, 2 * s, C(0xffffff));
            b.FillEllipse(cx + 40.5f * s, bodyY - 29 * s, 1 * s, 1.2f * s, C(0x000000));
            b.FillTriangle(cx + 33 * s, bodyY - 32 * s, cx + 36 * s, bodyY - 42 * s, cx + 38 * s, bodyY - 31 * s, coatD);
            // mane
            for (int i = 0; i < 7; i++)
            {
                float t = i / 6f;
                float wob = Mathf.Sin(time * 14f + i) * 1.5f * s;
                b.FillEllipse(cx + Mathf.Lerp(34, 20, t) * s - 3 * s, bodyY + Mathf.Lerp(-30, -8, t) * s + wob, 3 * s, 3 * s, mane);
            }
            // saddle blanket
            b.FillQuad(cx - 8 * s, bodyY - 14 * s, cx + 12 * s, bodyY - 14 * s, cx + 10 * s, bodyY + 2 * s, cx - 6 * s, bodyY + 2 * s, C(0xd32f2f));
            b.FillRect((int)(cx - 7 * s), (int)(bodyY - 14 * s), (int)(18 * s), (int)(2 * s), C(0xffffff));
            PixelFont.Draw(b, "7", (int)(cx - 1 * s), (int)(bodyY - 9 * s), Mathf.Max(1, (int)(s)), C(0xffffff));
            // tail-light & headlight
            b.FillEllipse(cx - 30 * s, bodyY + 2 * s, 2.5f * s, 2 * s, C(0xff3b3b));
            b.FillEllipse(cx + 54 * s, bodyY - 21 * s, 2 * s, 1.5f * s, C(0xfff59d));
            // exhaust pipe
            b.FillRect((int)(cx - 36 * s), (int)(bodyY + 9 * s), (int)(8 * s), (int)(3 * s), C(0x9e9e9e));

            // near legs (the wheels)
            SideWheel(b, hindHub, L, legPhase, coat, s);
            SideWheel(b, frontHub, L, legPhase, coat, s);
        }

        static void SideWheel(PixelBuffer b, Vector2 hub, float L, float phase, Color32 col, float s)
        {
            // blur ring
            b.EllipseRing(hub.x, hub.y, L, L, 2 * s, C(0x3a2a20), 0.35f);
            for (int k = 0; k < 4; k++)
            {
                float a = phase + k * Mathf.PI * 0.5f;
                Vector2 tip = hub + new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * L;
                b.ThickLine(hub.x, hub.y, tip.x, tip.y, 5 * s, Outline);
                b.ThickLine(hub.x, hub.y, tip.x, tip.y, 3.5f * s, col);
                b.FillEllipse(tip.x, tip.y, 3 * s, 3 * s, Hoof);
            }
            b.FillEllipse(hub.x, hub.y, 5 * s, 5 * s, C(0xbdbdbd));
            b.FillEllipse(hub.x, hub.y, 2.2f * s, 2.2f * s, C(0x616161));
        }

        // -------- alpha-aware primitive wrappers
        static void Ell(PixelBuffer b, float x, float y, float rx, float ry, Color32 c, float a)
        {
            if (a >= 0.99f) b.FillEllipse(x, y, rx, ry, c); else b.BlendEllipse(x, y, rx, ry, c, a);
        }

        static void Tri(PixelBuffer b, float ax, float ay, float bx, float by, float cx, float cy, Color32 c, float a)
        {
            if (a >= 0.99f) b.FillTriangle(ax, ay, bx, by, cx, cy, c);
            else b.FillQuadBlend(ax, ay, bx, by, cx, cy, cx, cy, c, a);
        }

        static void Thick(PixelBuffer b, Vector2 p0, Vector2 p1, float w, Color32 c, float a)
        {
            if (a >= 0.99f) b.ThickLine(p0.x, p0.y, p1.x, p1.y, w, c);
            else b.ThickLineBlend(p0.x, p0.y, p1.x, p1.y, w, c, a);
        }
    }
}
