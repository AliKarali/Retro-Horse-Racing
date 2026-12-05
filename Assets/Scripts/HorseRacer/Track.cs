using System.Collections.Generic;
using UnityEngine;

namespace HorseRacer
{
    public class SpriteInst
    {
        public SpriteDef Def;
        public float Offset;     // lateral position in road half-widths (±1 = road edge)
        public float AnchorX;    // -1 = sprite extends to the left of Offset, 0 = to the right, -0.5 = centered
        public bool Flip;
        public bool Destroyed;   // obstacles get blown up when hit
    }

    public class Segment
    {
        public int Index;
        public float Z1, Z2, Y1, Y2, Curve;
        public int Zone;
        public bool Alt;          // alternating rumble / stripe colours
        public bool Checker;      // start / finish line
        public readonly List<SpriteInst> Sprites = new List<SpriteInst>();

        // projection results (filled every frame)
        public float SX1, SY1, SW1, Scale1, SX2, SY2, SW2, Scale2;
        public float Clip, Fog;
    }

    public class Track
    {
        public const float SegLen = 200f;
        public const float RoadWidth = 1000f;  // half width
        public const int RumbleLen = 3;
        public const int Lanes = 3;
        public const float WallX = 1.5f;       // beyond this (in half widths) the horse hits the forest / water / buildings

        public readonly List<Segment> Segs = new List<Segment>();
        public int StartIndex, FinishIndex;
        public readonly List<int> ZoneStart = new List<int>();
        public float Length { get { return Segs.Count * SegLen; } }
        public float FinishZ { get { return Segs[FinishIndex].Z1; } }

        int zone;
        System.Random rng;
        readonly List<KeyValuePair<int, float>> curveEntries = new List<KeyValuePair<int, float>>();

        float R() { return (float)rng.NextDouble(); }
        float LastY { get { return Segs.Count == 0 ? 0 : Segs[Segs.Count - 1].Y2; } }

        public Segment Find(float z)
        {
            int i = Mathf.FloorToInt(z / SegLen);
            return Segs[Mathf.Clamp(i, 0, Segs.Count - 1)];
        }

        public int ZoneAt(int index)
        {
            return Segs[Mathf.Clamp(index, 0, Segs.Count - 1)].Zone;
        }

        // ------------------------------------------------------------ geometry building

        static float EaseIn(float a, float b, float t) { return a + (b - a) * t * t; }
        static float EaseInOut(float a, float b, float t) { return a + (b - a) * ((-Mathf.Cos(t * Mathf.PI) / 2f) + 0.5f); }

        void AddSegment(float curve, float y)
        {
            int n = Segs.Count;
            var s = new Segment
            {
                Index = n,
                Z1 = n * SegLen,
                Z2 = (n + 1) * SegLen,
                Y1 = LastY,
                Y2 = y,
                Curve = curve,
                Zone = zone,
                Alt = (n / RumbleLen) % 2 == 1
            };
            Segs.Add(s);
        }

        void AddRoad(int enter, int hold, int leave, float curve, float hill)
        {
            float startY = LastY, endY = startY + hill * SegLen;
            int total = enter + hold + leave;
            if (Mathf.Abs(curve) >= 4) curveEntries.Add(new KeyValuePair<int, float>(Segs.Count, curve));
            for (int n = 0; n < enter; n++) AddSegment(EaseIn(0, curve, (float)n / enter), EaseInOut(startY, endY, (float)n / total));
            for (int n = 0; n < hold; n++) AddSegment(curve, EaseInOut(startY, endY, (float)(enter + n) / total));
            for (int n = 0; n < leave; n++) AddSegment(EaseInOut(curve, 0, (float)n / leave), EaseInOut(startY, endY, (float)(enter + hold + n) / total));
        }

        void Straight(int n) { AddRoad(n / 3, n - 2 * (n / 3), n / 3, 0, 0); }

        public void Build()
        {
            Segs.Clear();
            ZoneStart.Clear();
            curveEntries.Clear();
            rng = new System.Random(7);

            // ---------------- Zone 0 : Sunset City
            zone = 0; ZoneStart.Add(Segs.Count);
            Straight(60);
            AddRoad(25, 50, 25, 2, 0);
            AddRoad(25, 25, 25, 0, 20);
            AddRoad(25, 50, 25, -4, -20);
            AddRoad(25, 25, 25, 0, 0);
            AddRoad(25, 25, 25, 3, 10);
            AddRoad(25, 25, 25, -3, -10);
            AddRoad(25, 50, 25, 0, 30);
            AddRoad(25, 50, 25, 0, -30);
            AddRoad(25, 50, 25, 4, 0);
            AddRoad(25, 25, 25, -2, 0);
            Straight(50);

            // ---------------- Zone 1 : Whisper Forest
            zone = 1; ZoneStart.Add(Segs.Count);
            AddRoad(25, 25, 25, 0, 0);
            AddRoad(25, 50, 25, -5, 20);
            AddRoad(25, 25, 25, 5, -20);
            AddRoad(25, 50, 25, 0, 40);
            AddRoad(25, 25, 25, -3, -40);
            AddRoad(25, 50, 25, 6, 0);
            AddRoad(25, 25, 25, 0, 0);
            AddRoad(25, 50, 25, -6, 10);
            AddRoad(25, 25, 25, 3, -10);
            AddRoad(25, 50, 25, 0, 30);
            AddRoad(25, 50, 25, -4, -30);
            AddRoad(25, 25, 25, 0, 0);

            // ---------------- Zone 2 : Sunny Coast
            zone = 2; ZoneStart.Add(Segs.Count);
            AddRoad(25, 50, 25, 3, 0);
            AddRoad(25, 25, 25, -3, 10);
            AddRoad(25, 50, 25, 0, -10);
            AddRoad(25, 50, 25, -5, 20);
            AddRoad(25, 25, 25, 5, -20);
            AddRoad(25, 50, 25, 2, 0);
            AddRoad(25, 25, 25, -2, 15);
            AddRoad(25, 50, 25, 0, -15);
            AddRoad(25, 50, 25, 4, 0);
            AddRoad(25, 25, 25, 0, 0);
            FinishIndex = Segs.Count + 20;
            Straight(420); // run-out after the finish line (also covers the draw distance)

            StartIndex = 12;
            for (int i = 0; i < 2; i++)
            {
                Segs[StartIndex + i].Checker = true;
                Segs[FinishIndex + i].Checker = true;
            }

            Decorate();
            PlaceObstacles();
        }

        // ------------------------------------------------------------ sprites

        void Add(int i, SpriteDef def, float offset, float anchor = float.NaN, bool? flip = null)
        {
            if (i < 0 || i >= Segs.Count) return;
            var s = new SpriteInst
            {
                Def = def,
                Offset = offset,
                AnchorX = float.IsNaN(anchor) ? (offset < 0 ? -1f : 0f) : anchor,
                Flip = flip ?? (def.FlipOnRight && offset > 0)
            };
            Segs[i].Sprites.Add(s);
        }

        float Side() { return R() < 0.5f ? -1f : 1f; }

        void Decorate()
        {
            Add(StartIndex, Sprites.StartArch, 0, -0.5f, false);
            Add(FinishIndex, Sprites.FinishArch, 0, -0.5f, false);

            for (int i = 0; i < Segs.Count; i++)
            {
                if (i == StartIndex || i == FinishIndex) continue;
                switch (Segs[i].Zone)
                {
                    case 0: DecorateCity(i); break;
                    case 1: DecorateForest(i); break;
                    default: DecorateCoast(i); break;
                }
            }

            // chevron warning signs on the outside of sharp curves
            foreach (var kv in curveEntries)
            {
                int start = kv.Key;
                float curve = kv.Value;
                for (int k = 0; k < 30; k += 6)
                {
                    if (curve > 0) Add(start + k, Sprites.Chevron, -1.52f, -1f, false);
                    else Add(start + k, Sprites.Chevron, 1.52f, 0f, true);
                }
            }
        }

        void DecorateCity(int i)
        {
            if (i % 8 == 0)
            {
                Add(i, Sprites.Lamp, -1.52f);
                Add(i, Sprites.Lamp, 1.52f);
            }
            if (i % 14 == 7)
            {
                Add(i, Sprites.Buildings[rng.Next(Sprites.Buildings.Length)], -(1.75f + R() * 0.5f));
                Add(i, Sprites.Buildings[rng.Next(Sprites.Buildings.Length)], 1.75f + R() * 0.5f);
            }
            if (i % 14 == 0)
            {
                Add(i, Sprites.Buildings[rng.Next(Sprites.Buildings.Length)], Side() * (3.6f + R() * 1.5f));
            }
            if (i % 160 == 80) Add(i, Sprites.Billboards[(i / 160) % Sprites.Billboards.Length], Side() * 1.62f);
            if (R() < 0.12f) Add(i, Sprites.Flowers, Side() * (1.05f + R() * 0.35f));
            if (R() < 0.08f) Add(i, Sprites.Bush, Side() * (1.6f + R() * 0.6f));
        }

        void DecorateForest(int i)
        {
            if (R() < 0.6f) Add(i, R() < 0.5f ? Sprites.Pine : Sprites.Pine2, -(1.55f + R() * 0.3f));
            if (R() < 0.6f) Add(i, R() < 0.5f ? Sprites.Pine : Sprites.Pine2, 1.55f + R() * 0.3f);
            if (R() < 0.45f)
            {
                float r = R();
                SpriteDef d = r < 0.4f ? Sprites.Pine : (r < 0.75f ? Sprites.Oak : Sprites.Pine2);
                Add(i, d, Side() * (2.1f + R() * 3.5f));
            }
            if (R() < 0.05f) Add(i, Sprites.Mushroom, Side() * (1.05f + R() * 0.35f));
            if (R() < 0.08f) Add(i, Sprites.Flowers, Side() * (1.05f + R() * 0.35f));
            if (i % 200 == 100) Add(i, Sprites.Billboards[1], 1.6f);
        }

        void DecorateCoast(int i)
        {
            // left side: sand then sea (sprites in the water are just scenery)
            if (R() < 0.015f) Add(i, Sprites.Sailboat, -(4f + R() * 8f));
            if (R() < 0.03f) Add(i, Sprites.Rock, -(1.8f + R() * 3f));
            // right side: grass, palms and beach umbrellas
            if (i % 10 == 0) Add(i, Sprites.Palm, 1.56f);
            if (R() < 0.22f) Add(i, Sprites.Palm, 1.9f + R() * 3f);
            if (R() < 0.05f) Add(i, Sprites.Umbrella, 1.7f + R() * 1.5f);
            if (R() < 0.07f) Add(i, Sprites.Bush, 1.58f + R() * 0.4f);
            if (R() < 0.08f) Add(i, Sprites.Flowers, 1.05f + R() * 0.35f);
            if (i % 220 == 110) Add(i, Sprites.Billboards[2], 1.65f);
        }

        void PlaceObstacles()
        {
            float[] lanes = { -0.62f, 0f, 0.62f };
            int i = 150;
            int lastLog = -1000;
            while (i < FinishIndex - 60)
            {
                int z = Segs[i].Zone;
                SpriteDef[] pool;
                if (z == 0) pool = new[] { Sprites.Cone, Sprites.Barrel, Sprites.Crate, Sprites.Cone };
                else if (z == 1) pool = new[] { Sprites.Rock, Sprites.Hay, Sprites.Rock, Sprites.Crate };
                else pool = new[] { Sprites.Rock, Sprites.Barrel, Sprites.Crate, Sprites.Hay };

                float logChance = z == 1 ? 0.18f : 0.08f;
                if (i - lastLog > 250 && R() < logChance)
                {
                    Add(i, Sprites.Log, 0f, -0.5f, false);
                    lastLog = i;
                }
                else
                {
                    int count = R() < 0.4f ? 2 : 1;
                    int skip = rng.Next(3);
                    int placed = 0;
                    for (int l = 0; l < 3 && placed < count; l++)
                    {
                        int lane = (skip + 1 + l) % 3;
                        if (count == 1 && l > 0) break;
                        Add(i, pool[rng.Next(pool.Length)], lanes[lane] + (R() - 0.5f) * 0.16f, -0.5f, false);
                        placed++;
                    }
                }
                i += 26 + rng.Next(30);
            }
        }
    }
}
