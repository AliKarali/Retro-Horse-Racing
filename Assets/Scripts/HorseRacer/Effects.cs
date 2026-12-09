using System.Collections.Generic;
using UnityEngine;

namespace HorseRacer
{
    public enum PType { Fire, Smoke, Debris, Dust, Spark, Star, Exhaust, Grass, Ring }

    public class Particle
    {
        public PType Type;
        public float X, Y, VX, VY, Life, MaxLife, Size, Grow;
        public Color32 Col;
    }

    /// <summary>Screen-space particle effects: explosions, dust, exhaust smoke, dizzy stars...</summary>
    public class Effects
    {
        readonly List<Particle> parts = new List<Particle>();
        readonly System.Random rng = new System.Random();
        public float Flash;      // white screen flash 0..1
        public float Shake;      // seconds of screen shake left
        public float ShakeAmp;

        float R() { return (float)rng.NextDouble(); }
        float RS() { return (float)rng.NextDouble() * 2f - 1f; }

        public void Clear() { parts.Clear(); Flash = 0; Shake = 0; }

        Particle Spawn(PType t, float x, float y, float vx, float vy, float life, float size, Color32 c, float grow = 0)
        {
            var p = new Particle { Type = t, X = x, Y = y, VX = vx, VY = vy, Life = life, MaxLife = life, Size = size, Col = c, Grow = grow };
            parts.Add(p);
            return p;
        }

        public void Explosion(float x, float y)
        {
            Flash = 1f;
            Shake = 0.7f; ShakeAmp = 6f;
            Spawn(PType.Ring, x, y, 0, 0, 0.45f, 4, PixelBuffer.C(0xfff3c4), 170);
            for (int i = 0; i < 34; i++)
            {
                float a = R() * Mathf.PI * 2, sp = 20 + R() * 90;
                Spawn(PType.Fire, x + RS() * 6, y + RS() * 6, Mathf.Cos(a) * sp, Mathf.Sin(a) * sp * 0.7f - 30, 0.35f + R() * 0.5f, 5 + R() * 9, default(Color32), 10);
            }
            for (int i = 0; i < 16; i++)
            {
                float a = R() * Mathf.PI * 2, sp = 10 + R() * 40;
                Spawn(PType.Smoke, x + RS() * 10, y - R() * 10, Mathf.Cos(a) * sp, -45 - R() * 45, 0.8f + R() * 0.6f, 5 + R() * 6, PixelBuffer.C(0x4a4a4a), 7);
            }
            for (int i = 0; i < 30; i++)
            {
                float a = -Mathf.PI * (0.1f + R() * 0.8f), sp = 80 + R() * 160;
                Color32 c = R() < 0.5f ? PixelBuffer.C(0x5d4037) : PixelBuffer.C(0x9c5a2c);
                Spawn(PType.Debris, x, y, Mathf.Cos(a) * sp, Mathf.Sin(a) * sp, 0.8f + R() * 0.8f, 1 + R() * 2.5f, c);
            }
            for (int i = 0; i < 40; i++)
            {
                float a = R() * Mathf.PI * 2, sp = 60 + R() * 200;
                Spawn(PType.Spark, x, y, Mathf.Cos(a) * sp, Mathf.Sin(a) * sp, 0.25f + R() * 0.35f, 1, PixelBuffer.C(0xffee58));
            }
        }

        /// <summary>An explosion somewhere down the road: no flash or shake, scaled with distance.</summary>
        public void SmallExplosion(float x, float y, float scale)
        {
            scale = Mathf.Clamp(scale, 0.15f, 1.2f);
            Spawn(PType.Ring, x, y, 0, 0, 0.4f, 3 * scale, PixelBuffer.C(0xfff3c4), 120 * scale);
            int n = Mathf.Max(6, (int)(24 * scale));
            for (int i = 0; i < n; i++)
            {
                float a = R() * Mathf.PI * 2, sp = (20 + R() * 70) * scale;
                Spawn(PType.Fire, x + RS() * 4 * scale, y + RS() * 4 * scale, Mathf.Cos(a) * sp, Mathf.Sin(a) * sp * 0.7f - 20 * scale, 0.3f + R() * 0.4f, (3 + R() * 7) * scale, default(Color32), 8 * scale);
            }
            for (int i = 0; i < n / 2; i++)
            {
                float a = R() * Mathf.PI * 2, sp = (10 + R() * 30) * scale;
                Spawn(PType.Smoke, x + RS() * 6 * scale, y - R() * 6 * scale, Mathf.Cos(a) * sp, (-35 - R() * 35) * scale, 0.7f + R() * 0.5f, (3 + R() * 4) * scale, PixelBuffer.C(0x4a4a4a), 6 * scale);
            }
            for (int i = 0; i < n; i++)
            {
                float a = R() * Mathf.PI * 2, sp = (50 + R() * 150) * scale;
                Spawn(PType.Spark, x, y, Mathf.Cos(a) * sp, Mathf.Sin(a) * sp, 0.2f + R() * 0.3f, 1, PixelBuffer.C(0xffee58));
            }
        }

        /// <summary>Sparks spraying sideways (tank grinding on a wall).</summary>
        public void Sparks(float x, float y, float dir)
        {
            for (int i = 0; i < 4; i++)
                Spawn(PType.Spark, x + RS() * 3, y + RS() * 3, dir * (40 + R() * 120), -20 - R() * 80, 0.2f + R() * 0.3f, 1, R() < 0.5f ? PixelBuffer.C(0xffee58) : PixelBuffer.C(0xffffff));
        }

        /// <summary>Blue-white nitrous flame puffs from the exhaust.</summary>
        public void BoostFlame(float x, float y)
        {
            for (int i = 0; i < 2; i++)
                Spawn(PType.Fire, x + RS() * 2, y + 2, RS() * 10, 30 + R() * 30, 0.12f + R() * 0.1f, 2 + R() * 2, default(Color32), 6);
        }

        public void DizzyStars(float x, float y)
        {
            for (int i = 0; i < 4; i++)
            {
                var p = Spawn(PType.Star, x, y, 0, 0, 1.6f, i * Mathf.PI * 0.5f, PixelBuffer.C(0xfff176));
                p.Grow = 14; // orbit radius
            }
        }

        public void Dust(float x, float y, float amount, bool grass)
        {
            int n = Mathf.RoundToInt(amount);
            if (amount - n > R()) n++;
            for (int i = 0; i < n; i++)
            {
                if (grass)
                    Spawn(PType.Grass, x + RS() * 6, y, RS() * 40, -30 - R() * 60, 0.4f + R() * 0.3f, 1, R() < 0.5f ? PixelBuffer.C(0x2e7d32) : PixelBuffer.C(0x7cb342));
                else
                    Spawn(PType.Dust, x + RS() * 6, y, RS() * 25, -8 - R() * 20, 0.4f + R() * 0.4f, 2 + R() * 2, PixelBuffer.C(0xbca58a), 6);
            }
        }

        public void Exhaust(float x, float y, bool backfire)
        {
            if (backfire)
            {
                for (int i = 0; i < 6; i++)
                    Spawn(PType.Fire, x + RS() * 2, y, RS() * 15, 20 + R() * 25, 0.18f + R() * 0.12f, 2 + R() * 2, default(Color32), 8);
            }
            Spawn(PType.Exhaust, x + RS(), y, RS() * 6, 10 + R() * 10, 0.6f + R() * 0.4f, 1.5f, PixelBuffer.C(0x9e9e9e), 7);
        }

        public void LandingPuff(float x, float y)
        {
            for (int i = 0; i < 14; i++)
                Spawn(PType.Dust, x + RS() * 18, y, RS() * 60, -5 - R() * 15, 0.5f + R() * 0.3f, 3 + R() * 2, PixelBuffer.C(0xc8b89c), 8);
        }

        public void Update(float dt)
        {
            Flash = Mathf.Max(0, Flash - dt * 5f);
            Shake = Mathf.Max(0, Shake - dt);
            for (int i = parts.Count - 1; i >= 0; i--)
            {
                var p = parts[i];
                p.Life -= dt;
                if (p.Life <= 0) { parts.RemoveAt(i); continue; }
                switch (p.Type)
                {
                    case PType.Debris:
                    case PType.Grass:
                        p.VY += 300 * dt; break;
                    case PType.Spark:
                        p.VY += 120 * dt; p.VX *= 1 - dt * 2; break;
                    case PType.Fire:
                        p.VX *= 1 - dt * 3; p.VY = p.VY * (1 - dt * 3) - 25 * dt; break;
                    case PType.Smoke:
                    case PType.Exhaust:
                    case PType.Dust:
                        p.VX *= 1 - dt * 2; p.VY *= 1 - dt * 1.5f; break;
                    case PType.Star:
                        p.Size += dt * 6f; break; // orbit angle
                }
                if (p.Type != PType.Star && p.Type != PType.Ring)
                {
                    p.X += p.VX * dt; p.Y += p.VY * dt;
                    p.Size += p.Grow * dt;
                }
                else if (p.Type == PType.Ring) p.Size += p.Grow * dt;
            }
        }

        public void DrawBehind(PixelBuffer b)
        {
            foreach (var p in parts)
                if (p.Type == PType.Dust || p.Type == PType.Exhaust || p.Type == PType.Grass) DrawOne(b, p);
        }

        public void DrawFront(PixelBuffer b)
        {
            // smoke first, then fire, then sparks on top
            foreach (var p in parts) if (p.Type == PType.Smoke) DrawOne(b, p);
            foreach (var p in parts) if (p.Type == PType.Ring) DrawOne(b, p);
            foreach (var p in parts) if (p.Type == PType.Fire || p.Type == PType.Debris) DrawOne(b, p);
            foreach (var p in parts) if (p.Type == PType.Spark || p.Type == PType.Star) DrawOne(b, p);
            if (Flash > 0) b.BlendRect(0, 0, b.W, b.H, PixelBuffer.C(0xfff8e1), Flash * 0.55f);
        }

        void DrawOne(PixelBuffer b, Particle p)
        {
            float t = 1f - p.Life / p.MaxLife; // 0 = just born
            switch (p.Type)
            {
                case PType.Fire:
                    {
                        Color32 c;
                        if (t < 0.12f) c = PixelBuffer.C(0xfff59d);
                        else if (t < 0.3f) c = PixelBuffer.C(0xffca28);
                        else if (t < 0.55f) c = PixelBuffer.C(0xff7043);
                        else if (t < 0.8f) c = PixelBuffer.C(0xd84315);
                        else c = PixelBuffer.C(0x4e342e);
                        float a = t < 0.8f ? 1f : (1 - t) * 5f;
                        // dark red rim, then hot core: reads as a chunky pixel fireball
                        b.BlendEllipse(p.X, p.Y, p.Size + 1.5f, p.Size + 1.5f, PixelBuffer.C(0xb71c1c), a * 0.9f);
                        b.BlendEllipse(p.X, p.Y, p.Size, p.Size, c, a);
                        if (t < 0.4f) b.BlendEllipse(p.X - p.Size * 0.2f, p.Y - p.Size * 0.2f, p.Size * 0.45f, p.Size * 0.45f, PixelBuffer.C(0xfffde7), 0.8f);
                        break;
                    }
                case PType.Smoke:
                case PType.Exhaust:
                case PType.Dust:
                    b.BlendEllipse(p.X, p.Y, p.Size, p.Size, p.Col, (1 - t) * (p.Type == PType.Smoke ? 0.5f : 0.45f));
                    break;
                case PType.Debris:
                case PType.Grass:
                    b.FillRect((int)p.X, (int)p.Y, Mathf.Max(1, (int)p.Size), Mathf.Max(1, (int)p.Size), p.Col);
                    break;
                case PType.Spark:
                    b.Set((int)p.X, (int)p.Y, p.Col);
                    b.Set((int)(p.X - p.VX * 0.015f), (int)(p.Y - p.VY * 0.015f), PixelBuffer.C(0xff9800));
                    break;
                case PType.Ring:
                    b.EllipseRing(p.X, p.Y, p.Size, p.Size * 0.55f, 2, p.Col, (1 - t) * 0.9f);
                    break;
                case PType.Star:
                    {
                        float sx = p.X + Mathf.Cos(p.Size) * p.Grow, sy = p.Y + Mathf.Sin(p.Size) * p.Grow * 0.35f;
                        float a = Mathf.Min(1, p.Life * 2);
                        b.Blend((int)sx, (int)sy, p.Col, a);
                        b.Blend((int)sx - 1, (int)sy, p.Col, a); b.Blend((int)sx + 1, (int)sy, p.Col, a);
                        b.Blend((int)sx, (int)sy - 1, p.Col, a); b.Blend((int)sx, (int)sy + 1, p.Col, a);
                        break;
                    }
            }
        }

        public Vector2 ShakeOffset()
        {
            if (Shake <= 0) return Vector2.zero;
            float amp = ShakeAmp * Mathf.Clamp01(Shake / 0.7f);
            return new Vector2(RS() * amp, RS() * amp);
        }
    }
}
