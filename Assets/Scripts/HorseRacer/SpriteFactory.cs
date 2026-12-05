using UnityEngine;

namespace HorseRacer
{
    public enum Collide { None, Obstacle }

    public class SpriteDef
    {
        public string Name;
        public PixelBuffer Img;
        public float WorldW;          // width in world units (road half-width = 1000)
        public Collide Kind;
        public bool FlipOnRight;      // mirror when placed on the right side of the road
        public float WorldH { get { return WorldW * Img.H / Img.W; } }

        public SpriteDef(string name, PixelBuffer img, float worldW, Collide kind = Collide.None, bool flipOnRight = false)
        {
            Name = name; Img = img; WorldW = worldW; Kind = kind; FlipOnRight = flipOnRight;
        }
    }

    /// <summary>Procedurally paints every pixel-art sprite used in the game.</summary>
    public static class Sprites
    {
        public static SpriteDef Pine, Pine2, Oak, Bush, Flowers, Mushroom, Palm, Lamp, Chevron, Umbrella, Sailboat;
        public static SpriteDef[] Buildings, Billboards;
        public static SpriteDef Rock, Barrel, Crate, Cone, Hay, Log;
        public static SpriteDef StartArch, FinishArch;

        static System.Random rng;
        static bool built;

        static float R() { return (float)rng.NextDouble(); }
        static Color32 C(int hex) { return PixelBuffer.C(hex); }

        public static void Build()
        {
            if (built) return;
            built = true;
            rng = new System.Random(1234);

            Pine = new SpriteDef("pine", MakePine(0x1f5e2a, 0x2f8a3c, 0x174a20), 720);
            Pine2 = new SpriteDef("pine2", MakePine(0x245c3a, 0x3c9450, 0x173f27), 640);
            Oak = new SpriteDef("oak", MakeOak(), 900);
            Bush = new SpriteDef("bush", MakeBush(), 380);
            Flowers = new SpriteDef("flowers", MakeFlowers(), 150);
            Mushroom = new SpriteDef("mushroom", MakeMushroom(), 130);
            Palm = new SpriteDef("palm", MakePalm(), 820, Collide.None, true);
            Lamp = new SpriteDef("lamp", MakeLamp(), 240, Collide.None, true);
            Chevron = new SpriteDef("chevron", MakeChevron(), 260);
            Umbrella = new SpriteDef("umbrella", MakeUmbrella(), 380);
            Sailboat = new SpriteDef("sailboat", MakeSailboat(), 950);

            Buildings = new SpriteDef[4];
            Buildings[0] = new SpriteDef("bld0", MakeBuilding(80, 128, 0xb85c4a, 0x7a3326), 1500);
            Buildings[1] = new SpriteDef("bld1", MakeBuilding(96, 100, 0x5c7ab8, 0x34487a), 1800);
            Buildings[2] = new SpriteDef("bld2", MakeBuilding(72, 156, 0xc9b27c, 0x8a7444), 1400);
            Buildings[3] = new SpriteDef("bld3", MakeBuilding(88, 116, 0x8e6bb8, 0x553a7d), 1650);

            Billboards = new SpriteDef[3];
            Billboards[0] = new SpriteDef("bb0", MakeBillboard("OATS!", "FUEL 4 HORSES", 0xe53935, 0xffffff), 1200);
            Billboards[1] = new SpriteDef("bb1", MakeBillboard("HAY", "PREMIUM UNLEADED", 0xfdd835, 0x3e2723), 1200);
            Billboards[2] = new SpriteDef("bb2", MakeBillboard("NEIGH", "100 HORSEPOWER", 0x1e88e5, 0xffffff), 1200);

            Rock = new SpriteDef("rock", MakeRock(), 320, Collide.Obstacle);
            Barrel = new SpriteDef("barrel", MakeBarrel(), 210, Collide.Obstacle);
            Crate = new SpriteDef("crate", MakeCrate(), 270, Collide.Obstacle);
            Cone = new SpriteDef("cone", MakeCone(), 150, Collide.Obstacle);
            Hay = new SpriteDef("hay", MakeHay(), 340, Collide.Obstacle);
            Log = new SpriteDef("log", MakeLog(), 2150, Collide.Obstacle);

            StartArch = new SpriteDef("start", MakeArch("START", 0x1565c0), 2700);
            FinishArch = new SpriteDef("finish", MakeArch("FINISH", 0xc62828), 2700);
        }

        // ------------------------------------------------------------ helpers

        /// <summary>Adds a 1px dark outline around opaque pixels for a crisp pixel-art look.</summary>
        static void Outline(PixelBuffer b, int hex)
        {
            Color32 oc = C(hex);
            bool[] solid = new bool[b.W * b.H];
            for (int i = 0; i < solid.Length; i++) solid[i] = b.Px[i].a > 127;
            for (int y = 0; y < b.H; y++)
                for (int x = 0; x < b.W; x++)
                {
                    if (solid[y * b.W + x]) continue;
                    bool edge = (x > 0 && solid[y * b.W + x - 1]) || (x < b.W - 1 && solid[y * b.W + x + 1]) ||
                                (y > 0 && solid[(y - 1) * b.W + x]) || (y < b.H - 1 && solid[(y + 1) * b.W + x]);
                    if (edge) b.Px[y * b.W + x] = oc;
                }
        }

        /// <summary>Random darker speckles on opaque pixels of a given colour for texture.</summary>
        static void Speckle(PixelBuffer b, float chance, float shade)
        {
            for (int i = 0; i < b.Px.Length; i++)
                if (b.Px[i].a > 127 && R() < chance) b.Px[i] = PixelBuffer.Shade(b.Px[i], shade);
        }

        // ------------------------------------------------------------ scenery

        static PixelBuffer MakePine(int dark, int light, int shadow)
        {
            var b = new PixelBuffer(48, 96);
            b.FillRect(21, 78, 6, 18, C(0x6b4423));
            b.FillRect(22, 78, 2, 18, C(0x8a5a2e));
            for (int i = 0; i < 4; i++)
            {
                float ty = 2 + i * 18, by = ty + 28, hw = 9 + i * 4.8f;
                b.FillTriangle(24, ty, 24 - hw, by, 24 + hw, by, C(dark));
                b.FillTriangle(24, ty, 24 - hw, by, 24 - hw * 0.15f, by, C(light));
                b.FillTriangle(24 + hw * 0.35f, by - 4, 24 + hw, by, 24 + hw * 0.2f, by, C(shadow));
            }
            Speckle(b, 0.08f, 0.85f);
            Outline(b, 0x0c2612);
            return b;
        }

        static PixelBuffer MakeOak()
        {
            var b = new PixelBuffer(64, 80);
            b.FillRect(28, 46, 8, 34, C(0x6d4c41));
            b.FillRect(29, 46, 2, 34, C(0x8d6e63));
            b.ThickLine(32, 56, 20, 40, 3, C(0x6d4c41));
            b.ThickLine(32, 52, 44, 38, 3, C(0x6d4c41));
            Color32 d = C(0x2e7d32), m = C(0x388e3c), l = C(0x66bb6a);
            b.FillEllipse(32, 26, 22, 20, d);
            b.FillEllipse(17, 38, 14, 12, d);
            b.FillEllipse(47, 38, 14, 12, d);
            b.FillEllipse(32, 44, 18, 9, d);
            b.FillEllipse(28, 22, 15, 13, m);
            b.FillEllipse(15, 35, 9, 7, m);
            b.FillEllipse(44, 33, 9, 7, m);
            b.FillEllipse(24, 16, 7, 6, l);
            b.FillEllipse(12, 32, 4, 3, l);
            b.FillEllipse(40, 28, 4, 3, l);
            Speckle(b, 0.07f, 0.8f);
            Outline(b, 0x123d16);
            return b;
        }

        static PixelBuffer MakeBush()
        {
            var b = new PixelBuffer(40, 22);
            b.FillEllipse(12, 14, 11, 8, C(0x2e7d32));
            b.FillEllipse(27, 13, 12, 9, C(0x2e7d32));
            b.FillEllipse(20, 9, 10, 8, C(0x388e3c));
            b.FillEllipse(17, 6, 5, 3, C(0x66bb6a));
            for (int i = 0; i < 6; i++) b.Set(5 + (int)(R() * 30), 6 + (int)(R() * 12), C(0xe53935));
            Speckle(b, 0.08f, 0.8f);
            Outline(b, 0x123d16);
            return b;
        }

        static PixelBuffer MakeFlowers()
        {
            var b = new PixelBuffer(16, 10);
            for (int i = 0; i < 7; i++)
            {
                int x = 1 + (int)(R() * 14);
                b.Line(x, 9, x + (R() < 0.5f ? -1 : 1), 3 + (int)(R() * 3), C(0x2e7d32));
            }
            int[] cols = { 0xffeb3b, 0xffffff, 0xe91e63, 0xff9800 };
            for (int i = 0; i < 4; i++)
            {
                int x = 2 + (int)(R() * 12), y = 2 + (int)(R() * 4);
                Color32 c = C(cols[i % cols.Length]);
                b.Set(x, y, c); b.Set(x + 1, y, c); b.Set(x, y + 1, c); b.Set(x + 1, y + 1, c);
            }
            return b;
        }

        static PixelBuffer MakeMushroom()
        {
            var b = new PixelBuffer(16, 16);
            b.FillRect(6, 8, 4, 8, C(0xf5f5dc));
            b.FillEllipse(8, 7, 8, 6, C(0xd32f2f));
            b.FillRect(0, 7, 16, 2, new Color32(0, 0, 0, 0));
            b.FillEllipse(8, 6, 7.5f, 5, C(0xd32f2f));
            b.Set(5, 3, C(0xffffff)); b.Set(10, 4, C(0xffffff)); b.Set(8, 2, C(0xffffff)); b.Set(3, 6, C(0xffffff)); b.Set(12, 6, C(0xffffff));
            Outline(b, 0x3b1010);
            return b;
        }

        static PixelBuffer MakePalm()
        {
            var b = new PixelBuffer(64, 112);
            // curved trunk (quadratic bezier)
            Vector2 p0 = new Vector2(26, 111), p1 = new Vector2(22, 60), p2 = new Vector2(36, 22);
            for (int i = 0; i <= 30; i++)
            {
                float t = i / 30f;
                Vector2 p = (1 - t) * (1 - t) * p0 + 2 * (1 - t) * t * p1 + t * t * p2;
                float r = Mathf.Lerp(5f, 3.2f, t);
                b.FillEllipse(p.x, p.y, r, 3, (i % 3 == 0) ? C(0x6d4c41) : C(0x8d6e63));
            }
            // fronds
            float[] angles = { -170, -140, -110, -70, -40, -10 };
            foreach (float a in angles)
            {
                float rad = a * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
                Vector2 prev = p2;
                for (int i = 1; i <= 14; i++)
                {
                    float t = i / 14f;
                    Vector2 p = p2 + dir * (t * 28) + new Vector2(0, t * t * 22);
                    float w = Mathf.Lerp(5f, 1.5f, t);
                    b.ThickLine(prev.x, prev.y, p.x, p.y, w, C(0x2e7d32));
                    b.Set((int)p.x, (int)(p.y - w * 0.5f), C(0x66bb6a));
                    prev = p;
                }
            }
            b.FillEllipse(33, 25, 3, 3, C(0x5d4037));
            b.FillEllipse(39, 26, 3, 3, C(0x4e342e));
            b.FillEllipse(36, 28, 3, 3, C(0x6d4c41));
            Outline(b, 0x1b2e12);
            return b;
        }

        static PixelBuffer MakeLamp()
        {
            var b = new PixelBuffer(24, 80);
            Color32 pole = C(0x607d8b), dark = C(0x37474f);
            b.FillRect(3, 72, 6, 8, dark);
            b.FillRect(4, 10, 3, 64, pole);
            b.FillRect(4, 10, 1, 64, C(0x90a4ae));
            b.FillRect(4, 8, 16, 3, pole);
            b.FillRect(15, 10, 8, 3, dark);
            b.FillRect(16, 13, 6, 2, C(0xfff59d));
            Outline(b, 0x1c262b);
            return b;
        }

        static PixelBuffer MakeChevron()
        {
            var b = new PixelBuffer(28, 36);
            b.FillRect(12, 20, 4, 16, C(0x757575));
            b.FillRect(0, 0, 28, 22, C(0xfdd835));
            b.RectOutline(0, 0, 28, 22, C(0x212121));
            // two black chevrons pointing right
            for (int k = 0; k < 2; k++)
            {
                float ox = 4 + k * 10;
                b.FillQuad(ox, 3, ox + 4, 3, ox + 10, 11, ox + 6, 11, C(0x212121));
                b.FillQuad(ox + 6, 11, ox + 10, 11, ox + 4, 19, ox, 19, C(0x212121));
            }
            return b;
        }

        static PixelBuffer MakeUmbrella()
        {
            var b = new PixelBuffer(40, 48);
            b.FillRect(19, 10, 2, 38, C(0xeeeeee));
            for (int y = 0; y < 16; y++)
            {
                float hw = 20 * Mathf.Sqrt(Mathf.Max(0, 1 - Mathf.Pow((16 - y) / 16f, 2)));
                for (int x = (int)(20 - hw); x < (int)(20 + hw); x++)
                {
                    int seg = (int)((x - 20 + 20) / 5f);
                    b.Set(x, y + 2, (seg % 2 == 0) ? C(0xe53935) : C(0xffffff));
                }
            }
            Outline(b, 0x4a1010);
            return b;
        }

        static PixelBuffer MakeSailboat()
        {
            var b = new PixelBuffer(40, 44);
            b.FillQuad(2, 34, 38, 34, 32, 42, 8, 42, C(0x8d4b2a));
            b.FillRect(4, 33, 32, 2, C(0xffffff));
            b.FillRect(19, 2, 2, 32, C(0x5d4037));
            b.FillTriangle(21, 3, 21, 31, 36, 31, C(0xfafafa));
            b.FillTriangle(18, 8, 18, 31, 6, 31, C(0xffcdd2));
            Outline(b, 0x263238);
            return b;
        }

        static PixelBuffer MakeBuilding(int w, int h, int body, int dark)
        {
            var b = new PixelBuffer(w, h);
            b.FillRect(0, 6, w, h - 6, C(body));
            b.FillRect(w - 8, 6, 8, h - 6, C(dark));            // shaded side
            b.FillRect(0, 2, w, 5, C(dark));                     // roof ledge
            b.FillRect(w / 4, 0, 6, 3, C(0x424242));             // roof thing
            int cols = (w - 14) / 10, rows = (h - 30) / 13;
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < cols; c++)
                {
                    int x = 6 + c * 10, y = 12 + r * 13;
                    bool lit = R() < 0.55f;
                    b.FillRect(x, y, 6, 8, lit ? C(0xffe082) : C(0x283593));
                    if (lit) b.FillRect(x, y, 6, 2, C(0xfff8e1));
                    b.FillRect(x, y + 8, 6, 1, C(dark));
                }
            b.FillRect(w / 2 - 7, h - 18, 14, 18, C(0x3e2723));
            b.FillRect(w / 2 - 9, h - 20, 18, 2, C(dark));
            Outline(b, 0x1a1a2e);
            return b;
        }

        static PixelBuffer MakeBillboard(string big, string small, int bg, int fg)
        {
            var b = new PixelBuffer(96, 64);
            b.FillRect(14, 36, 5, 28, C(0x5d4037));
            b.FillRect(77, 36, 5, 28, C(0x5d4037));
            b.FillRect(0, 0, 96, 40, C(0xeeeeee));
            b.FillRect(3, 3, 90, 34, C(bg));
            int bw = PixelFont.Width(big) * 3;
            PixelFont.Draw(b, big, 48 - bw / 2 + 1, 7, 3, C(0x000000));
            PixelFont.Draw(b, big, 48 - bw / 2, 6, 3, C(fg));
            int sw = PixelFont.Width(small);
            PixelFont.Draw(b, small, 48 - sw / 2, 28, 1, C(fg));
            Outline(b, 0x1a1a1a);
            return b;
        }

        // ------------------------------------------------------------ obstacles

        static PixelBuffer MakeRock()
        {
            var b = new PixelBuffer(40, 28);
            b.FillEllipse(20, 17, 19, 11, C(0x6d6d6d));
            b.FillEllipse(14, 12, 11, 9, C(0x8a8a8a));
            b.FillEllipse(27, 14, 9, 8, C(0x7a7a7a));
            b.FillEllipse(12, 9, 5, 3, C(0xb0b0b0));
            b.FillRect(1, 26, 38, 2, new Color32(0, 0, 0, 0));
            b.FillEllipse(30, 9, 4, 2, C(0x558b2f));
            Speckle(b, 0.1f, 0.8f);
            Outline(b, 0x262626);
            return b;
        }

        static PixelBuffer MakeBarrel()
        {
            var b = new PixelBuffer(24, 32);
            b.FillRect(2, 3, 20, 26, C(0xc62828));
            b.FillEllipse(12, 29, 10, 2.5f, C(0x8e1b1b));
            b.FillEllipse(12, 3, 10, 2.5f, C(0xe57373));
            b.FillRect(5, 4, 3, 24, C(0xef5350));
            b.FillRect(2, 9, 20, 2, C(0x5d1010));
            b.FillRect(2, 21, 20, 2, C(0x5d1010));
            // hazard diamond
            b.FillQuad(12, 11, 17, 15.5f, 12, 20, 7, 15.5f, C(0xfdd835));
            b.FillRect(11, 13, 2, 4, C(0x212121));
            b.Set(11, 18, C(0x212121)); b.Set(12, 18, C(0x212121));
            Outline(b, 0x2a0808);
            return b;
        }

        static PixelBuffer MakeCrate()
        {
            var b = new PixelBuffer(32, 30);
            Color32 wood = C(0xc08a3e), dark = C(0x7a5320);
            b.FillRect(0, 0, 32, 30, wood);
            for (int y = 0; y < 30; y += 6) b.FillRect(0, y, 32, 1, C(0xa87430));
            b.RectOutline(0, 0, 32, 30, dark);
            b.RectOutline(1, 1, 30, 28, dark);
            b.ThickLine(3, 3, 28, 26, 3, dark);
            b.ThickLine(28, 3, 3, 26, 3, dark);
            Outline(b, 0x3b2810);
            return b;
        }

        static PixelBuffer MakeCone()
        {
            var b = new PixelBuffer(20, 26);
            b.FillRect(0, 22, 20, 4, C(0x212121));
            b.FillTriangle(10, 0, 2, 23, 18, 23, C(0xff6d00));
            b.FillQuad(6.5f, 9, 13.5f, 9, 14.6f, 13, 5.4f, 13, C(0xffffff));
            b.FillQuad(4.6f, 16, 15.4f, 16, 16.3f, 19, 3.7f, 19, C(0xffffff));
            b.FillTriangle(10, 1, 6, 15, 8, 15, C(0xff9e40));
            Outline(b, 0x3e1800);
            return b;
        }

        static PixelBuffer MakeHay()
        {
            var b = new PixelBuffer(40, 28);
            b.FillRect(2, 2, 36, 25, C(0xe0b84a));
            b.FillEllipse(4, 14, 4, 12, C(0xe0b84a));
            b.FillEllipse(36, 14, 4, 12, C(0xd4a83c));
            for (int i = 0; i < 40; i++)
            {
                int x = 2 + (int)(R() * 36), y = 3 + (int)(R() * 22);
                b.Line(x, y, x + 2, y + (R() < 0.5f ? 0 : 1), C(0xb88a2a));
            }
            b.FillRect(10, 2, 2, 25, C(0xc62828));
            b.FillRect(28, 2, 2, 25, C(0xc62828));
            b.FillRect(2, 2, 36, 3, C(0xf3d27a));
            Outline(b, 0x4a3610);
            return b;
        }

        static PixelBuffer MakeLog()
        {
            var b = new PixelBuffer(192, 24);
            b.FillRect(8, 2, 176, 20, C(0x6d4c41));
            b.FillRect(8, 4, 176, 4, C(0x8d6e63));
            for (int i = 0; i < 30; i++)
            {
                int x = 10 + (int)(R() * 170), y = 9 + (int)(R() * 11);
                b.FillRect(x, y, 5 + (int)(R() * 8), 1, C(0x4e342e));
            }
            b.FillEllipse(9, 12, 7, 10, C(0x5d4037));
            b.FillEllipse(183, 12, 7, 10, C(0xd7a86e));
            b.FillEllipse(183, 12, 4.5f, 6.5f, C(0xc19055));
            b.FillEllipse(183, 12, 2, 3, C(0xa77a40));
            b.FillEllipse(60, 2, 6, 3, C(0x558b2f));
            b.FillEllipse(130, 2, 4, 2, C(0x558b2f));
            Outline(b, 0x24160f);
            return b;
        }

        static PixelBuffer MakeArch(string text, int bannerCol)
        {
            var b = new PixelBuffer(192, 110);
            Color32 pole = C(0xb0bec5), poleDark = C(0x607d8b);
            b.FillRect(4, 0, 8, 110, pole);
            b.FillRect(9, 0, 3, 110, poleDark);
            b.FillRect(180, 0, 8, 110, pole);
            b.FillRect(185, 0, 3, 110, poleDark);
            b.FillRect(4, 4, 184, 36, C(bannerCol));
            // checkered borders
            for (int x = 4; x < 188; x += 4)
            {
                bool odd = ((x / 4) % 2) == 0;
                b.FillRect(x, 4, 4, 4, odd ? C(0xffffff) : C(0x111111));
                b.FillRect(x, 8, 4, 4, odd ? C(0x111111) : C(0xffffff));
                b.FillRect(x, 32, 4, 4, odd ? C(0xffffff) : C(0x111111));
                b.FillRect(x, 36, 4, 4, odd ? C(0x111111) : C(0xffffff));
            }
            int tw = PixelFont.Width(text) * 2;
            PixelFont.Draw(b, text, 96 - tw / 2 + 1, 16, 2, C(0x000000));
            PixelFont.Draw(b, text, 96 - tw / 2, 15, 2, C(0xffffff));
            Outline(b, 0x111111);
            return b;
        }
    }
}
