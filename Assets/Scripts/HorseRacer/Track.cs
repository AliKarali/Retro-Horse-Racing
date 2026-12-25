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
        public bool Dropped;     // placed during the race (the outlaw's obstacles)

        public float Left { get { return Offset + AnchorX * Def.WorldW / Track.RoadWidth; } }
        public float Right { get { return Left + Def.WorldW / Track.RoadWidth; } }
        public float Center { get { return (Left + Right) * 0.5f; } }
    }

    public class Segment
    {
        public int Index;
        public float Z1, Z2, Y1, Y2, Curve;
        public int Zone;          // the region this segment belongs to (0..9), picks palette & background
        public int ZoneIdx;       // which zone of the track (a track can visit a region more than once)
        public bool Alt;          // alternating rumble / stripe colours
        public bool Checker;      // start / finish line
        public bool Bridge;       // narrow bridge deck over an abyss (Neon City)
        public bool Gap;          // missing bridge section: fall in unless airborne
        public bool Ramp;         // launches anything that drives over it
        public bool Checkpoint;   // Timegate: adds time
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
        public const float BridgeWallX = 1.15f;
        public const int GapLen = 20;
        public static readonly float[] LaneX = { -0.62f, 0f, 0.62f };

        public readonly List<Segment> Segs = new List<Segment>();
        public int StartIndex, FinishIndex;
        public readonly List<int> ZoneStart = new List<int>();
        public readonly List<int> ZoneRegion = new List<int>();
        public readonly List<int> Checkpoints = new List<int>();
        public float Length { get { return Segs.Count * SegLen; } }
        public float FinishZ { get { return Segs[FinishIndex].Z1; } }

        int zone;
        System.Random rng;
        float obstacleSpacing = 1f;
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

        /// <summary>The first segment after the gap that contains (or precedes) index: where fallen horses respawn.</summary>
        public int AfterGap(int index)
        {
            int i = index;
            while (i < Segs.Count - 1 && Segs[i].Gap) i++;
            return Mathf.Min(i + 3, Segs.Count - 1);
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
                Zone = ZoneRegion.Count > 0 ? ZoneRegion[ZoneRegion.Count - 1] : 0,
                ZoneIdx = zone,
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

        void BeginZone(int region)
        {
            zone = ZoneStart.Count;
            ZoneStart.Add(Segs.Count);
            ZoneRegion.Add(region);
        }

        void Begin(int seed)
        {
            Segs.Clear();
            ZoneStart.Clear();
            ZoneRegion.Clear();
            Checkpoints.Clear();
            curveEntries.Clear();
            rng = new System.Random(seed);
            obstacleSpacing = 1f;
        }

        void Finish(bool finishLine)
        {
            FinishIndex = Segs.Count + 20;
            Straight(420); // run-out after the finish line (also covers the draw distance)
            StartIndex = 12;
            for (int i = 0; i < 2; i++)
            {
                Segs[StartIndex + i].Checker = true;
                if (finishLine) Segs[FinishIndex + i].Checker = true;
            }
            Decorate(finishLine);
        }

        // ------------------------------------------------------------ the three modes

        /// <summary>The original three-zone race.</summary>
        public void BuildArcade()
        {
            Begin(7);

            // ---------------- Zone 0 : Sunset City
            BeginZone(Regions.SunsetCity);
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
            BeginZone(Regions.WhisperForest);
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

            // ---------------- Zone 2 : Sunny Beach
            BeginZone(Regions.SunnyBeach);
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

            Finish(true);
            PlaceObstacles(150, FinishIndex - 60);
        }

        /// <summary>Length (in segments, start to finish) of the arcade race: career race 1 matches it.</summary>
        public static int ArcadeLength
        {
            get
            {
                if (arcadeLen == 0)
                {
                    var t = new Track();
                    t.BuildArcade();
                    arcadeLen = t.FinishIndex;
                }
                return arcadeLen;
            }
        }
        static int arcadeLen;

        /// <summary>Career race N (0..9) is one region (see Career); races get longer and more crowded as you progress.</summary>
        public void BuildCareer(int race)
        {
            int len = Mathf.RoundToInt(ArcadeLength * (1f + 0.12f * race));
            Begin(1000 + race * 37);
            BeginZone(Career.Region(race));
            Straight(60);
            GenerateRegion(Career.Region(race), len - 60 - 20);
            Finish(true);
            obstacleSpacing = 1f - 0.045f * race;
            PlaceObstacles(150, FinishIndex - 60);
        }

        public const int TimegateZoneLen = 650;
        public const int CheckpointEvery = 650;

        /// <summary>A very long road through every region (three laps of the world) with checkpoints.</summary>
        public void BuildTimegate()
        {
            Begin(4242);
            for (int lap = 0; lap < 3; lap++)
                for (int r = 0; r < Regions.Count; r++)
                {
                    BeginZone(r);
                    if (lap == 0 && r == 0) { Straight(60); GenerateRegion(r, TimegateZoneLen - 60); }
                    else GenerateRegion(r, TimegateZoneLen);
                }
            Finish(true);

            for (int i = 400; i < FinishIndex - 100; i += CheckpointEvery)
            {
                int c = i;
                while (c < FinishIndex - 100 && (Segs[c].Bridge || Segs[c].Gap)) c++;
                Segs[c].Checkpoint = true;
                Checkpoints.Add(c);
                Add(c, Sprites.CheckpointArch, 0, -0.5f, false);
            }

            // gets more crowded the further you go
            for (int z = 0; z < ZoneStart.Count; z++)
            {
                obstacleSpacing = Mathf.Max(0.55f, 1.05f - 0.018f * z);
                int a = Mathf.Max(150, ZoneStart[z]);
                int b = z + 1 < ZoneStart.Count ? ZoneStart[z + 1] : FinishIndex - 60;
                PlaceObstacles(a, b);
            }
        }

        /// <summary>Random curves and hills in the character of a region.</summary>
        void GenerateRegion(int region, int count)
        {
            float curveMax, hillMax;
            switch (region)
            {
                case Regions.SunsetCity: curveMax = 4; hillMax = 30; break;
                case Regions.WhisperForest: curveMax = 6; hillMax = 40; break;
                case Regions.SunnyBeach: curveMax = 5; hillMax = 20; break;
                case Regions.Desert: curveMax = 3; hillMax = 25; break;
                case Regions.DeadForest: curveMax = 6; hillMax = 30; break;
                case Regions.Facility: curveMax = 5; hillMax = 10; break;
                case Regions.NeonCity: curveMax = 5; hillMax = 20; break;
                case Regions.Kingdom: curveMax = 5; hillMax = 35; break;
                case Regions.Space: curveMax = 4; hillMax = 45; break;
                default: curveMax = 6; hillMax = 60; break;
            }
            int end = Segs.Count + count;
            bool bridges = region == Regions.NeonCity;
            int nextBridge = Segs.Count + 220;
            const int bridgeTotal = 40 + GapLen + 40;
            while (Segs.Count < end)
            {
                int remaining = end - Segs.Count;
                if (bridges && Segs.Count >= nextBridge && remaining > bridgeTotal + 60)
                {
                    AddBridge();
                    nextBridge = Segs.Count + 260 + rng.Next(200);
                    continue;
                }
                if (remaining < 100) { Straight(remaining); break; }

                float curve = R() < 0.3f ? 0 : Mathf.Round((R() * 2 - 1) * curveMax);
                float hill = R() < 0.3f ? 0 : Mathf.Round((R() * 2 - 1) * hillMax);
                // keep the altitude from drifting away
                float alt = LastY / SegLen;
                if (Mathf.Abs(alt + hill) > hillMax * 1.5f) hill = -Mathf.Sign(alt) * Mathf.Abs(hill);
                int hold = R() < 0.5f ? 25 : 50;
                AddRoad(25, hold, 25, curve, hill);
            }
        }

        /// <summary>A flat bridge: deck, a ramp, a missing section, then more deck.</summary>
        void AddBridge()
        {
            // flatten out first so the deck is level
            float alt = LastY / SegLen;
            if (Mathf.Abs(alt) > 0.5f) AddRoad(20, 10, 20, 0, -alt);
            int b0 = Segs.Count;
            Straight(40 + GapLen + 40);
            for (int i = b0; i < Segs.Count; i++) Segs[i].Bridge = true;
            int gap0 = b0 + 40;
            for (int i = gap0; i < gap0 + GapLen; i++) Segs[i].Gap = true;
            Segs[gap0 - 1].Ramp = true;
            Segs[gap0 - 2].Ramp = true;
        }

        // ------------------------------------------------------------ sprites

        public SpriteInst Add(int i, SpriteDef def, float offset, float anchor = float.NaN, bool? flip = null)
        {
            if (i < 0 || i >= Segs.Count) return null;
            var s = new SpriteInst
            {
                Def = def,
                Offset = offset,
                AnchorX = float.IsNaN(anchor) ? (offset < 0 ? -1f : 0f) : anchor,
                Flip = flip ?? (def.FlipOnRight && offset > 0)
            };
            Segs[i].Sprites.Add(s);
            return s;
        }

        float Side() { return R() < 0.5f ? -1f : 1f; }

        void Decorate(bool finishLine)
        {
            Add(StartIndex, Sprites.StartArch, 0, -0.5f, false);
            if (finishLine) Add(FinishIndex, Sprites.FinishArch, 0, -0.5f, false);

            for (int i = 0; i < Segs.Count; i++)
            {
                if (i == StartIndex || i == FinishIndex) continue;
                Segment s = Segs[i];
                if (s.Gap) continue;
                if (s.Bridge)
                {
                    if (i % 6 == 0) { Add(i, Sprites.NeonPost, -1.18f); Add(i, Sprites.NeonPost, 1.18f); }
                    if (s.Ramp && !Segs[i - 1].Ramp) Add(i, Sprites.Ramp, 0, -0.5f, false);
                    continue;
                }
                switch (s.Zone)
                {
                    case Regions.SunsetCity: DecorateCity(i); break;
                    case Regions.WhisperForest: DecorateForest(i); break;
                    case Regions.SunnyBeach: DecorateCoast(i); break;
                    case Regions.Desert: DecorateDesert(i); break;
                    case Regions.DeadForest: DecorateDeadForest(i); break;
                    case Regions.Facility: DecorateFacility(i); break;
                    case Regions.NeonCity: DecorateNeon(i); break;
                    case Regions.Kingdom: DecorateKingdom(i); break;
                    case Regions.Space: DecorateSpace(i); break;
                    default: DecorateMountains(i); break;
                }
            }

            // chevron warning signs on the outside of sharp curves
            foreach (var kv in curveEntries)
            {
                int start = kv.Key;
                float curve = kv.Value;
                for (int k = 0; k < 30; k += 6)
                {
                    if (start + k >= Segs.Count || Segs[start + k].Bridge) continue;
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

        void DecorateDesert(int i)
        {
            if (R() < 0.18f) Add(i, Sprites.Cactus, Side() * (1.55f + R() * 2.5f));
            if (R() < 0.05f) Add(i, Sprites.Skull, Side() * (1.1f + R() * 0.4f));
            if (R() < 0.04f) Add(i, Sprites.Rock, Side() * (1.6f + R() * 3f));
            if (i % 240 == 120) Add(i, Sprites.Billboards[0], Side() * 1.62f);
        }

        void DecorateDeadForest(int i)
        {
            if (R() < 0.45f) Add(i, Sprites.DeadTree, -(1.55f + R() * 0.4f));
            if (R() < 0.45f) Add(i, Sprites.DeadTree, 1.55f + R() * 0.4f);
            if (R() < 0.3f) Add(i, Sprites.DeadTree, Side() * (2.2f + R() * 3f));
            if (R() < 0.05f) Add(i, Sprites.Tombstone, Side() * (1.1f + R() * 0.4f));
            if (R() < 0.04f) Add(i, Sprites.Skull, Side() * (1.1f + R() * 0.4f));
            if (R() < 0.03f) Add(i, Sprites.Mushroom, Side() * (1.05f + R() * 0.35f));
        }

        void DecorateFacility(int i)
        {
            if (i % 10 == 0) { Add(i, Sprites.Lamp, -1.52f); Add(i, Sprites.Lamp, 1.52f); }
            if (i % 24 == 6) Add(i, Sprites.Silo, Side() * (1.8f + R() * 1.5f));
            if (i % 30 == 18) Add(i, Sprites.Pipe, Side() * (1.6f + R() * 0.6f));
            if (i % 40 == 3) Add(i, Sprites.HazardSign, Side() * 1.55f);
            if (R() < 0.04f) Add(i, Sprites.ToxicBarrel, Side() * (1.6f + R() * 1.5f));
        }

        void DecorateNeon(int i)
        {
            if (i % 8 == 0) { Add(i, Sprites.NeonPost, -1.52f); Add(i, Sprites.NeonPost, 1.52f); }
            if (i % 14 == 7)
            {
                Add(i, Sprites.Buildings[rng.Next(Sprites.Buildings.Length)], -(1.75f + R() * 0.5f));
                Add(i, Sprites.Buildings[rng.Next(Sprites.Buildings.Length)], 1.75f + R() * 0.5f);
            }
            if (i % 60 == 30) Add(i, Sprites.NeonSigns[(i / 60) % Sprites.NeonSigns.Length], Side() * 1.62f);
        }

        void DecorateKingdom(int i)
        {
            if (i % 12 == 0) { Add(i, Sprites.Banner, -1.52f); Add(i, Sprites.Banner, 1.52f); }
            if (i % 50 == 25) Add(i, Sprites.Tower, Side() * (1.8f + R() * 2f));
            if (R() < 0.25f) Add(i, R() < 0.5f ? Sprites.Oak : Sprites.Bush, Side() * (1.7f + R() * 3f));
            if (R() < 0.1f) Add(i, Sprites.Flowers, Side() * (1.05f + R() * 0.35f));
        }

        void DecorateSpace(int i)
        {
            if (R() < 0.1f) Add(i, Sprites.Crystal, Side() * (1.55f + R() * 2.5f));
            if (i % 70 == 35) Add(i, Sprites.SatDish, Side() * (1.7f + R() * 1.5f));
            if (R() < 0.05f) Add(i, Sprites.Asteroid, Side() * (1.6f + R() * 3f));
        }

        void DecorateMountains(int i)
        {
            if (R() < 0.55f) Add(i, Sprites.SnowPine, -(1.55f + R() * 0.35f));
            if (R() < 0.55f) Add(i, Sprites.SnowPine, 1.55f + R() * 0.35f);
            if (R() < 0.35f) Add(i, Sprites.SnowPine, Side() * (2.1f + R() * 3.5f));
            if (R() < 0.04f) Add(i, Sprites.Rock, Side() * (1.1f + R() * 0.4f));
        }

        bool Blocked(int i)
        {
            for (int k = i - 12; k <= i + 4; k++)
            {
                if (k < 0 || k >= Segs.Count) continue;
                if (Segs[k].Bridge || Segs[k].Gap || Segs[k].Checkpoint) return true;
            }
            return false;
        }

        void PlaceObstacles(int from, int to)
        {
            int i = from;
            int lastLog = -1000;
            while (i < to)
            {
                if (Blocked(i)) { i += 4; continue; }
                int z = Segs[i].Zone;
                SpriteDef[] pool = Sprites.ObstaclePool(z);

                float logChance = (z == Regions.WhisperForest || z == Regions.DeadForest || z == Regions.Mountains) ? 0.18f : 0.08f;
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
                        Add(i, pool[rng.Next(pool.Length)], LaneX[lane] + (R() - 0.5f) * 0.16f, -0.5f, false);
                        placed++;
                    }
                }
                i += Mathf.Max(14, Mathf.RoundToInt((26 + rng.Next(30)) * obstacleSpacing));
            }
        }
    }
}
