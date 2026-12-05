using System.Collections.Generic;
using UnityEngine;

namespace HorseRacer
{
    /// <summary>
    /// HORSEPOWER â€” a pseudo-3D retro racer where you drive a horse that behaves like a car.
    /// Everything (graphics, audio, track) is generated in code; this one component runs the game.
    /// </summary>
    public class RaceGame : MonoBehaviour
    {
        // ------------------------------------------------------------ screen / camera
        public const string GameVersion = "v0.0.3";
        public const int W = 384, H = 216, Horizon = H / 2;
        const float FieldOfView = 100f;
        const float CameraHeight = 1000f;
        const int DrawDistance = 300;
        const float FogDensity = 5f;
        float cameraDepth, playerZ;

        // ------------------------------------------------------------ driving model
        const float MaxSpeed = Track.SegLen * 60f;        // 12000 world units/s
        const float Accel = MaxSpeed / 5f;
        const float Braking = -MaxSpeed;
        const float Decel = -MaxSpeed / 5f;
        const float OffRoadDecel = -MaxSpeed / 2f;
        const float OffRoadLimit = MaxSpeed / 4f;
        const float Centrifugal = 0.3f;
        const float HorseHalfWidth = 0.15f;                // in road half-widths
        const float JumpVelocity = 1560f;
        const float Gravity = 3200f;

        enum State { Title, Countdown, Racing, Crashed, Finished }

        State state = State.Title;
        float stateTime;

        Track track;
        PixelCanvas canvas;
        PixelBuffer scratch;
        Background[] backgrounds;
        Palette[] palettes;
        Effects fx;
        GameAudio audioFx;
        Texture2D scanlines;
        bool crt = true;

        float position, speed, playerX, playerY;
        float jumpY, jumpV;
        bool airborne;
        float legPhase, steerVis;
        float cloudOff, farOff, nearOff;
        float raceTime, finalTime;
        int finishRank = -1;
        float crashFromX, invuln, soot;
        bool crashStarsSpawned;
        int lastGear;
        float exhaustTimer;
        int lastCountdownBeep;
        int currentZone = -1;
        float zoneBanner;
        bool throttleHeld, brakeHeld;
        List<float> bestTimes = new List<float>();

        // ------------------------------------------------------------ bootstrap
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
#if UNITY_2022_2_OR_NEWER
            if (Object.FindFirstObjectByType<RaceGame>() != null) return;
#else
            if (Object.FindObjectOfType<RaceGame>() != null) return;
#endif
            new GameObject("HorsePower").AddComponent<RaceGame>();
        }

        class Palette
        {
            public Color32 GrassA, GrassB, RumbleA, RumbleB, RoadA, RoadB, Lane, OuterA, OuterB, SandA, SandB, Foam, WaterA, WaterB, Fog;
        }

        void Awake()
        {
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 1;

            cameraDepth = 1f / Mathf.Tan(FieldOfView / 2f * Mathf.Deg2Rad);
            playerZ = CameraHeight * cameraDepth;

            SetupCamera();

            Sprites.Build();
            track = new Track();
            track.Build();
            backgrounds = Backgrounds.Build(W, Horizon);
            BuildPalettes();

            canvas = new PixelCanvas(W, H);
            scratch = new PixelBuffer(W, H);
            fx = new Effects();

            audioFx = gameObject.AddComponent<GameAudio>();
            audioFx.Init();

            scanlines = new Texture2D(1, 2, TextureFormat.RGBA32, false);
            scanlines.filterMode = FilterMode.Point;
            scanlines.wrapMode = TextureWrapMode.Repeat;
            scanlines.SetPixels32(new[] { new Color32(0, 0, 0, 60), new Color32(0, 0, 0, 0) });
            scanlines.Apply();

            bestTimes = Records.Load();
            GoToTitle();
        }

        void SetupCamera()
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera");
                go.tag = "MainCamera";
                cam = go.AddComponent<Camera>();
            }
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.cullingMask = 0;
#if UNITY_2022_2_OR_NEWER
            bool hasListener = Object.FindFirstObjectByType<AudioListener>() != null;
#else
            bool hasListener = Object.FindObjectOfType<AudioListener>() != null;
#endif
            if (!hasListener) cam.gameObject.AddComponent<AudioListener>();
        }

        void BuildPalettes()
        {
            palettes = new Palette[3];
            palettes[0] = new Palette
            {
                GrassA = C(0x1f9a2a), GrassB = C(0x178a22), RumbleA = C(0xe53935), RumbleB = C(0xffffff),
                RoadA = C(0x6b6b70), RoadB = C(0x66666b), Lane = C(0xffffff), OuterA = C(0x9e9aa8), OuterB = C(0x8f8b99),
                Fog = C(0xf08a5a)
            };
            palettes[1] = new Palette
            {
                GrassA = C(0x1c8a2a), GrassB = C(0x167a22), RumbleA = C(0x795548), RumbleB = C(0xeeeeee),
                RoadA = C(0x606060), RoadB = C(0x5a5a5a), Lane = C(0xf5f5f5), OuterA = C(0x0f4d1c), OuterB = C(0x0c4418),
                Fog = C(0xc4e2f7)
            };
            palettes[2] = new Palette
            {
                GrassA = C(0x2aa63a), GrassB = C(0x24983a), RumbleA = C(0x1e88e5), RumbleB = C(0xffffff),
                RoadA = C(0x707070), RoadB = C(0x6a6a6a), Lane = C(0xffffff),
                SandA = C(0xf2d98d), SandB = C(0xe8cd7f), Foam = C(0xffffff), WaterA = C(0x1e88e5), WaterB = C(0x1976d2),
                Fog = C(0xd8f1ff)
            };
        }

        static Color32 C(int hex) { return PixelBuffer.C(hex); }

        // ------------------------------------------------------------ state changes
        void GoToTitle()
        {
            state = State.Title;
            stateTime = 0;
            ResetRaceState();
            fx.Clear();
        }

        void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void ResetRaceState()
        {
            position = 0; speed = 0; playerX = 0; jumpY = 0; jumpV = 0; airborne = false;
            raceTime = 0; invuln = 0; soot = 0; lastGear = 0; currentZone = -1; zoneBanner = 0;
            foreach (var s in track.Segs)
                foreach (var sp in s.Sprites) sp.Destroyed = false;
        }

        void StartRace()
        {
            ResetRaceState();
            fx.Clear();
            state = State.Countdown;
            stateTime = 0;
            lastCountdownBeep = -1;
        }

        void Crash()
        {
            state = State.Crashed;
            stateTime = 0;
            crashFromX = playerX;
            crashStarsSpawned = false;
            speed = 0;
            jumpY = 0; jumpV = 0; airborne = false;
            fx.Explosion(W / 2f, HorseGroundY() - 26);
            audioFx.Explosion();
        }

        float HorseGroundY() { return H - 8; }

        // ------------------------------------------------------------ main loop
        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            stateTime += dt;

            if (GameInput.Quit) { QuitGame(); return; }
            if (GameInput.ToggleCrt) crt = !crt;
            if (GameInput.ToggleMusic) audioFx.ToggleMusic();

            throttleHeld = false; brakeHeld = false;
            switch (state)
            {
                case State.Title:
                    UpdateAttract(dt);
                    if (GameInput.Confirm) StartRace();
                    break;

                case State.Countdown:
                    {
                        throttleHeld = GameInput.Accelerate;
                        int beep = Mathf.FloorToInt(stateTime);
                        if (beep != lastCountdownBeep && beep < 3) { lastCountdownBeep = beep; audioFx.Beep(); }
                        if (stateTime >= 3f)
                        {
                            state = State.Racing; stateTime = 0;
                            audioFx.Go();
                        }
                        legPhase += dt * (throttleHeld ? 6f : 0.5f);
                        exhaustTimer -= dt;
                        if (throttleHeld && exhaustTimer <= 0)
                        {
                            exhaustTimer = 0.06f;
                            bool pop = Random.value < 0.08f;
                            fx.Exhaust(exhaustPos.x, exhaustPos.y, pop);
                            if (pop) audioFx.Backfire();
                        }
                        break;
                    }

                case State.Racing:
                    raceTime += dt;
                    UpdateDriving(dt, true);
                    if (state == State.Racing && position + playerZ >= track.FinishZ)
                    {
                        finalTime = raceTime;
                        finishRank = Records.Add(finalTime);
                        bestTimes = Records.Load();
                        state = State.Finished; stateTime = 0;
                        audioFx.Fanfare();
                    }
                    break;

                case State.Crashed:
                    raceTime += dt;
                    UpdateCrash(dt);
                    break;

                case State.Finished:
                    UpdateDriving(dt, false);
                    if (stateTime > 1.5f && GameInput.Confirm) GoToTitle();
                    break;
            }

            if (state != State.Title)
            {
                if (GameInput.Back) GoToTitle();
                else if (GameInput.Restart) StartRace();
                if (GameInput.Horn) audioFx.Horn();
            }

            // audio
            float speedPct = speed / MaxSpeed;
            bool engineOn = state != State.Title;
            audioFx.SetEngine(speedPct, throttleHeld ? 1f : 0f, engineOn);
            bool racingish = state == State.Racing || state == State.Finished;
            bool steering = GameInput.Left || GameInput.Right;
            float curveAmt = Mathf.Abs(track.Find(position + playerZ).Curve);
            float screech = (racingish && state == State.Racing && steering && !airborne && speedPct > 0.55f)
                ? (speedPct - 0.55f) * 2.2f * (0.35f + curveAmt / 6f) : 0f;
            if (state == State.Finished && speed > MaxSpeed * 0.2f) screech = 0.5f; // braking skid
            audioFx.SetScreech(screech);
            bool offroad = Mathf.Abs(playerX) > 1f && !airborne && racingish;
            audioFx.SetRumble(offroad ? speedPct * 1.5f : 0f);

            fx.Update(dt);
            if (zoneBanner > 0) zoneBanner -= dt;

            Render();
        }

        void UpdateAttract(float dt)
        {
            speed = MaxSpeed * 0.5f;
            Segment seg = track.Find(position + playerZ);
            float target = Mathf.Sin(Time.time * 0.3f) * 0.4f - seg.Curve * 0.05f;
            playerX = Mathf.Lerp(playerX, target, dt);
            float old = position;
            position += speed * dt;
            if (position > track.FinishZ - 3000) position = 0;
            UpdateParallax(seg, position - old);
            legPhase += dt * 14f;
        }

        void UpdateParallax(Segment seg, float moved)
        {
            float k = moved / Track.SegLen;
            cloudOff += 0.0006f * seg.Curve * k;
            farOff += 0.0012f * seg.Curve * k;
            nearOff += 0.0024f * seg.Curve * k;
            cloudOff += Time.deltaTime * 0.002f; // gentle wind
        }

        void UpdateDriving(float dt, bool control)
        {
            Segment playerSeg = track.Find(position + playerZ);
            float speedPct = speed / MaxSpeed;
            float dx = dt * 2f * speedPct;

            bool left = control && GameInput.Left;
            bool right = control && GameInput.Right;
            bool accel = control && GameInput.Accelerate;
            bool brake = control && GameInput.Brake;
            throttleHeld = accel;
            brakeHeld = brake || !control;

            float steerMul = airborne ? 0.7f : 1f;
            if (left) playerX -= dx * steerMul;
            else if (right) playerX += dx * steerMul;
            steerVis = Mathf.MoveTowards(steerVis, left ? -1f : (right ? 1f : 0f), dt * 6f);

            playerX -= dx * speedPct * playerSeg.Curve * Centrifugal;

            if (!control)
            {
                speed += Decel * 2.5f * dt;               // finished: coast to a stop
                playerX = Mathf.Lerp(playerX, 0f, dt * 1.5f);
            }
            else if (accel) speed += Accel * dt;
            else if (brake) speed += Braking * dt;
            else speed += Decel * dt;

            if (!airborne && Mathf.Abs(playerX) > 1f && speed > OffRoadLimit)
                speed += OffRoadDecel * dt;

            playerX = Mathf.Clamp(playerX, -3f, 3f);
            speed = Mathf.Clamp(speed, 0, MaxSpeed);

            // jumping
            if (control && GameInput.Jump && !airborne)
            {
                airborne = true;
                jumpV = JumpVelocity;
                audioFx.Jump();
            }
            if (airborne)
            {
                jumpY += jumpV * dt;
                jumpV -= Gravity * dt;
                if (jumpY <= 0)
                {
                    jumpY = 0; jumpV = 0; airborne = false;
                    audioFx.Land();
                    fx.LandingPuff(W / 2f, HorseGroundY());
                }
            }

            // move forward
            float oldPos = position;
            position += speed * dt;
            float maxPos = (track.Segs.Count - DrawDistance - 2) * Track.SegLen;
            if (position > maxPos) position = maxPos;
            UpdateParallax(playerSeg, position - oldPos);

            // legs spin like wheels (even in mid-air!)
            legPhase += dt * (speed / MaxSpeed) * 30f;
            speedPct = speed / MaxSpeed;

            // gears, exhaust & backfire
            int gear = (int)Mathf.Min(speedPct * 5f, 4.999f);
            if (gear > lastGear && accel)
            {
                fx.Exhaust(exhaustPos.x, exhaustPos.y, true);
                audioFx.Backfire();
            }
            lastGear = gear;
            exhaustTimer -= dt;
            if (exhaustTimer <= 0 && (accel || speedPct > 0.05f))
            {
                exhaustTimer = accel ? 0.05f : 0.15f;
                fx.Exhaust(exhaustPos.x, exhaustPos.y, false);
            }

            // hoof dust / flying grass
            if (!airborne && speedPct > 0.08f)
            {
                bool grass = Mathf.Abs(playerX) > 1f;
                float amount = speedPct * (grass ? 1.6f : 0.6f) * dt * 60f * 0.5f;
                fx.Dust(W / 2f - 12, HorseGroundY(), amount, grass);
                fx.Dust(W / 2f + 12, HorseGroundY(), amount, grass);
            }

            // zone banner
            int z = track.Find(position + playerZ).Zone;
            if (z != currentZone)
            {
                currentZone = z;
                zoneBanner = 3f;
            }

            if (invuln > 0) invuln -= dt;
            soot = Mathf.MoveTowards(soot, 0, dt * 0.6f);

            if (control && state == State.Racing) CheckCollisions(oldPos);
        }

        void CheckCollisions(float oldPos)
        {
            if (invuln > 0) return;

            // forest / buildings / sea act as walls
            if (Mathf.Abs(playerX) > Track.WallX)
            {
                Crash();
                return;
            }

            int from = track.Find(oldPos + playerZ).Index;
            int to = track.Find(position + playerZ).Index;
            for (int i = from; i <= to; i++)
            {
                foreach (var sp in track.Segs[i].Sprites)
                {
                    if (sp.Destroyed || sp.Def.Kind != Collide.Obstacle) continue;
                    float w = sp.Def.WorldW / Track.RoadWidth;
                    float l = sp.Offset + sp.AnchorX * w, r = l + w;
                    if (playerX + HorseHalfWidth < l || playerX - HorseHalfWidth > r) continue;
                    if (jumpY > sp.Def.WorldH * 0.7f) continue; // jumped over it
                    sp.Destroyed = true;
                    Crash();
                    return;
                }
            }
        }

        void UpdateCrash(float dt)
        {
            const float boomTime = 1.0f, returnTime = 1.8f;
            throttleHeld = false;
            if (stateTime < boomTime)
            {
                legPhase += dt * 2f;
                return;
            }
            if (!crashStarsSpawned)
            {
                crashStarsSpawned = true;
                soot = 1f;
                fx.DizzyStars(W / 2f, HorseGroundY() - 62);
                audioFx.Whoosh();
            }
            float u = Mathf.Clamp01((stateTime - boomTime) / returnTime);
            float e = u * u * (3 - 2 * u); // smoothstep
            playerX = Mathf.Lerp(crashFromX, 0f, e);
            jumpY = Mathf.Sin(u * Mathf.PI) * 140f;   // a slow floaty hop back onto the road
            legPhase -= dt * 4f;                      // legs wind backwards, cartoon style
            steerVis = Mathf.MoveTowards(steerVis, -Mathf.Sign(crashFromX) * 0.6f * (1 - u), dt * 3f);
            if (u >= 1f)
            {
                jumpY = 0;
                state = State.Racing;
                stateTime = 0;
                invuln = 1.6f;
                steerVis = 0;
            }
        }

        Vector2 exhaustPos = new Vector2(W / 2f + 9, H - 25);

        // ------------------------------------------------------------ rendering
        static float ExpFog(float d, float density) { return 1f / Mathf.Exp(d * d * density); }

        void Render()
        {
            Segment baseSeg = track.Find(position);
            Segment playerSeg = track.Find(position + playerZ);
            float playerPercent = ((position + playerZ) % Track.SegLen) / Track.SegLen;
            playerY = Mathf.Lerp(playerSeg.Y1, playerSeg.Y2, playerPercent);

            // ---- background with cross-fade between zones
            int zone = playerSeg.Zone;
            Backgrounds.Draw(canvas, backgrounds[zone], cloudOff, farOff, nearOff, Horizon);
            if (zone + 1 < track.ZoneStart.Count)
            {
                int dist = track.ZoneStart[zone + 1] - playerSeg.Index;
                const int blendLen = 120;
                if (dist < blendLen)
                {
                    float t = 1f - dist / (float)blendLen;
                    Backgrounds.Draw(scratch, backgrounds[zone + 1], cloudOff, farOff, nearOff, Horizon);
                    for (int i = 0; i < canvas.Px.Length; i++)
                        canvas.Px[i] = PixelBuffer.Lerp(canvas.Px[i], scratch.Px[i], t);
                }
            }

            // ---- road (front to back, clipping against hills)
            float basePercent = (position % Track.SegLen) / Track.SegLen;
            float maxy = H;
            float x = 0, dx = -(baseSeg.Curve * basePercent);
            int count = track.Segs.Count;
            for (int n = 0; n < DrawDistance; n++)
            {
                int idx = baseSeg.Index + n;
                if (idx >= count) break;
                Segment s = track.Segs[idx];
                s.Fog = ExpFog((float)n / DrawDistance, FogDensity);
                s.Clip = maxy;

                float camX = playerX * Track.RoadWidth;
                float camY = playerY + CameraHeight;
                Project(s.Z1, s.Y1, camX - x, camY, out s.SX1, out s.SY1, out s.SW1, out s.Scale1);
                Project(s.Z2, s.Y2, camX - x - dx, camY, out s.SX2, out s.SY2, out s.SW2, out s.Scale2);
                x += dx;
                dx += s.Curve;

                if (s.Z1 - position <= cameraDepth || s.SY2 >= s.SY1 || s.SY2 >= maxy) continue;
                DrawSegment(s, maxy);
                maxy = s.SY2;
            }

            // ---- sprites and the horse (back to front)
            for (int n = DrawDistance - 1; n > 0; n--)
            {
                int idx = baseSeg.Index + n;
                if (idx >= count) continue;
                Segment s = track.Segs[idx];
                if (s.Scale1 > 0)
                {
                    Color32 fogCol = palettes[s.Zone].Fog;
                    foreach (var sp in s.Sprites)
                    {
                        if (sp.Destroyed) continue;
                        float scale = s.Scale1;
                        float sx = s.SX1 + scale * sp.Offset * Track.RoadWidth * W / 2f;
                        float dw = sp.Def.WorldW * scale * W / 2f;
                        float dh = dw * sp.Def.Img.H / sp.Def.Img.W;
                        canvas.DrawSprite(sp.Def.Img, sx + dw * sp.AnchorX, s.SY1 - dh, dw, dh, s.Clip, 1f - s.Fog, fogCol, sp.Flip);
                    }
                }
                if (s == playerSeg && state != State.Title) DrawPlayer();
            }

            fx.DrawBehind(canvas);
            fx.DrawFront(canvas);

            DrawHud();
            canvas.Upload();
        }

        void Project(float worldZ, float worldY, float camX, float camY, out float sx, out float sy, out float sw, out float scale)
        {
            float camZ = worldZ - position;
            if (camZ < 0.0001f) camZ = 0.0001f;
            scale = cameraDepth / camZ;
            if (worldZ - position <= 0) scale = -1f;
            sx = W / 2f + scale * (-camX) * W / 2f;
            sy = H / 2f - scale * (worldY - camY) * H / 2f;
            sw = scale * Track.RoadWidth * W / 2f;
        }

        static Color32 Fogged(Color32 c, Color32 fog, float f) { return f > 0.01f ? PixelBuffer.Lerp(c, fog, f) : c; }

        void DrawSegment(Segment s, float maxy)
        {
            Palette p = palettes[s.Zone];
            float f = 1f - s.Fog;
            Color32 grass = Fogged(s.Alt ? p.GrassA : p.GrassB, p.Fog, f);
            Color32 rumble = Fogged(s.Alt ? p.RumbleA : p.RumbleB, p.Fog, f);
            Color32 road = Fogged(s.Alt ? p.RoadA : p.RoadB, p.Fog, f);
            Color32 lane = Fogged(p.Lane, p.Fog, f);
            Color32 outer = Fogged(s.Alt ? p.OuterA : p.OuterB, p.Fog, f);
            Color32 sand = Fogged(s.Alt ? p.SandA : p.SandB, p.Fog, f);
            Color32 water = Fogged(s.Alt ? p.WaterA : p.WaterB, p.Fog, f);
            Color32 foam = Fogged(p.Foam, p.Fog, f);
            Color32 white = Fogged(C(0xffffff), p.Fog, f), black = Fogged(C(0x111111), p.Fog, f);

            int yTop = Mathf.Max(0, Mathf.CeilToInt(s.SY2 - 0.5f));
            int yBot = Mathf.Min(H, Mathf.CeilToInt(Mathf.Min(s.SY1, maxy) - 0.5f));
            float span = s.SY1 - s.SY2;
            if (span <= 0) return;

            for (int y = yTop; y < yBot; y++)
            {
                float t = (y + 0.5f - s.SY2) / span;
                float cx = s.SX2 + (s.SX1 - s.SX2) * t;
                float w = s.SW2 + (s.SW1 - s.SW2) * t;

                canvas.HLine(0, W - 1, y, grass);
                if (s.Zone == 0)
                {
                    Span(y, -1, cx - 1.6f * w, outer);
                    Span(y, cx + 1.6f * w, W + 1, outer);
                }
                else if (s.Zone == 1)
                {
                    Span(y, -1, cx - 1.6f * w, outer);
                    Span(y, cx + 1.6f * w, W + 1, outer);
                }
                else
                {
                    Span(y, -1, cx - 1.62f * w, water);
                    Span(y, cx - 1.62f * w, cx - 1.52f * w, foam);
                    Span(y, cx - 1.52f * w, cx - w, sand);
                }

                float rw = w * 0.12f;
                Span(y, cx - w - rw, cx - w, rumble);
                Span(y, cx + w, cx + w + rw, rumble);
                Span(y, cx - w, cx + w, road);

                if (s.Checker)
                {
                    float sq = 2f * w / 12f;
                    int x0 = Mathf.Max(0, Mathf.RoundToInt(cx - w)), x1 = Mathf.Min(W, Mathf.RoundToInt(cx + w));
                    int row = y * W;
                    for (int xx = x0; xx < x1; xx++)
                    {
                        int k = Mathf.FloorToInt((xx - (cx - w)) / sq) + s.Index;
                        canvas.Px[row + xx] = (k & 1) == 0 ? white : black;
                    }
                }
                else if (s.Alt)
                {
                    float lw = Mathf.Max(0.5f, w * 0.025f);
                    for (int k = 1; k < Track.Lanes; k++)
                    {
                        float lx = cx - w + k * 2f * w / Track.Lanes;
                        Span(y, lx - lw, lx + lw, lane);
                    }
                }
            }
        }

        void Span(int y, float x0, float x1, Color32 c)
        {
            int a = Mathf.Max(0, Mathf.RoundToInt(x0));
            int b = Mathf.Min(W - 1, Mathf.RoundToInt(x1) - 1);
            if (b < a) return;
            int row = y * W;
            for (int x = a; x <= b; x++) canvas.Px[row + x] = c;
        }

        void DrawPlayer()
        {
            float pxPerUnit = W / 2f / CameraHeight; // scale at the player's depth
            float ground = HorseGroundY();
            float lift = jumpY * pxPerUnit * 0.6f; // visual arc (collision uses world units)

            // shadow on the road
            float sh = Mathf.Clamp01(1f - jumpY / 900f);
            canvas.BlendEllipse(W / 2f, ground + 1, 24 * sh, 5 * sh, C(0x000000), 0.35f);

            if (state == State.Crashed && stateTime < 1.0f) return; // blown up!

            float alpha = 1f;
            if (state == State.Crashed) alpha = (Mathf.FloorToInt(stateTime * 12f) % 2 == 0) ? 1f : 0.35f;
            else if (invuln > 0) alpha = (Mathf.FloorToInt(invuln * 14f) % 2 == 0) ? 1f : 0.45f;

            float speedPct = speed / MaxSpeed;
            var pose = new HorsePose
            {
                LegPhase = legPhase,
                SpeedPct = speedPct,
                Steer = steerVis,
                Braking = brakeHeld && speed > 0,
                Time = Time.time,
                Soot = soot,
                Alpha = alpha
            };
            // slight sideways lean on bumps when off-road
            float shakeX = (Mathf.Abs(playerX) > 1f && !airborne && speed > 0) ? Random.Range(-1f, 1f) * speedPct * 2f : 0;
            exhaustPos = HorseDrawer.DrawRear(canvas, W / 2f + shakeX, ground - lift, 1.15f, pose);
        }

        // ------------------------------------------------------------ HUD & screens
        static readonly Color32 White = PixelBuffer.C(0xffffff);
        static readonly Color32 Ink = PixelBuffer.C(0x14101e);
        static readonly Color32 Yellow = PixelBuffer.C(0xffd54f);
        static readonly Color32 Red = PixelBuffer.C(0xff5252);
        static readonly Color32 Cyan = PixelBuffer.C(0x4dd0e1);

        void DrawHud()
        {
            if (state == State.Title) { DrawTitle(); return; }

            // time
            canvas.TextOutline("TIME", 6, 5, 1, Yellow, Ink);
            canvas.TextOutline(Records.Format(state == State.Finished ? finalTime : raceTime), 6, 14, 2, White, Ink);

            // best
            string best = bestTimes.Count > 0 ? Records.Format(bestTimes[0]) : "--'--\"--";
            int bw = canvas.TextWidth(best, 1);
            canvas.TextOutline("BEST", W - 6 - canvas.TextWidth("BEST", 1), 5, 1, Yellow, Ink);
            canvas.TextOutline(best, W - 6 - bw, 14, 1, White, Ink);

            // progress bar
            float prog = Mathf.Clamp01((position + playerZ) / track.FinishZ);
            int barX = W / 2 - 60, barY = 7, barW = 120;
            canvas.FillRect(barX - 1, barY - 1, barW + 2, 6, Ink);
            int[] zoneCols = { 0xb85c8a, 0x2e7d32, 0x1e88e5 };
            for (int z = 0; z < track.ZoneStart.Count; z++)
            {
                float a = track.ZoneStart[z] * Track.SegLen / track.FinishZ;
                float b = z + 1 < track.ZoneStart.Count ? track.ZoneStart[z + 1] * Track.SegLen / track.FinishZ : 1f;
                canvas.FillRect(barX + (int)(a * barW), barY, Mathf.Max(1, (int)((b - a) * barW)), 4, C(zoneCols[z]));
            }
            canvas.FillRect(barX + barW - 2, barY - 2, 3, 8, White);
            int hx = barX + (int)(prog * barW);
            canvas.FillRect(hx - 1, barY - 2, 3, 8, Yellow);
            canvas.RectOutline(hx - 2, barY - 3, 5, 10, Ink);

            // speed
            float speedPct = speed / MaxSpeed;
            int kmh = Mathf.RoundToInt(speedPct * 240f);
            string sp = kmh.ToString();
            int spW = canvas.TextWidth(sp, 3);
            canvas.TextOutline(sp, W - 34 - spW, H - 28, 3, White, Ink);
            canvas.TextOutline("KM/H", W - 30, H - 14, 1, Yellow, Ink);
            int gear = 1 + (int)Mathf.Min(speedPct * 5f, 4.999f);
            canvas.TextOutline("GEAR " + gear, W - 76, H - 38, 1, Cyan, Ink);
            // rev bar
            for (int i = 0; i < 12; i++)
            {
                float g = Mathf.Min(speedPct * 5f, 4.999f);
                float rpm = g - (int)g;
                bool on = i < Mathf.RoundToInt(rpm * 12f) || (throttleHeld && i == 0);
                Color32 c = i < 7 ? C(0x66bb6a) : (i < 10 ? C(0xffca28) : C(0xef5350));
                canvas.FillRect(W - 76 + i * 6, H - 46, 5, 5, on ? c : C(0x3a3348));
            }

            // zone banner
            if (zoneBanner > 0 && state != State.Countdown)
            {
                string name = backgrounds[currentZone].Name;
                float slide = Mathf.Clamp01((3f - zoneBanner) * 4f) * Mathf.Clamp01(zoneBanner * 3f);
                int y = (int)Mathf.Lerp(-20, 30, slide);
                canvas.BlendRect(0, y - 3, W, 15, Ink, 0.55f);
                canvas.TextCentered(name, W / 2, y, 1, White, Ink);
            }

            // countdown
            if (state == State.Countdown)
            {
                int n = 3 - Mathf.FloorToInt(stateTime);
                float local = stateTime - Mathf.Floor(stateTime);
                int sc = 7 + (int)((1 - local) * 3);
                string txt = n.ToString();
                canvas.TextCentered(txt, W / 2, 60 - sc * 3, sc, n == 1 ? Yellow : White, Ink);
                canvas.TextCentered("HOLD W TO REV!", W / 2, 120, 1, Yellow, Ink);
            }
            else if (state == State.Racing && stateTime < 1f && raceTime < 1.2f)
            {
                canvas.TextCentered("GO!", W / 2, 50, 8, C(0x76ff03), Ink);
            }

            if (state == State.Crashed && stateTime < 1.2f && Mathf.FloorToInt(stateTime * 8) % 2 == 0)
                canvas.TextCentered("KABOOM!", W / 2, 46, 4, C(0xff7043), Ink);

            if (state == State.Finished) DrawResults();
        }

        void DrawResults()
        {
            float t = Mathf.Clamp01(stateTime * 2f);
            int pw = 220, ph = 150;
            int px = W / 2 - pw / 2, py = (int)Mathf.Lerp(-ph, H / 2 - ph / 2, t);
            canvas.BlendRect(px, py, pw, ph, Ink, 0.82f);
            canvas.RectOutline(px, py, pw, ph, Yellow);
            canvas.RectOutline(px + 2, py + 2, pw - 4, ph - 4, C(0x7e57c2));

            canvas.TextCentered("FINISH!", W / 2, py + 8, 3, Yellow, Ink);
            canvas.TextCentered("YOUR TIME", W / 2, py + 34, 1, Cyan, Ink);
            canvas.TextCentered(Records.Format(finalTime), W / 2, py + 44, 2, White, Ink);
            if (finishRank == 0 && Mathf.FloorToInt(stateTime * 4) % 2 == 0)
                canvas.TextCentered("NEW RECORD!", W / 2, py + 63, 1, Red, Ink);

            canvas.TextCentered("BEST TIMES", W / 2, py + 76, 1, Yellow, Ink);
            for (int i = 0; i < 5; i++)
            {
                string line = (i + 1) + ". " + (i < bestTimes.Count ? Records.Format(bestTimes[i]) : "--'--\"--");
                bool mine = i == finishRank;
                canvas.TextCentered(line, W / 2, py + 87 + i * 10, 1, mine ? C(0x76ff03) : White, Ink);
            }
            if (stateTime > 1.5f && Mathf.FloorToInt(stateTime * 2) % 2 == 0)
                canvas.TextCentered("PRESS ENTER", W / 2, py + ph - 9, 1, White, Ink);
        }

        void DrawTitle()
        {
            canvas.BlendRect(0, 0, W, H, Ink, 0.35f);

            // logo with a stacked-colour retro look
            string logo = "HORSEPOWER";
            int sc = 4;
            int lw = canvas.TextWidth(logo, sc);
            int lx = W / 2 - lw / 2, ly = 14;
            canvas.Text(logo, lx + 3, ly + 4, sc, C(0x311b92));
            canvas.Text(logo, lx + 2, ly + 2, sc, C(0xe91e63));
            canvas.Text(logo, lx, ly, sc, Yellow);
            // gradient sheen on the logo
            for (int y = ly; y < ly + 7 * sc; y++)
                for (int x = lx; x < lx + lw; x++)
                {
                    Color32 c = canvas.Get(x, y);
                    if (c.r == Yellow.r && c.g == Yellow.g && c.b == Yellow.b && y > ly + 3 * sc)
                        canvas.Set(x, y, C(0xff9800));
                }
            canvas.TextCentered("A RETRO HORSE RACING GAME", W / 2, ly + 34, 1, White, Ink);

            // side view horse galloping on wheels
            float legs = Time.time * 14f;
            canvas.BlendEllipse(W / 2f, 135, 40, 4, C(0x000000), 0.4f);
            HorseDrawer.DrawSide(canvas, W / 2f - 6, 134, 1.0f, legs, Time.time);

            // controls
            int cy = 144;
            canvas.BlendRect(W / 2 - 110, cy - 4, 220, 40, Ink, 0.6f);
            canvas.TextOutline("W  ACCELERATE", W / 2 - 104, cy, 1, White, Ink);
            canvas.TextOutline("S  BRAKE", W / 2 - 104, cy + 10, 1, White, Ink);
            canvas.TextOutline("A/D  STEER", W / 2 + 10, cy, 1, White, Ink);
            canvas.TextOutline("SPACE  JUMP", W / 2 + 10, cy + 10, 1, White, Ink);
            canvas.TextCentered("H HORN  C CRT  R RESTART  BKSP MENU", W / 2, cy + 23, 1, C(0xb0a8c8), Ink);

            // best times
            string best = bestTimes.Count > 0 ? "BEST " + Records.Format(bestTimes[0]) : "NO RECORDS YET";
            canvas.TextCentered(best, W / 2, 190, 1, Cyan, Ink);

            if (Mathf.FloorToInt(Time.time * 2.5f) % 2 == 0)
                canvas.TextCentered("PRESS ENTER TO RACE", W / 2, 202, 1, Yellow, Ink);

            string ver = GameVersion;
            canvas.TextOutline(ver, W - 4 - canvas.TextWidth(ver, 1), H - 11, 1, C(0xb0a8c8), Ink);

            // clickable buttons (also on the M and ESC keys)
            DrawButton(musicButton, audioFx.MusicMuted ? "M  MUSIC OFF" : "M  MUSIC ON", audioFx.MusicMuted ? C(0xb0a8c8) : C(0x76ff03));
            DrawButton(exitButton, "ESC  EXIT", Red);
        }

        // title-screen buttons, in canvas pixels
        static readonly RectInt musicButton = new RectInt(4, 4, 84, 13);
        static readonly RectInt exitButton = new RectInt(4, 20, 84, 13);

        void DrawButton(RectInt b, string label, Color32 textCol)
        {
            canvas.BlendRect(b.x, b.y, b.width, b.height, Ink, 0.7f);
            canvas.RectOutline(b.x, b.y, b.width, b.height, C(0x7e57c2));
            canvas.TextOutline(label, b.x + 4, b.y + 3, 1, textCol, Ink);
        }

        void HandleClick(Vector2 guiPos)
        {
            if (state != State.Title || canvasRect.width <= 0) return;
            int x = Mathf.FloorToInt((guiPos.x - canvasRect.x) / canvasRect.width * W);
            int y = Mathf.FloorToInt((guiPos.y - canvasRect.y) / canvasRect.height * H);
            var p = new Vector2Int(x, y);
            if (musicButton.Contains(p)) audioFx.ToggleMusic();
            else if (exitButton.Contains(p)) QuitGame();
        }

        Rect canvasRect;

        void OnGUI()
        {
            if (canvas == null) return;
            if (Event.current.type == EventType.MouseDown && Event.current.button == 0)
            {
                HandleClick(Event.current.mousePosition);
                Event.current.Use();
                return;
            }
            if (Event.current.type != EventType.Repaint) return;
            float scale = Mathf.Min(Screen.width / (float)W, Screen.height / (float)H);
            float w = W * scale, h = H * scale;
            Vector2 shake = fx.ShakeOffset() * scale;
            canvasRect = new Rect((Screen.width - w) / 2f, (Screen.height - h) / 2f, w, h);
            Rect r = new Rect(canvasRect.x + shake.x, canvasRect.y + shake.y, w, h);
            GUI.DrawTexture(r, canvas.Tex, ScaleMode.StretchToFill, false);
            if (crt) GUI.DrawTextureWithTexCoords(r, scanlines, new Rect(0, 0, 1, H));
        }

        void OnDestroy()
        {
            if (canvas != null && canvas.Tex != null) Destroy(canvas.Tex);
            if (scanlines != null) Destroy(scanlines);
        }
    }
}
