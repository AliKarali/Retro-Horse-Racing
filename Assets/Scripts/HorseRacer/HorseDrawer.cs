using UnityEngine;

namespace HorseRacer
{
    /// <summary>Everything needed to draw a horse this frame.</summary>
    public struct HorsePose
    {
        public float LegPhase;   // radians, legs rotate like wheels
        public float SpeedPct;   // 0..1
        public float Steer;      // -1..1
        public bool Braking;
        public float Time;
        public float Soot;       // 0..1 blackened after an explosion
        public float Alpha;      // 0..1 for blinking / fade
        public float Ship;       // alien: 0 = horse, 1 = saucer
        public bool Boosting;    // nitro flames
        public bool Charging;    // mustang mid-scream
        public int Armor;        // armored: plates left
    }

    /// <summary>
    /// Procedurally draws the horse "cars": viewed from behind with legs that spin like wheels,
    /// brake lights on the rump and a chrome exhaust pipe under the tail. Each horse type adds its own bits.
    /// </summary>
    public static class HorseDrawer
    {
        static Color32 C(int hex) { return PixelBuffer.C(hex); }

        static readonly Color32 Hoof = PixelBuffer.C(0x262626);
        static readonly Color32 Outline = PixelBuffer.C(0x1e0f06);

        static Color32 Tint(Color32 c, float soot)
        {
            return PixelBuffer.Lerp(c, C(0x1a1a1a), soot * 0.85f);
        }

        /// <summary>Returns exhaust pipe position (for smoke particles).</summary>
        public static Vector2 DrawRear(PixelBuffer b, float cx, float by, float s, HorsePose p, HorseDef h)
        {
            if (h.Look == Look.Tank) return DrawTankRear(b, cx, by, s, p);
            if (h.Look == Look.Alien && p.Ship > 0.5f) return DrawSaucer(b, cx, by - 8 * s, s, p, false);

            float a = Mathf.Clamp01(p.Alpha);
            Vector2 exhaust = new Vector2(cx + 9 * s, by - 17 * s);
            if (a <= 0.01f) return exhaust;

            Color32 coat = Tint(h.Coat, p.Soot), coatL = Tint(h.CoatLight, p.Soot), coatD = Tint(h.CoatDark, p.Soot);
            Color32 mane = Tint(h.Mane, p.Soot * 0.5f), outline = Outline;
            bool mustang = h.Look == Look.Mustang;
            bool zombie = h.Look == Look.Zombie;

            float steer = p.Steer;
            float lean = steer * 3f * s;
            float bob = Mathf.Abs(Mathf.Sin(p.LegPhase)) * 1.5f * s * p.SpeedPct;
            float bodyY = by - 34 * s - bob;

            // ---- far (front) legs: smaller, visible between the hind legs (mustang: big and strong)
            float frontLen = mustang ? 17f : 14f, frontW = mustang ? 5.5f : 3.5f;
            DrawLegWheel(b, cx - 7 * s + lean * 0.5f, by - 25 * s - bob, frontLen * s, p.LegPhase + Mathf.PI * 0.5f, frontW * s, coatD, p, a, true);
            DrawLegWheel(b, cx + 7 * s + lean * 0.5f, by - 25 * s - bob, frontLen * s, p.LegPhase + Mathf.PI * 1.5f, frontW * s, coatD, p, a, true);

            // ---- hind legs sit at the sides like rear wheels; the half pointing up is hidden behind the body
            float hipY = by - 19 * s - bob;
            float hipL = cx - 17 * s, hipR = cx + 17 * s;
            float phL = p.LegPhase, phR = p.LegPhase + Mathf.PI;
            float hindLen = mustang ? 11f : 18f, hindW = mustang ? 4f : 5.5f;
            if (mustang) { hipY = by - 14 * s - bob; hipL = cx - 14 * s; hipR = cx + 14 * s; }
            Color32 hindCol = coat;
            if (Mathf.Cos(phL) < 0) DrawLegWheel(b, hipL, hipY, hindLen * s, phL, hindW * s, hindCol, p, a, false);
            if (Mathf.Cos(phR) < 0) DrawLegWheel(b, hipR, hipY, hindLen * s, phR, hindW * s, hindCol, p, a, false);

            // ---- neck & head (seen from behind, above the body)
            float hx = cx + steer * 6f * s;
            float ns = mustang ? 1.35f : 1f; // mustang: massive neck and shoulders
            if (mustang)
            {
                Ell(b, cx, bodyY - 8 * s, 22 * s, 10 * s, outline, a);
                Ell(b, cx, bodyY - 8 * s, 21 * s, 9 * s, coatL, a);
            }
            Ell(b, hx + 1 * s, bodyY - 14 * s, 7.5f * s * ns, 10 * s, outline, a);
            Ell(b, hx, bodyY - 14 * s, 6.5f * s * ns, 9 * s, coat, a);
            Ell(b, hx + steer * 2 * s, bodyY - 24 * s, 7 * s, 6.5f * s, outline, a);
            Ell(b, hx + steer * 2 * s, bodyY - 24 * s, 6 * s, 5.5f * s, coatL, a);
            // ears
            Tri(b, hx - 5 * s, bodyY - 33 * s, hx - 6 * s, bodyY - 26 * s, hx - 2 * s, bodyY - 27 * s, coatD, a);
            Tri(b, hx + 5 * s, bodyY - 33 * s, hx + 6 * s, bodyY - 26 * s, hx + 2 * s, bodyY - 27 * s, coatD, a);
            // mane down the neck (the zombie's is falling out)
            for (int i = 0; i < 6; i++)
            {
                if (zombie && (i == 1 || i == 4)) continue;
                float t = i / 5f;
                float wob = Mathf.Sin(p.Time * 18f + i) * p.SpeedPct * 1.5f * s;
                Ell(b, hx + wob + steer * 2 * s * (1 - t), bodyY - 28 * s + t * 18 * s, 2.2f * s, 2.6f * s, mane, a);
            }
            DrawHeadExtrasRear(b, hx + steer * 2 * s, bodyY - 24 * s, s, p, h, a);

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
            DrawBodyExtrasRear(b, cx, bodyY, s, p, h, a);

            // ---- racing saddle blanket with number
            if (h.Look != Look.Armor)
            {
                Ell(b, cx, bodyY - 10 * s, 13 * s, 4.5f * s, Tint(h.Blanket, p.Soot), a);
                Ell(b, cx, bodyY - 11 * s, 11 * s, 2.5f * s, Tint(C(0xffffff), p.Soot), a);
                if (s >= 0.9f && a > 0.5f)
                {
                    int nw = PixelFont.Width(h.Number);
                    PixelFont.Draw(b, h.Number, (int)(cx - nw / 2f), (int)(bodyY - 14 * s), 1, Tint(h.BlanketText, p.Soot));
                }
            }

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
            Thick(b, t1 + new Vector2(-1.5f * s, 0), t2 + new Vector2(-2 * s, 1 * s), 2f * s, PixelBuffer.Shade(mane, 1.6f), a);
            if (h.Look == Look.Sea) // fish tail fin
            {
                Tri(b, t2.x, t2.y, t2.x - 6 * s, t2.y + 5 * s, t2.x + 6 * s, t2.y + 5 * s, Tint(h.CoatLight, p.Soot), a);
            }

            // ---- exhaust pipe
            exhaust = new Vector2(cx + 9 * s, by - 17 * s - bob);
            Ell(b, exhaust.x, exhaust.y, 3 * s, 2.2f * s, C(0x9e9e9e), a);
            Ell(b, exhaust.x, exhaust.y, 1.8f * s, 1.2f * s, C(0x212121), a);
            if (p.Boosting)
            {
                float fl = 4f + Mathf.Abs(Mathf.Sin(p.Time * 40f)) * 3f;
                b.BlendEllipse(exhaust.x, exhaust.y + fl * 0.4f * s, fl * 0.7f * s, fl * s, C(0x40c4ff), 0.7f * a);
                b.BlendEllipse(exhaust.x, exhaust.y + fl * 0.2f * s, fl * 0.35f * s, fl * 0.5f * s, C(0xffffff), 0.9f * a);
            }

            // ---- hind legs pointing down are in front of the body
            if (Mathf.Cos(phL) >= 0) DrawLegWheel(b, hipL, hipY, hindLen * s, phL, hindW * s, hindCol, p, a, false);
            if (Mathf.Cos(phR) >= 0) DrawLegWheel(b, hipR, hipY, hindLen * s, phR, hindW * s, hindCol, p, a, false);

            if (p.Charging && a > 0.5f)
            {
                // speed lines around a screaming mustang
                for (int k = 0; k < 6; k++)
                {
                    float ang = p.Time * 9f + k * 1.05f;
                    float r0 = 30 * s, r1 = 40 * s;
                    b.Line(cx + Mathf.Cos(ang) * r0, bodyY - 10 * s + Mathf.Sin(ang) * r0 * 0.7f, cx + Mathf.Cos(ang) * r1, bodyY - 10 * s + Mathf.Sin(ang) * r1 * 0.7f, C(0xffffff));
                }
            }
            return exhaust;
        }

        static void DrawHeadExtrasRear(PixelBuffer b, float hx, float hy, float s, HorsePose p, HorseDef h, float a)
        {
            switch (h.Look)
            {
                case Look.Outlaw:
                    // black cowboy hat
                    Ell(b, hx, hy - 6 * s, 12 * s, 3 * s, C(0x111111), a);
                    b.FillRect((int)(hx - 6 * s), (int)(hy - 13 * s), (int)(12 * s), (int)(7 * s), C(0x1a1a1a));
                    b.FillRect((int)(hx - 6 * s), (int)(hy - 8 * s), (int)(12 * s), Mathf.Max(1, (int)(1.5f * s)), C(0xc62828));
                    // bandana knot
                    Tri(b, hx, hy + 6 * s, hx - 4 * s, hy + 12 * s, hx + 3 * s, hy + 11 * s, C(0xc62828), a);
                    break;
                case Look.GasMask:
                    // straps and filter canisters
                    b.FillRect((int)(hx - 6 * s), (int)(hy - 2 * s), (int)(12 * s), Mathf.Max(1, (int)(2 * s)), C(0x212121));
                    b.FillRect((int)(hx - 6 * s), (int)(hy + 2 * s), (int)(12 * s), Mathf.Max(1, (int)(1.5f * s)), C(0x212121));
                    Ell(b, hx - 8 * s, hy + 3 * s, 3 * s, 3 * s, C(0x37474f), a);
                    Ell(b, hx + 8 * s, hy + 3 * s, 3 * s, 3 * s, C(0x37474f), a);
                    Ell(b, hx - 8 * s, hy + 3 * s, 1.5f * s, 1.5f * s, C(0xffb300), a);
                    Ell(b, hx + 8 * s, hy + 3 * s, 1.5f * s, 1.5f * s, C(0xffb300), a);
                    break;
                case Look.Armor:
                    Ell(b, hx, hy - 1 * s, 7 * s, 6 * s, C(0x78909c), a);
                    Ell(b, hx - 2 * s, hy - 3 * s, 3 * s, 2 * s, C(0xb0bec5), a);
                    b.FillRect((int)(hx - 1 * s), (int)(hy - 9 * s), Mathf.Max(1, (int)(2 * s)), (int)(5 * s), C(0xc62828));
                    break;
                case Look.Alien:
                    b.Line(hx - 3 * s, hy - 5 * s, hx - 7 * s, hy - 16 * s, C(0x5e35b1));
                    b.Line(hx + 3 * s, hy - 5 * s, hx + 7 * s, hy - 16 * s, C(0x5e35b1));
                    float glow = 0.6f + 0.4f * Mathf.Sin(p.Time * 6f);
                    Ell(b, hx - 7 * s, hy - 16 * s, 2 * s, 2 * s, C(0x76ff03), a);
                    Ell(b, hx + 7 * s, hy - 16 * s, 2 * s, 2 * s, C(0x76ff03), a);
                    b.BlendEllipse(hx - 7 * s, hy - 16 * s, 4 * s, 4 * s, C(0x76ff03), 0.3f * glow * a);
                    b.BlendEllipse(hx + 7 * s, hy - 16 * s, 4 * s, 4 * s, C(0x76ff03), 0.3f * glow * a);
                    break;
                case Look.Sea:
                    // fin crest along the neck
                    for (int i = 0; i < 4; i++)
                        Tri(b, hx - 2 * s, hy + i * 5 * s, hx + 2 * s, hy + i * 5 * s, hx + 6 * s, hy + i * 5 * s - 4 * s, C(0xff8a65), a);
                    break;
            }
        }

        static void DrawBodyExtrasRear(PixelBuffer b, float cx, float bodyY, float s, HorsePose p, HorseDef h, float a)
        {
            switch (h.Look)
            {
                case Look.Zombie:
                    // rotting patches and exposed ribs
                    Ell(b, cx - 9 * s, bodyY + 6 * s, 4 * s, 3 * s, C(0x4a5a3a), a);
                    Ell(b, cx + 10 * s, bodyY + 2 * s, 3 * s, 4 * s, C(0x8a3a3a), a);
                    for (int k = 0; k < 3; k++)
                        b.FillRect((int)(cx + 4 * s), (int)(bodyY + (k * 3 - 2) * s), (int)(8 * s), Mathf.Max(1, (int)(1 * s)), C(0xe8e0cc));
                    Ell(b, cx - 4 * s, bodyY - 4 * s, 2 * s, 1.5f * s, C(0x2d2a26), a);
                    break;
                case Look.Nitro:
                    // two nitrous tanks strapped to the rump
                    for (int k = -1; k <= 1; k += 2)
                    {
                        float tx = cx + k * 11 * s;
                        b.FillRect((int)(tx - 3 * s), (int)(bodyY - 8 * s), (int)(6 * s), (int)(14 * s), C(0x1e88e5));
                        Ell(b, tx, bodyY - 8 * s, 3 * s, 2 * s, C(0x64b5f6), a);
                        b.FillRect((int)(tx - 3 * s), (int)(bodyY - 3 * s), (int)(6 * s), Mathf.Max(1, (int)(2 * s)), C(0xeceff1));
                    }
                    break;
                case Look.Armor:
                    // steel rump plate with rivets; dents show lost armor
                    Ell(b, cx, bodyY + 1 * s, 16 * s, 11 * s, C(0x546e7a), a);
                    Ell(b, cx, bodyY - 1 * s, 14 * s, 8 * s, C(0x78909c), a);
                    Ell(b, cx - 6 * s, bodyY - 4 * s, 5 * s, 2 * s, C(0xb0bec5), a);
                    for (int k = 0; k < 5; k++) b.Set((int)(cx - 12 * s + k * 6 * s), (int)(bodyY + 7 * s), C(0xcfd8dc));
                    int lost = 3 - Mathf.Clamp(p.Armor, 0, 3);
                    for (int k = 0; k < lost; k++)
                        b.Line(cx - 8 * s + k * 7 * s, bodyY - 5 * s, cx - 5 * s + k * 7 * s, bodyY + 3 * s, C(0x263238));
                    break;
                case Look.Mustang:
                    Ell(b, cx - 6 * s, bodyY - 6 * s, 4 * s, 2 * s, C(0xd08a50), a);
                    break;
                case Look.Sea:
                    for (int k = 0; k < 6; k++) b.Set((int)(cx - 10 * s + k * 4 * s), (int)(bodyY + 4 * s + (k % 2) * 3 * s), Tint(h.CoatLight, p.Soot));
                    break;
            }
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

        // ------------------------------------------------------------------ saucer (alien)

        static Vector2 DrawSaucer(PixelBuffer b, float cx, float cy, float s, HorsePose p, bool side)
        {
            float a = Mathf.Clamp01(p.Alpha);
            float bob = Mathf.Sin(p.Time * 4f) * 1.5f * s;
            cy += bob;
            float tilt = p.Steer * 3f * s;
            // tractor glow
            b.BlendEllipse(cx, cy + 14 * s, 14 * s, 6 * s, C(0x76ff03), 0.18f * a);
            Ell(b, cx, cy + 1 * s, 29 * s, 8 * s, C(0x263238), a);
            Ell(b, cx, cy, 28 * s, 7 * s, C(0x90a4ae), a);
            Ell(b, cx, cy - 2 * s, 24 * s, 4 * s, C(0xcfd8dc), a);
            // dome with the horse's head inside
            Ell(b, cx + tilt * 0.3f, cy - 7 * s, 11 * s, 9 * s, C(0x263238), a);
            Ell(b, cx + tilt * 0.3f, cy - 7 * s, 10 * s, 8 * s, C(0x4dd0e1), a);
            Ell(b, cx + tilt * 0.3f, cy - 6 * s, 4 * s, 5 * s, C(0x9575cd), a);
            Ell(b, cx + tilt * 0.3f - 4 * s, cy - 10 * s, 2.5f * s, 2 * s, C(0xe0f7fa), a);
            // blinking rim lights
            for (int k = 0; k < 7; k++)
            {
                float lx = cx - 21 * s + k * 7 * s;
                bool on = (Mathf.FloorToInt(p.Time * 8f) + k) % 3 == 0;
                Ell(b, lx, cy + 2 * s, 1.6f * s, 1.3f * s, on ? C(0xffea00) : C(0xff1744), a);
            }
            return new Vector2(cx, cy + 6 * s);
        }

        // ------------------------------------------------------------------ tank (Stridsfordon 9040)

        static readonly Color32 TankHull = PixelBuffer.C(0x556b2f);
        static readonly Color32 TankDark = PixelBuffer.C(0x3b4a20);
        static readonly Color32 TankLight = PixelBuffer.C(0x7a8f45);
        static readonly Color32 TankCamo = PixelBuffer.C(0x2e3a18);
        static readonly Color32 TankBrown = PixelBuffer.C(0x6d5a3a);
        static readonly Color32 TrackCol = PixelBuffer.C(0x2b2b2b);

        static Vector2 DrawTankRear(PixelBuffer b, float cx, float by, float s, HorsePose p)
        {
            float a = Mathf.Clamp01(p.Alpha);
            Color32 hull = Tint(TankHull, p.Soot), dark = Tint(TankDark, p.Soot), light = Tint(TankLight, p.Soot);
            float lean = p.Steer * 2f * s;
            float shake = Mathf.Sin(p.LegPhase * 2f) * 0.6f * s * p.SpeedPct;
            float top = by - 34 * s + shake;

            // tracks
            for (int k = -1; k <= 1; k += 2)
            {
                float tx = cx + k * 23 * s;
                RectA(b, tx - 7 * s, by - 20 * s, 14 * s, 20 * s, TrackCol, a);
                for (int i = 0; i < 5; i++)
                {
                    float off = ((p.LegPhase * 1.5f / Mathf.PI) % 1f + i) / 5f;
                    float ly = by - 20 * s + off * 20 * s;
                    RectA(b, tx - 7 * s, ly, 14 * s, Mathf.Max(1, 1.2f * s), C(0x555555), a);
                }
                Ell(b, tx, by - 4 * s, 5 * s, 3 * s, C(0x3d3d3d), a);
            }
            // hull rear plate (sloped)
            Quad(b, cx - 18 * s, top + 6 * s, cx + 18 * s, top + 6 * s, cx + 17 * s, by - 3 * s, cx - 17 * s, by - 3 * s, hull, a);
            Quad(b, cx - 28 * s, top + 8 * s, cx + 28 * s, top + 8 * s, cx + 30 * s, top + 13 * s, cx - 30 * s, top + 13 * s, dark, a);
            // camo blotches
            Ell(b, cx - 9 * s, top + 16 * s, 5 * s, 3 * s, Tint(TankCamo, p.Soot), a);
            Ell(b, cx + 10 * s, top + 22 * s, 4 * s, 2.5f * s, Tint(TankBrown, p.Soot), a);
            Ell(b, cx + 2 * s, top + 26 * s, 3 * s, 2 * s, Tint(TankCamo, p.Soot), a);
            // rear door with handle
            RectA(b, cx - 7 * s, top + 14 * s, 14 * s, 15 * s, dark, a);
            RectA(b, cx - 6 * s, top + 15 * s, 12 * s, 13 * s, light, a);
            RectA(b, cx + 2 * s, top + 21 * s, 3 * s, Mathf.Max(1, 1.2f * s), C(0x212121), a);
            // tail lights
            Color32 lc = p.Braking ? C(0xff3b3b) : Tint(C(0x8b1a1a), p.Soot);
            RectA(b, cx - 16 * s, top + 24 * s, 4 * s, 3 * s, lc, a);
            RectA(b, cx + 12 * s, top + 24 * s, 4 * s, 3 * s, lc, a);
            if (p.Braking)
            {
                b.BlendEllipse(cx - 14 * s, top + 25 * s, 6 * s, 4 * s, C(0xff3b3b), 0.35f * a);
                b.BlendEllipse(cx + 14 * s, top + 25 * s, 6 * s, 4 * s, C(0xff3b3b), 0.35f * a);
            }
            // turret
            float tx0 = cx + lean;
            Quad(b, tx0 - 15 * s, top, tx0 + 15 * s, top, tx0 + 18 * s, top + 8 * s, tx0 - 18 * s, top + 8 * s, light, a);
            Quad(b, tx0 - 12 * s, top - 5 * s, tx0 + 12 * s, top - 5 * s, tx0 + 15 * s, top, tx0 - 15 * s, top, hull, a);
            // BILL missile launcher on the turret side
            RectA(b, tx0 + 14 * s, top - 7 * s, 8 * s, 6 * s, dark, a);
            Ell(b, tx0 + 18 * s, top - 4 * s, 2 * s, 2 * s, C(0x212121), a);
            // gun barrel pointing forward (peeking over the turret)
            RectA(b, tx0 - 1.5f * s, top - 12 * s, 3 * s, 8 * s, dark, a);
            // commander hatch + little swedish flag
            Ell(b, tx0 - 7 * s, top - 5 * s, 3.5f * s, 1.5f * s, dark, a);
            RectA(b, tx0 - 12 * s, top - 14 * s, Mathf.Max(1, 1f * s), 9 * s, C(0x424242), a);
            RectA(b, tx0 - 11 * s, top - 14 * s, 7 * s, 5 * s, C(0x1565c0), a);
            RectA(b, tx0 - 9 * s, top - 14 * s, Mathf.Max(1, 1.5f * s), 5 * s, C(0xffd600), a);
            RectA(b, tx0 - 11 * s, top - 12 * s, 7 * s, Mathf.Max(1, 1.2f * s), C(0xffd600), a);
            // exhaust on the right side
            Vector2 ex = new Vector2(cx + 20 * s, top + 10 * s);
            RectA(b, ex.x - 2 * s, ex.y - 1 * s, 4 * s, 3 * s, C(0x424242), a);
            return ex;
        }

        // ------------------------------------------------------------------ side view (menus)

        /// <summary>Side view used in menus: legs are literal wheels.</summary>
        public static void DrawSide(PixelBuffer b, float cx, float by, float s, float legPhase, float time, HorseDef h)
        {
            if (h.Look == Look.Tank) { DrawTankSide(b, cx, by, s, legPhase, time); return; }

            Color32 coat = h.Coat, coatL = h.CoatLight, coatD = h.CoatDark, mane = h.Mane;
            bool mustang = h.Look == Look.Mustang;
            float bob = Mathf.Abs(Mathf.Sin(legPhase)) * 1.5f * s;
            float bodyY = by - 34 * s - bob;
            float hindL = mustang ? 11 * s : 17 * s, frontL = mustang ? 20 * s : 17 * s;
            Vector2 hindHub = new Vector2(cx - 20 * s, by - hindL - 1 * s);
            Vector2 frontHub = new Vector2(cx + 20 * s, by - frontL - 1 * s);

            // far legs
            SideWheel(b, hindHub + new Vector2(3 * s, -2 * s), hindL, legPhase + 0.8f, coatD, s, mustang ? 0.8f : 1f);
            SideWheel(b, frontHub + new Vector2(3 * s, -2 * s), frontL, legPhase + 0.8f, coatD, s, mustang ? 1.4f : 1f);

            // tail
            float tw = Mathf.Sin(time * 9f) * 3 * s;
            b.ThickLine(cx - 30 * s, bodyY - 4 * s, cx - 44 * s, bodyY + 4 * s + tw, 5 * s, Outline);
            b.ThickLine(cx - 30 * s, bodyY - 4 * s, cx - 44 * s, bodyY + 4 * s + tw, 3.5f * s, mane);
            b.ThickLine(cx - 44 * s, bodyY + 4 * s + tw, cx - 50 * s, bodyY + 14 * s + tw, 3 * s, mane);
            if (h.Look == Look.Sea)
                b.FillTriangle(cx - 50 * s, bodyY + 14 * s + tw, cx - 57 * s, bodyY + 20 * s + tw, cx - 46 * s, bodyY + 22 * s + tw, coatL);

            // body
            b.FillEllipse(cx, bodyY, 32 * s, 15 * s, Outline);
            b.FillEllipse(cx, bodyY, 31 * s, 14 * s, coat);
            b.FillEllipse(cx - 4 * s, bodyY - 5 * s, 22 * s, 6 * s, coatL);
            if (mustang)
            {
                b.FillEllipse(cx + 16 * s, bodyY - 2 * s, 18 * s, 17 * s, Outline);
                b.FillEllipse(cx + 16 * s, bodyY - 2 * s, 17 * s, 16 * s, coat);
                b.FillEllipse(cx + 14 * s, bodyY - 8 * s, 10 * s, 6 * s, coatL);
            }
            // neck + head
            float nw = mustang ? 17 * s : 13 * s;
            b.ThickLine(cx + 22 * s, bodyY - 4 * s, cx + 34 * s, bodyY - 26 * s, nw, Outline);
            b.ThickLine(cx + 22 * s, bodyY - 4 * s, cx + 34 * s, bodyY - 26 * s, nw - 2 * s, coat);
            b.FillEllipse(cx + 42 * s, bodyY - 26 * s, 13 * s, 7 * s, Outline);
            b.FillEllipse(cx + 42 * s, bodyY - 26 * s, 12 * s, 6 * s, coatL);
            b.FillEllipse(cx + 52 * s, bodyY - 24 * s, 4 * s, 4 * s, coatD);
            b.Set((int)(cx + 54 * s), (int)(bodyY - 25 * s), Outline);
            b.FillEllipse(cx + 40 * s, bodyY - 29 * s, 2 * s, 2 * s, h.Look == Look.Zombie ? C(0xff1744) : C(0xffffff));
            b.FillEllipse(cx + 40.5f * s, bodyY - 29 * s, 1 * s, 1.2f * s, C(0x000000));
            b.FillTriangle(cx + 33 * s, bodyY - 32 * s, cx + 36 * s, bodyY - 42 * s, cx + 38 * s, bodyY - 31 * s, coatD);
            // mane
            for (int i = 0; i < 7; i++)
            {
                if (h.Look == Look.Zombie && (i == 2 || i == 5)) continue;
                float t = i / 6f;
                float wob = Mathf.Sin(time * 14f + i) * 1.5f * s;
                b.FillEllipse(cx + Mathf.Lerp(34, 20, t) * s - 3 * s, bodyY + Mathf.Lerp(-30, -8, t) * s + wob, 3 * s, 3 * s, mane);
            }
            DrawSideExtras(b, cx, bodyY, s, time, h);

            // saddle blanket
            if (h.Look != Look.Armor)
            {
                b.FillQuad(cx - 8 * s, bodyY - 14 * s, cx + 12 * s, bodyY - 14 * s, cx + 10 * s, bodyY + 2 * s, cx - 6 * s, bodyY + 2 * s, h.Blanket);
                b.FillRect((int)(cx - 7 * s), (int)(bodyY - 14 * s), (int)(18 * s), (int)(2 * s), C(0xffffff));
                int numW = PixelFont.Width(h.Number) * Mathf.Max(1, (int)s);
                PixelFont.Draw(b, h.Number, (int)(cx + 2 * s - numW / 2f), (int)(bodyY - 9 * s), Mathf.Max(1, (int)(s)), C(0xffffff));
            }
            // tail-light & headlight
            b.FillEllipse(cx - 30 * s, bodyY + 2 * s, 2.5f * s, 2 * s, C(0xff3b3b));
            b.FillEllipse(cx + 54 * s, bodyY - 21 * s, 2 * s, 1.5f * s, C(0xfff59d));
            // exhaust pipe
            b.FillRect((int)(cx - 36 * s), (int)(bodyY + 9 * s), (int)(8 * s), (int)(3 * s), C(0x9e9e9e));

            // near legs (the wheels)
            SideWheel(b, hindHub, hindL, legPhase, coat, s, mustang ? 0.8f : 1f);
            SideWheel(b, frontHub, frontL, legPhase, coat, s, mustang ? 1.4f : 1f);
        }

        static void DrawSideExtras(PixelBuffer b, float cx, float bodyY, float s, float time, HorseDef h)
        {
            float hx = cx + 42 * s, hy = bodyY - 26 * s;
            switch (h.Look)
            {
                case Look.Outlaw:
                    b.FillEllipse(hx - 4 * s, hy - 7 * s, 14 * s, 3 * s, C(0x111111));
                    b.FillRect((int)(hx - 11 * s), (int)(hy - 15 * s), (int)(14 * s), (int)(8 * s), C(0x1a1a1a));
                    b.FillRect((int)(hx - 11 * s), (int)(hy - 9 * s), (int)(14 * s), Mathf.Max(1, (int)(1.5f * s)), C(0xc62828));
                    b.FillQuad(hx - 10 * s, hy + 2 * s, hx + 4 * s, hy + 4 * s, hx - 2 * s, hy + 12 * s, hx - 12 * s, hy + 8 * s, C(0xc62828));
                    b.Set((int)(hx - 6 * s), (int)(hy + 6 * s), C(0xffffff));
                    break;
                case Look.GasMask:
                    // mask over the face with a round filter on the snout
                    b.FillEllipse(hx + 6 * s, hy + 1 * s, 9 * s, 6 * s, C(0x263238));
                    b.FillEllipse(hx - 1 * s, hy - 3 * s, 3.5f * s, 3 * s, C(0x212121));
                    b.FillEllipse(hx - 1 * s, hy - 3 * s, 2.5f * s, 2 * s, C(0xffb300));
                    b.FillEllipse(hx + 13 * s, hy + 3 * s, 4 * s, 4 * s, C(0x546e7a));
                    b.FillEllipse(hx + 13 * s, hy + 3 * s, 2 * s, 2 * s, C(0x37474f));
                    b.ThickLine(hx - 10 * s, hy - 4 * s, hx - 4 * s, hy - 2 * s, 2 * s, C(0x212121));
                    break;
                case Look.Armor:
                    b.FillEllipse(cx, bodyY - 2 * s, 28 * s, 12 * s, C(0x546e7a));
                    b.FillEllipse(cx - 2 * s, bodyY - 5 * s, 24 * s, 7 * s, C(0x78909c));
                    b.FillEllipse(cx - 8 * s, bodyY - 8 * s, 8 * s, 2 * s, C(0xb0bec5));
                    for (int k = 0; k < 6; k++) b.Set((int)(cx - 20 * s + k * 8 * s), (int)(bodyY + 6 * s), C(0xcfd8dc));
                    b.FillEllipse(hx, hy - 2 * s, 9 * s, 5 * s, C(0x78909c));
                    b.FillRect((int)(hx - 2 * s), (int)(hy - 10 * s), Mathf.Max(1, (int)(2 * s)), (int)(5 * s), C(0xc62828));
                    break;
                case Look.Nitro:
                    b.FillRect((int)(cx - 18 * s), (int)(bodyY - 20 * s), (int)(26 * s), (int)(7 * s), C(0x1e88e5));
                    b.FillEllipse(cx - 18 * s, bodyY - 16.5f * s, 2 * s, 3.5f * s, C(0x64b5f6));
                    b.FillRect((int)(cx - 8 * s), (int)(bodyY - 20 * s), (int)(2 * s), (int)(7 * s), C(0xeceff1));
                    float fl = 6 + Mathf.Abs(Mathf.Sin(time * 30f)) * 4;
                    b.FillEllipse(cx - 40 * s - fl * 0.5f * s, bodyY + 10.5f * s, fl * s, 2.5f * s, C(0x40c4ff));
                    b.FillEllipse(cx - 38 * s - fl * 0.3f * s, bodyY + 10.5f * s, fl * 0.5f * s, 1.2f * s, C(0xffffff));
                    break;
                case Look.Alien:
                    b.Line(hx - 4 * s, hy - 5 * s, hx - 8 * s, hy - 18 * s, C(0x5e35b1));
                    b.Line(hx, hy - 5 * s, hx + 2 * s, hy - 18 * s, C(0x5e35b1));
                    b.FillEllipse(hx - 8 * s, hy - 18 * s, 2 * s, 2 * s, C(0x76ff03));
                    b.FillEllipse(hx + 2 * s, hy - 18 * s, 2 * s, 2 * s, C(0x76ff03));
                    b.FillEllipse(hx - 2 * s, hy - 3 * s, 3 * s, 2.5f * s, C(0x000000));
                    b.FillEllipse(hx - 2.5f * s, hy - 3.5f * s, 1 * s, 1 * s, C(0x76ff03));
                    break;
                case Look.Zombie:
                    b.FillEllipse(cx + 6 * s, bodyY + 2 * s, 6 * s, 4 * s, C(0x8a3a3a));
                    for (int k = 0; k < 3; k++) b.FillRect((int)(cx + 2 * s), (int)(bodyY + (k * 3) * s), (int)(9 * s), Mathf.Max(1, (int)s), C(0xe8e0cc));
                    b.FillEllipse(cx - 14 * s, bodyY - 2 * s, 5 * s, 3 * s, C(0x4a5a3a));
                    b.ThickLine(hx + 4 * s, hy + 4 * s, hx + 9 * s, hy + 6 * s, s, C(0xe8e0cc));
                    break;
                case Look.Sea:
                    for (int i = 0; i < 5; i++)
                    {
                        float t = i / 4f;
                        float fx = cx + Mathf.Lerp(30, 18, t) * s, fy = bodyY + Mathf.Lerp(-28, -10, t) * s;
                        b.FillTriangle(fx, fy, fx - 6 * s, fy - 6 * s, fx - 4 * s, fy + 2 * s, C(0xff8a65));
                    }
                    for (int k = 0; k < 8; k++) b.Set((int)(cx - 20 * s + k * 5 * s), (int)(bodyY + 4 * s + (k % 2) * 3 * s), h.CoatLight);
                    break;
            }
        }

        static void SideWheel(PixelBuffer b, Vector2 hub, float L, float phase, Color32 col, float s, float thick)
        {
            // blur ring
            b.EllipseRing(hub.x, hub.y, L, L, 2 * s, C(0x3a2a20), 0.35f);
            for (int k = 0; k < 4; k++)
            {
                float a = phase + k * Mathf.PI * 0.5f;
                Vector2 tip = hub + new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * L;
                b.ThickLine(hub.x, hub.y, tip.x, tip.y, 5 * s * thick, Outline);
                b.ThickLine(hub.x, hub.y, tip.x, tip.y, 3.5f * s * thick, col);
                b.FillEllipse(tip.x, tip.y, 3 * s * thick, 3 * s * thick, Hoof);
            }
            b.FillEllipse(hub.x, hub.y, 5 * s, 5 * s, C(0xbdbdbd));
            b.FillEllipse(hub.x, hub.y, 2.2f * s, 2.2f * s, C(0x616161));
        }

        static void DrawTankSide(PixelBuffer b, float cx, float by, float s, float legPhase, float time)
        {
            // tracks with road wheels
            b.FillQuad(cx - 50 * s, by - 16 * s, cx + 46 * s, by - 16 * s, cx + 40 * s, by, cx - 46 * s, by, TrackCol);
            for (int i = 0; i < 7; i++)
            {
                float wx = cx - 40 * s + i * 13 * s;
                b.FillEllipse(wx, by - 7 * s, 5.5f * s, 5.5f * s, C(0x3d3d3d));
                b.FillEllipse(wx, by - 7 * s, 3 * s, 3 * s, C(0x6d6d6d));
                float a = legPhase + i;
                b.Set((int)(wx + Mathf.Cos(a) * 2 * s), (int)(by - 7 * s + Mathf.Sin(a) * 2 * s), C(0x222222));
            }
            for (int i = 0; i < 14; i++)
            {
                float off = ((legPhase * 0.5f / Mathf.PI) % 1f + i) / 14f;
                b.FillRect((int)(cx - 46 * s + off * 86 * s), (int)(by - 1 * s), Mathf.Max(1, (int)(1.5f * s)), Mathf.Max(1, (int)(1.5f * s)), C(0x555555));
            }
            // hull
            b.FillQuad(cx - 52 * s, by - 30 * s, cx + 30 * s, by - 30 * s, cx + 52 * s, by - 18 * s, cx - 52 * s, by - 15 * s, TankHull);
            b.FillQuad(cx - 52 * s, by - 30 * s, cx + 30 * s, by - 30 * s, cx + 34 * s, by - 27 * s, cx - 52 * s, by - 27 * s, TankLight);
            b.FillEllipse(cx - 20 * s, by - 22 * s, 9 * s, 4 * s, TankCamo);
            b.FillEllipse(cx + 16 * s, by - 21 * s, 7 * s, 3 * s, TankBrown);
            b.FillEllipse(cx - 40 * s, by - 20 * s, 5 * s, 3 * s, TankBrown);
            // turret + 40mm gun
            b.FillQuad(cx - 22 * s, by - 44 * s, cx + 12 * s, by - 44 * s, cx + 18 * s, by - 30 * s, cx - 26 * s, by - 30 * s, TankHull);
            b.FillQuad(cx - 22 * s, by - 44 * s, cx + 12 * s, by - 44 * s, cx + 14 * s, by - 41 * s, cx - 23 * s, by - 41 * s, TankLight);
            b.FillEllipse(cx - 8 * s, by - 37 * s, 6 * s, 3 * s, TankCamo);
            b.FillRect((int)(cx + 12 * s), (int)(by - 40 * s), (int)(46 * s), Mathf.Max(1, (int)(3 * s)), TankDark);
            b.FillRect((int)(cx + 50 * s), (int)(by - 41 * s), (int)(8 * s), Mathf.Max(1, (int)(5 * s)), TankDark);
            // BILL launcher tube on the turret side
            b.FillRect((int)(cx - 20 * s), (int)(by - 52 * s), (int)(26 * s), (int)(6 * s), TankDark);
            b.FillEllipse(cx + 6 * s, by - 49 * s, 2.5f * s, 3 * s, C(0x212121));
            // flag
            b.FillRect((int)(cx - 18 * s), (int)(by - 62 * s), Mathf.Max(1, (int)s), (int)(18 * s), C(0x424242));
            float wave = Mathf.Sin(time * 6f) * s;
            b.FillRect((int)(cx - 17 * s), (int)(by - 62 * s + wave), (int)(10 * s), (int)(6 * s), C(0x1565c0));
            b.FillRect((int)(cx - 14 * s), (int)(by - 62 * s + wave), Mathf.Max(1, (int)(2 * s)), (int)(6 * s), C(0xffd600));
            b.FillRect((int)(cx - 17 * s), (int)(by - 60 * s + wave), (int)(10 * s), Mathf.Max(1, (int)(1.5f * s)), C(0xffd600));
            // exhaust smoke
            for (int k = 0; k < 3; k++)
            {
                float t = (time * 1.5f + k / 3f) % 1f;
                b.BlendEllipse(cx - 54 * s - t * 14 * s, by - 26 * s - t * 10 * s, (2 + t * 4) * s, (2 + t * 4) * s, C(0x757575), 0.5f * (1 - t));
            }
        }

        /// <summary>Side view of the saucer for menus.</summary>
        public static void DrawSaucerSide(PixelBuffer b, float cx, float cy, float s, float time)
        {
            var p = new HorsePose { Alpha = 1, Time = time, Ship = 1 };
            DrawSaucer(b, cx, cy, s, p, true);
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

        static void Quad(PixelBuffer b, float ax, float ay, float bx, float by, float cx, float cy, float dx, float dy, Color32 c, float a)
        {
            if (a >= 0.99f) b.FillQuad(ax, ay, bx, by, cx, cy, dx, dy, c);
            else b.FillQuadBlend(ax, ay, bx, by, cx, cy, dx, dy, c, a);
        }

        static void RectA(PixelBuffer b, float x, float y, float w, float h, Color32 c, float a)
        {
            int ix = Mathf.RoundToInt(x), iy = Mathf.RoundToInt(y), iw = Mathf.Max(1, Mathf.RoundToInt(w)), ih = Mathf.Max(1, Mathf.RoundToInt(h));
            if (a >= 0.99f) b.FillRect(ix, iy, iw, ih, c); else b.BlendRect(ix, iy, iw, ih, c, a);
        }

        static void Thick(PixelBuffer b, Vector2 p0, Vector2 p1, float w, Color32 c, float a)
        {
            if (a >= 0.99f) b.ThickLine(p0.x, p0.y, p1.x, p1.y, w, c);
            else b.ThickLineBlend(p0.x, p0.y, p1.x, p1.y, w, c, a);
        }
    }
}
