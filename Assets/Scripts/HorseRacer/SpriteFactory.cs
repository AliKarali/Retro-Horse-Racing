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
        public static SpriteDef StartArch, FinishArch, CheckpointArch;
        // region scenery
        public static SpriteDef Cactus, Skull, DeadTree, Silo, Pipe, HazardSign, NeonPost, Tower, Banner, Crystal, SatDish, SnowPine, Ramp, Missile, Bullet;
        public static SpriteDef[] NeonSigns;
        // region obstacles
        public static SpriteDef Tumbleweed, Tombstone, ToxicBarrel, Asteroid, Snowman;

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
            CheckpointArch = new SpriteDef("checkpoint", MakeArch("CHECKPOINT", 0x2e7d32), 2700);

            Cactus = new SpriteDef("cactus", MakeCactus(), 380, Collide.None, true);
            Skull = new SpriteDef("skull", MakeSkull(), 220);
            DeadTree = new SpriteDef("deadtree", MakeDeadTree(), 820, Collide.None, true);
            Silo = new SpriteDef("silo", MakeSilo(), 1300);
            Pipe = new SpriteDef("pipe", MakePipe(), 900);
            HazardSign = new SpriteDef("hazard", MakeHazardSign(), 300);
            NeonPost = new SpriteDef("neonpost", MakeNeonPost(), 240, Collide.None, true);
            NeonSigns = new[]
            {
                new SpriteDef("neon0", MakeNeonSign("NEIGH", 0xff2bd6), 1100),
                new SpriteDef("neon1", MakeNeonSign("OATS 24/7", 0x18ffff), 1100),
                new SpriteDef("neon2", MakeNeonSign("GALLOP", 0xffea00), 1100),
            };
            Tower = new SpriteDef("tower", MakeTower(), 1200);
            Banner = new SpriteDef("banner", MakeBanner(), 300, Collide.None, true);
            Crystal = new SpriteDef("crystal", MakeCrystal(), 360);
            SatDish = new SpriteDef("satdish", MakeSatDish(), 700, Collide.None, true);
            SnowPine = new SpriteDef("snowpine", MakeSnowPine(), 720);
            Ramp = new SpriteDef("ramp", MakeRamp(), 1700);
            Missile = new SpriteDef("missile", MakeMissile(), 160);
            Bullet = new SpriteDef("bullet", MakeBullet(), 70);

            Tumbleweed = new SpriteDef("tumbleweed", MakeTumbleweed(), 300, Collide.Obstacle);
            Tombstone = new SpriteDef("tombstone", MakeTombstone(), 240, Collide.Obstacle);
            ToxicBarrel = new SpriteDef("toxic", MakeToxicBarrel(), 210, Collide.Obstacle);
            Asteroid = new SpriteDef("asteroid", MakeAsteroid(), 330, Collide.Obstacle);
            Snowman = new SpriteDef("snowman", MakeSnowman(), 240, Collide.Obstacle);
        }

        /// <summary>Obstacles typical for each region (used for track placement and the outlaw's drops).</summary>
        public static SpriteDef[] ObstaclePool(int region)
        {
            switch (region)
            {
                case Regions.SunsetCity: return new[] { Cone, Barrel, Crate, Cone };
                case Regions.WhisperForest: return new[] { Rock, Hay, Rock, Crate };
                case Regions.SunnyBeach: return new[] { Rock, Barrel, Crate, Hay };
                case Regions.Desert: return new[] { Tumbleweed, Rock, Tumbleweed, Barrel };
                case Regions.DeadForest: return new[] { Tombstone, Rock, Tombstone, Crate };
                case Regions.Facility: return new[] { ToxicBarrel, Barrel, Crate, Cone };
                case Regions.NeonCity: return new[] { Cone, Barrel, Crate, ToxicBarrel };
                case Regions.Kingdom: return new[] { Hay, Crate, Barrel, Hay };
                case Regions.Space: return new[] { Asteroid, Crate, Asteroid, Asteroid };
                default: return new[] { Snowman, Rock, Snowman, Crate };
            }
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


        // ------------------------------------------------------------ region scenery

        static PixelBuffer MakeCactus()
        {
            var b = new PixelBuffer(32, 56);
            Color32 g = C(0x2e8b3a), l = C(0x5cbf5a), d = C(0x1f6328);
            b.FillRect(12, 6, 9, 50, g);
            b.FillEllipse(16.5f, 7, 4.5f, 4, g);
            b.FillRect(13, 8, 2, 46, l);
            b.FillRect(4, 18, 8, 5, g); b.FillRect(4, 8, 5, 14, g); b.FillEllipse(6.5f, 8, 2.5f, 2.5f, g);
            b.FillRect(21, 26, 7, 5, g); b.FillRect(24, 14, 5, 16, g); b.FillEllipse(26.5f, 14, 2.5f, 2.5f, g);
            for (int y = 10; y < 54; y += 5) { b.Set(19, y, d); b.Set(15, y + 2, d); }
            b.FillEllipse(17, 4, 2, 2, C(0xff4081));
            Outline(b, 0x0f3315);
            return b;
        }

        static PixelBuffer MakeSkull()
        {
            var b = new PixelBuffer(28, 14);
            Color32 bone = C(0xefe6d2), shade = C(0xc8bba0);
            b.FillEllipse(9, 7, 7, 6, bone);
            b.FillRect(4, 9, 10, 4, bone);
            b.FillEllipse(7, 7, 1.5f, 2, C(0x3e2723));
            b.FillEllipse(12, 7, 1.5f, 2, C(0x3e2723));
            b.ThickLine(15, 5, 26, 2, 2, shade);
            b.ThickLine(15, 9, 26, 12, 2, shade);
            Outline(b, 0x5d4a35);
            return b;
        }

        static PixelBuffer MakeDeadTree()
        {
            var b = new PixelBuffer(56, 80);
            Color32 bark = C(0x4a3f3a), light = C(0x6b5d55);
            b.ThickLine(28, 79, 27, 20, 7, bark);
            b.ThickLine(27, 50, 12, 30, 4, bark);
            b.ThickLine(12, 30, 6, 14, 2.5f, bark);
            b.ThickLine(12, 30, 18, 16, 2, bark);
            b.ThickLine(27, 40, 44, 22, 4, bark);
            b.ThickLine(44, 22, 50, 8, 2.5f, bark);
            b.ThickLine(44, 22, 38, 10, 2, bark);
            b.ThickLine(27, 22, 26, 4, 3, bark);
            b.ThickLine(26, 60, 26, 24, 2, light);
            b.FillEllipse(25, 64, 2, 3, C(0x1a1414));
            Outline(b, 0x1a1414);
            return b;
        }

        static PixelBuffer MakeSilo()
        {
            var b = new PixelBuffer(64, 96);
            Color32 m = C(0x9aa3a8), d = C(0x6b7378), l = C(0xc4ccd0);
            b.FillRect(6, 20, 52, 76, m);
            b.FillEllipse(32, 20, 26, 12, m);
            b.FillRect(46, 20, 12, 76, d);
            b.FillRect(10, 20, 4, 76, l);
            for (int y = 30; y < 96; y += 14) b.FillRect(6, y, 52, 2, d);
            b.FillRect(14, 44, 36, 8, C(0xfdd835));
            for (int x = 14; x < 50; x += 6) b.FillQuad(x, 44, x + 3, 44, x + 1, 52, x - 2, 52, C(0x212121));
            b.FillRect(28, 0, 3, 12, d);
            Outline(b, 0x263238);
            return b;
        }

        static PixelBuffer MakePipe()
        {
            var b = new PixelBuffer(96, 48);
            Color32 p = C(0x8d6e63), d = C(0x5d4037), l = C(0xbcaaa4);
            b.FillRect(0, 14, 96, 12, p);
            b.FillRect(0, 15, 96, 2, l);
            b.FillRect(0, 23, 96, 3, d);
            for (int x = 8; x < 96; x += 28) { b.FillRect(x, 12, 5, 16, d); b.FillRect(x + 1, 26, 3, 22, C(0x455a64)); }
            b.FillEllipse(80, 30, 5, 3, C(0x76ff03));
            Outline(b, 0x2b1d18);
            return b;
        }

        static PixelBuffer MakeHazardSign()
        {
            var b = new PixelBuffer(28, 40);
            b.FillRect(12, 22, 4, 18, C(0x757575));
            b.FillQuad(14, 0, 28, 14, 14, 28, 0, 14, C(0xfdd835));
            b.FillRect(13, 7, 2, 10, C(0x212121));
            b.FillRect(13, 19, 2, 2, C(0x212121));
            Outline(b, 0x212121);
            return b;
        }

        static PixelBuffer MakeNeonPost()
        {
            var b = new PixelBuffer(24, 80);
            Color32 pole = C(0x2a2340);
            b.FillRect(3, 72, 6, 8, C(0x14101e));
            b.FillRect(4, 10, 3, 64, pole);
            b.FillRect(4, 8, 16, 3, pole);
            b.FillRect(14, 11, 9, 3, C(0x18ffff));
            b.FillRect(5, 14, 1, 56, C(0xff2bd6));
            Outline(b, 0x05030a);
            return b;
        }

        static PixelBuffer MakeNeonSign(string text, int col)
        {
            var b = new PixelBuffer(96, 60);
            b.FillRect(14, 34, 4, 26, C(0x2a2340));
            b.FillRect(78, 34, 4, 26, C(0x2a2340));
            b.FillRect(0, 0, 96, 36, C(0x120a20));
            b.RectOutline(1, 1, 94, 34, C(col));
            b.RectOutline(3, 3, 90, 30, PixelBuffer.Shade(C(col), 0.6f));
            int sc = PixelFont.Width(text) * 2 > 84 ? 1 : 2;
            int tw = PixelFont.Width(text) * sc;
            PixelFont.Draw(b, text, 48 - tw / 2, 18 - 7 * sc / 2, sc, C(col));
            Outline(b, 0x05030a);
            return b;
        }

        static PixelBuffer MakeTower()
        {
            var b = new PixelBuffer(48, 110);
            Color32 st = C(0xb0a999), d = C(0x857e70), l = C(0xd6d0c2);
            b.FillRect(6, 30, 36, 80, st);
            b.FillRect(34, 30, 8, 80, d);
            for (int x = 4; x < 44; x += 8) b.FillRect(x, 22, 6, 9, st);
            b.FillRect(4, 28, 40, 4, d);
            for (int y = 38; y < 110; y += 8)
                for (int x = 6 + ((y / 8) % 2) * 4; x < 42; x += 8) b.FillRect(x, y, 1, 4, d);
            b.FillRect(20, 50, 8, 12, C(0x263238));
            b.FillEllipse(24, 50, 4, 3, C(0x263238));
            b.FillRect(20, 92, 8, 18, C(0x4e342e));
            b.FillRect(23, 0, 2, 22, C(0x5d4037));
            b.FillTriangle(25, 1, 25, 11, 40, 6, C(0xc62828));
            b.FillRect(8, 32, 3, 76, l);
            Outline(b, 0x3e3a33);
            return b;
        }

        static PixelBuffer MakeBanner()
        {
            var b = new PixelBuffer(24, 64);
            b.FillRect(3, 0, 3, 64, C(0x5d4037));
            b.FillEllipse(4.5f, 1, 2.5f, 2.5f, C(0xffd54f));
            b.FillRect(6, 4, 16, 30, C(0x1565c0));
            b.FillTriangle(6, 34, 22, 34, 14, 42, C(0x1565c0));
            b.FillRect(6, 4, 16, 3, C(0xffd54f));
            b.FillQuad(14, 12, 18, 18, 14, 26, 10, 18, C(0xffd54f));
            Outline(b, 0x1a1a2e);
            return b;
        }

        static PixelBuffer MakeCrystal()
        {
            var b = new PixelBuffer(32, 40);
            b.FillQuad(10, 10, 16, 0, 20, 12, 14, 40, C(0x7c4dff));
            b.FillQuad(16, 0, 20, 12, 14, 40, 16, 6, C(0xb388ff));
            b.FillQuad(2, 22, 8, 16, 12, 26, 8, 40, C(0x00e5ff));
            b.FillQuad(20, 18, 28, 12, 30, 24, 22, 40, C(0x651fff));
            b.FillRect(0, 36, 32, 4, C(0x5a5a66));
            Outline(b, 0x1a0f40);
            return b;
        }

        static PixelBuffer MakeSatDish()
        {
            var b = new PixelBuffer(48, 56);
            b.FillRect(20, 30, 6, 26, C(0x90a4ae));
            b.FillRect(12, 50, 22, 6, C(0x607d8b));
            b.FillEllipse(22, 22, 20, 15, C(0xeceff1));
            b.FillEllipse(24, 22, 15, 11, C(0xcfd8dc));
            b.ThickLine(24, 22, 36, 10, 2, C(0x78909c));
            b.FillEllipse(37, 9, 2.5f, 2.5f, C(0xff1744));
            Outline(b, 0x263238);
            return b;
        }

        static PixelBuffer MakeSnowPine()
        {
            var b = MakePine(0x1d4d32, 0x2c6e47, 0x143a25);
            Color32 snow = C(0xf5fbff);
            for (int i = 0; i < 4; i++)
            {
                float ty = 2 + i * 18, hw = 9 + i * 4.8f;
                b.FillTriangle(24, ty, 24 - hw * 0.45f, ty + 12, 24 + hw * 0.45f, ty + 12, snow);
                b.FillRect((int)(24 - hw), (int)(ty + 26), (int)(hw * 2), 2, snow);
            }
            Outline(b, 0x0c2612);
            return b;
        }

        static PixelBuffer MakeRamp()
        {
            var b = new PixelBuffer(96, 24);
            b.FillQuad(0, 24, 96, 24, 88, 2, 8, 2, C(0xffb300));
            for (int x = 0; x < 96; x += 12) b.FillQuad(x, 24, x + 6, 24, x + 8, 2, x + 2, 2, C(0x212121));
            b.FillRect(8, 2, 80, 3, C(0x18ffff));
            Outline(b, 0x14101e);
            return b;
        }

        static PixelBuffer MakeBullet()
        {
            var b = new PixelBuffer(8, 8);
            b.FillEllipse(4, 4, 4, 4, C(0xffca28));
            b.FillEllipse(4, 4, 2.2f, 2.2f, C(0xfff8e1));
            return b;
        }

        static PixelBuffer MakeMissile()
        {
            var b = new PixelBuffer(16, 16);
            b.FillEllipse(8, 8, 7, 7, C(0xff6d00));
            b.FillEllipse(8, 8, 4.5f, 4.5f, C(0xfff176));
            b.FillEllipse(8, 8, 3, 3, C(0x546e7a));
            b.FillRect(1, 7, 14, 2, C(0x37474f));
            b.FillRect(7, 1, 2, 14, C(0x37474f));
            return b;
        }

        // ------------------------------------------------------------ region obstacles

        static PixelBuffer MakeTumbleweed()
        {
            var b = new PixelBuffer(36, 32);
            Color32 tw = C(0xa1887f), d = C(0x6d4c41);
            for (int i = 0; i < 40; i++)
            {
                float a = R() * Mathf.PI * 2, r = 4 + R() * 12;
                float x0 = 18 + Mathf.Cos(a) * r, y0 = 16 + Mathf.Sin(a) * r * 0.85f;
                float a2 = a + 1.2f + R();
                float x1 = 18 + Mathf.Cos(a2) * (6 + R() * 10), y1 = 16 + Mathf.Sin(a2) * (6 + R() * 9);
                b.Line(x0, y0, x1, y1, R() < 0.5f ? tw : d);
            }
            b.FillRect(0, 30, 36, 2, new Color32(0, 0, 0, 0));
            Outline(b, 0x3e2723);
            return b;
        }

        static PixelBuffer MakeTombstone()
        {
            var b = new PixelBuffer(24, 30);
            Color32 st = C(0x9aa8b8), d = C(0x667489);  // cool blue-slate, lighter than the dark road
            b.FillRect(2, 10, 20, 20, st);
            b.FillEllipse(12, 10, 10, 9, st);
            b.FillRect(16, 6, 6, 24, d);
            b.FillRect(10, 8, 3, 12, d);
            b.FillRect(7, 11, 9, 3, d);
            b.FillRect(0, 27, 24, 3, C(0x4e4a3e));
            Speckle(b, 0.1f, 0.85f);
            Outline(b, 0x222228);
            return b;
        }

        static PixelBuffer MakeToxicBarrel()
        {
            var b = new PixelBuffer(24, 32);
            b.FillRect(2, 3, 20, 26, C(0xfdd835));
            b.FillEllipse(12, 29, 10, 2.5f, C(0xc6a700));
            b.FillEllipse(12, 3, 10, 2.5f, C(0x76ff03));
            b.FillRect(5, 4, 3, 24, C(0xffee58));
            b.FillRect(2, 9, 20, 2, C(0x5d4a00));
            b.FillRect(2, 21, 20, 2, C(0x5d4a00));
            b.FillEllipse(12, 16, 4, 4, C(0x212121));
            b.FillEllipse(12, 16, 1.5f, 1.5f, C(0xfdd835));
            b.FillEllipse(17, 2, 3, 2, C(0x76ff03));
            Outline(b, 0x2a2400);
            return b;
        }

        static PixelBuffer MakeAsteroid()
        {
            var b = new PixelBuffer(40, 30);
            b.FillEllipse(20, 17, 19, 12, C(0x6a5a7a));
            b.FillEllipse(14, 12, 11, 9, C(0x85759a));
            b.FillEllipse(27, 15, 8, 7, C(0x5a4a6a));
            b.FillEllipse(13, 16, 3, 2, C(0x3e3248));
            b.FillEllipse(25, 11, 2, 1.5f, C(0x3e3248));
            b.FillEllipse(30, 8, 3, 2, C(0x18ffff));
            b.FillRect(1, 28, 38, 2, new Color32(0, 0, 0, 0));
            Speckle(b, 0.1f, 0.8f);
            Outline(b, 0x1e1626);
            return b;
        }

        static PixelBuffer MakeSnowman()
        {
            var b = new PixelBuffer(24, 36);
            Color32 w = C(0xffffff), s = C(0xcfe3f2);
            b.FillEllipse(12, 27, 10, 9, w);
            b.FillEllipse(12, 14, 7, 6.5f, w);
            b.FillEllipse(15, 28, 5, 6, s);
            b.FillRect(6, 0, 12, 6, C(0x212121));
            b.FillRect(4, 5, 16, 2, C(0x212121));
            b.Set(10, 12, C(0x000000)); b.Set(14, 12, C(0x000000));
            b.FillTriangle(12, 14, 12, 16, 18, 15, C(0xff6d00));
            b.FillRect(6, 19, 12, 2, C(0xd32f2f));
            b.Set(12, 25, C(0x212121)); b.Set(12, 29, C(0x212121));
            Outline(b, 0x37474f);
            return b;
        }

        // ------------------------------------------------------------ obstacles

        static PixelBuffer MakeRock()
        {
            var b = new PixelBuffer(40, 28);
            // warm reddish-brown so it doesn't melt into the grey asphalt
            b.FillEllipse(20, 17, 19, 11, C(0x7a5440));
            b.FillEllipse(14, 12, 11, 9, C(0x9a6b4e));
            b.FillEllipse(27, 14, 9, 8, C(0x87604a));
            b.FillEllipse(12, 9, 5, 3, C(0xc89670));
            b.FillRect(1, 26, 38, 2, new Color32(0, 0, 0, 0));
            b.FillEllipse(30, 9, 4, 2, C(0x558b2f));
            Speckle(b, 0.1f, 0.8f);
            Outline(b, 0x24140c);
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
