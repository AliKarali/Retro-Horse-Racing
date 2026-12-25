using System.Collections.Generic;
using UnityEngine;

namespace HorseRacer
{
    public enum GameMode { Arcade, Timegate, Career }

    /// <summary>
    /// HORSEPOWER — a pseudo-3D retro racer where you drive a horse that behaves like a car.
    /// Everything (graphics, audio, track) is generated in code; this one component runs the game.
    /// The code is split over RaceGame.cs (loop + renderer), RaceGame.Racers.cs (physics, abilities, AI)
    /// and RaceGame.Ui.cs (HUD and menus).
    /// </summary>
    public partial class RaceGame : MonoBehaviour
    {
        // ------------------------------------------------------------ screen / camera
        public const string GameVersion = "v0.2.0";
        public const int W = 384, H = 216, Horizon = H / 2;
        const float FieldOfView = 100f;
        const float CameraHeight = 1000f;
        const int DrawDistance = 300;
        const float FogDensity = 5f;
        float cameraDepth, playerZ;

        // ------------------------------------------------------------ driving model
        public const float MaxSpeed = Track.SegLen * 60f;  // 12000 world units/s = 240 km/h
        const float Accel = MaxSpeed / 5f;
        const float Braking = -MaxSpeed;
        const float Decel = -MaxSpeed / 5f;
        const float OffRoadDecel = -MaxSpeed / 2f;
        const float OffRoadLimit = MaxSpeed / 4f;
        const float Centrifugal = 0.3f;
        const float HorseHalfWidth = 0.15f;                // in road half-widths
        const float JumpVelocity = 1560f;
        const float RampVelocity = 1750f;
        const float Gravity = 3200f;

        enum State { Title, Countdown, Racing, Finished, Paused, Resuming }

        State state = State.Title;
        float stateTime;
        GameMode mode = GameMode.Arcade;
        int careerRace;

        Track track;
        PixelCanvas canvas;
        PixelBuffer scratch, racerBuf, iconBuf;
        Background[] backgrounds;
        Palette[] palettes;
        Effects fx;
        GameAudio audioFx;
        Texture2D scanlines;
        bool crt = true;

        float position, playerY;   // camera z and the road height under the player
        float cloudOff, farOff, nearOff;
        float raceTime, finalTime;
        int finishRank = -1;
        int lastCountdownBeep;
        int currentZone = -1;
        float zoneBanner;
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
            public Color32 GrassA, GrassB, RumbleA, RumbleB, RoadA, RoadB, Lane, OuterA, OuterB, SandA, SandB, Foam, WaterA, WaterB, Fog, AbyssA, AbyssB;
            public bool Beach;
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
            track.BuildArcade();
            backgrounds = Backgrounds.Build(W, Horizon);
            BuildPalettes();

            canvas = new PixelCanvas(W, H);
            scratch = new PixelBuffer(W, H);
            racerBuf = new PixelBuffer(RacerBufW, RacerBufH);
            iconBuf = new PixelBuffer(160, 100);
            fx = new Effects();

            audioFx = gameObject.AddComponent<GameAudio>();
            audioFx.Init();

            scanlines = new Texture2D(1, 2, TextureFormat.RGBA32, false);
            scanlines.filterMode = FilterMode.Point;
            scanlines.wrapMode = TextureWrapMode.Repeat;
            scanlines.SetPixels32(new[] { new Color32(0, 0, 0, 60), new Color32(0, 0, 0, 0) });
            scanlines.Apply();

            crt = Progress.Crt;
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

        static Palette P(int grassA, int grassB, int rumbleA, int rumbleB, int roadA, int roadB, int lane, int outerA, int outerB, int fog)
        {
            return new Palette
            {
                GrassA = C(grassA), GrassB = C(grassB), RumbleA = C(rumbleA), RumbleB = C(rumbleB),
                RoadA = C(roadA), RoadB = C(roadB), Lane = C(lane), OuterA = C(outerA), OuterB = C(outerB), Fog = C(fog),
                AbyssA = C(0x07021a), AbyssB = C(0x0d0428)
            };
        }

        void BuildPalettes()
        {
            palettes = new Palette[Regions.Count];
            palettes[Regions.SunsetCity] = P(0x1f9a2a, 0x178a22, 0xe53935, 0xffffff, 0x6b6b70, 0x66666b, 0xffffff, 0x9e9aa8, 0x8f8b99, 0xf08a5a);
            palettes[Regions.WhisperForest] = P(0x1c8a2a, 0x167a22, 0x795548, 0xeeeeee, 0x606060, 0x5a5a5a, 0xf5f5f5, 0x0f4d1c, 0x0c4418, 0xc4e2f7);
            var beach = P(0x2aa63a, 0x24983a, 0x1e88e5, 0xffffff, 0x707070, 0x6a6a6a, 0xffffff, 0, 0, 0xd8f1ff);
            beach.SandA = C(0xf2d98d); beach.SandB = C(0xe8cd7f); beach.Foam = C(0xffffff); beach.WaterA = C(0x1e88e5); beach.WaterB = C(0x1976d2);
            beach.Beach = true;
            palettes[Regions.SunnyBeach] = beach;
            palettes[Regions.Desert] = P(0xe0b26a, 0xd6a65e, 0xc62828, 0xffffff, 0x8a7a68, 0x857563, 0xfff3e0, 0xc98f4a, 0xbf8642, 0xffe2a8);
            palettes[Regions.DeadForest] = P(0x3b3a2e, 0x34332a, 0x6d5f7a, 0xbdb5c8, 0x4a4850, 0x45434b, 0xbdb5c8, 0x1c1822, 0x19161e, 0x8f8396);
            palettes[Regions.Facility] = P(0x5a5a55, 0x55554f, 0xfdd835, 0x212121, 0x7a7a7a, 0x757575, 0xfdd835, 0x3a403c, 0x353a36, 0xcfcba6);
            palettes[Regions.NeonCity] = P(0x120a20, 0x160c28, 0xff2bd6, 0x18ffff, 0x1e1830, 0x1a1428, 0x18ffff, 0x0c0618, 0x0a0514, 0x4a0e5c);
            palettes[Regions.Kingdom] = P(0x3a9a3a, 0x348e34, 0x1565c0, 0xffd54f, 0x8d7b68, 0x86745f, 0xf5e6c8, 0x2f7d32, 0x2a722d, 0xeef8ff);
            palettes[Regions.Space] = P(0x4a4a58, 0x44444f, 0x7c4dff, 0x18ffff, 0x2a2a3a, 0x262634, 0x18ffff, 0x2e2e3a, 0x2a2a35, 0x1a1440);
            palettes[Regions.Mountains] = P(0xe8f0f8, 0xdde8f2, 0xc62828, 0xffffff, 0x6a6e75, 0x656970, 0xffffff, 0x1d4d32, 0x194429, 0xe8f5ff);
        }

        static Color32 C(int hex) { return PixelBuffer.C(hex); }

        // ------------------------------------------------------------ state changes
        void GoToTitle()
        {
            state = State.Title;
            stateTime = 0;
            menu = Menu.Main;
            focus = 0;
            track = new Track();
            track.BuildArcade();
            mode = GameMode.Arcade;
            SetupRacers(false);
            fx.Clear();
            bestTimes = Records.Load();
        }

        void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void StartRace(GameMode m, int race)
        {
            mode = m;
            careerRace = race;
            track = new Track();
            switch (m)
            {
                case GameMode.Arcade: track.BuildArcade(); break;
                case GameMode.Timegate: track.BuildTimegate(); break;
                default: track.BuildCareer(race); break;
            }
            SetupRacers(m == GameMode.Career);
            raceTime = 0; finalTime = 0; finishRank = -1;
            currentZone = -1; zoneBanner = 0;
            projectileBeep = 0;
            timeLeft = TimegateStartTime; nextCheckpoint = 0; checkpointBanner = 0;
            resultWon = false; unlockedHorse = -1; newBestDistance = false;
            fx.Clear();
            state = State.Countdown;
            stateTime = 0;
            lastCountdownBeep = -1;
            HorseDef h = player.Horse;
            audioFx.SetEngineCharacter(h.Ability == Ability.Tank ? 0.55f : 1f);
        }

        void RestartRace() { StartRace(mode, careerRace); }

        float HorseGroundY() { return H - 8; }

        // ------------------------------------------------------------ main loop
        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            stateTime += dt;
            mouseMoved = (mouseCanvas - lastMouse).sqrMagnitude > 0.25f;
            lastMouse = mouseCanvas;

            if (GameInput.ToggleCrt) { crt = !crt; Progress.Crt = crt; }
            if (GameInput.ToggleMusic) audioFx.ToggleMusic();

            switch (state)
            {
                case State.Title:
                    UpdateAttract(dt);
                    break;

                case State.Countdown:
                    {
                        UpdateCountdownRevs(dt);
                        int beep = Mathf.FloorToInt(stateTime);
                        if (beep != lastCountdownBeep && beep < 3) { lastCountdownBeep = beep; audioFx.Beep(); }
                        if (stateTime >= 3f)
                        {
                            state = State.Racing; stateTime = 0;
                            audioFx.Go();
                        }
                        if (GameInput.Pause) Pause();
                        break;
                    }

                case State.Racing:
                    raceTime += dt;
                    UpdateRace(dt);
                    if (state == State.Racing && GameInput.Pause) Pause();
                    break;

                case State.Finished:
                    UpdateRace(dt);
                    break;

                case State.Paused:
                    if (GameInput.Pause)
                    {
                        if (pauseSettings) pauseSettings = false;
                        else Resume();
                    }
                    break;

                case State.Resuming:
                    {
                        int beep = Mathf.FloorToInt(stateTime);
                        if (beep != lastCountdownBeep && beep < 3) { lastCountdownBeep = beep; audioFx.Beep(); }
                        if (stateTime >= 3f)
                        {
                            state = pausedFrom;
                            stateTime = pausedStateTime;
                            if (state == State.Racing) audioFx.Go();
                        }
                        break;
                    }
            }

            bool inRace = state == State.Countdown || state == State.Racing || state == State.Finished;
            if (inRace)
            {
                if (GameInput.Back) GoToTitle();
                else if (GameInput.Restart) RestartRace();
                if (GameInput.Horn) audioFx.Horn();
            }

            UpdateAudio();

            bool frozen = state == State.Paused || state == State.Resuming;
            if (!frozen)
            {
                fx.Update(dt);
                if (zoneBanner > 0) zoneBanner -= dt;
                if (checkpointBanner > 0) checkpointBanner -= dt;
            }

            Cursor.visible = state == State.Title || state == State.Paused || (state == State.Finished && stateTime > 1f);
            Render();
            clickPending = false;
        }

        void UpdateAudio()
        {
            bool live = state == State.Countdown || state == State.Racing || state == State.Finished;
            float speedPct = player.Speed / MaxSpeed;
            float character = player.Horse.Ability == Ability.Tank ? 0.55f : (player.Ship ? 1.8f : 1f);
            audioFx.SetEngineCharacter(character);
            audioFx.SetEngine(Mathf.Min(speedPct, 1f), player.ThrottleHeld ? 1f : 0f, live);
            bool racing = state == State.Racing && player.State == RState.Driving;
            bool steering = GameInput.Left || GameInput.Right;
            float curveAmt = Mathf.Abs(track.Find(player.Z).Curve);
            float screech = (racing && steering && !player.Airborne && !player.Ship && speedPct > 0.55f)
                ? (speedPct - 0.55f) * 2.2f * (0.35f + curveAmt / 6f) : 0f;
            if (state == State.Finished && player.Speed > MaxSpeed * 0.2f) screech = 0.5f; // braking skid
            if (!live) screech = 0;
            audioFx.SetScreech(screech);
            bool offroad = Mathf.Abs(player.X) > 1f && !player.Airborne && !player.Ship && live && player.State == RState.Driving;
            audioFx.SetRumble(offroad ? speedPct * 1.5f : 0f);
            audioFx.SetGrind(live && player.Grinding > 0 ? 1f : 0f);
        }

        void Pause()
        {
            pausedFrom = state;
            pausedStateTime = stateTime;
            state = State.Paused;
            stateTime = 0;
            pauseSettings = false;
            focus = 0;
        }

        void Resume()
        {
            state = State.Resuming;
            stateTime = 0;
            lastCountdownBeep = -1;
        }

        void UpdateAttract(float dt)
        {
            player.Speed = MaxSpeed * 0.5f;
            Segment seg = track.Find(player.Z);
            float target = Mathf.Sin(Time.time * 0.3f) * 0.4f - seg.Curve * 0.05f;
            player.X = Mathf.Lerp(player.X, target, dt);
            float old = player.Z;
            player.Z += player.Speed * dt;
            if (player.Z > track.FinishZ - 3000) player.Z = playerZ;
            UpdateParallax(seg, Mathf.Max(0, player.Z - old));
            player.LegPhase += dt * 14f;
        }

        void UpdateParallax(Segment seg, float moved)
        {
            float k = moved / Track.SegLen;
            cloudOff += 0.0006f * seg.Curve * k;
            farOff += 0.0012f * seg.Curve * k;
            nearOff += 0.0024f * seg.Curve * k;
            cloudOff += Time.deltaTime * 0.002f; // gentle wind
        }

        // ------------------------------------------------------------ rendering
        static float ExpFog(float d, float density) { return 1f / Mathf.Exp(d * d * density); }

        void Render()
        {
            position = player.Z - playerZ;
            if (position < 0) position = 0;
            Segment baseSeg = track.Find(position);
            Segment playerSeg = track.Find(player.Z);
            float playerPercent = (player.Z % Track.SegLen) / Track.SegLen;
            playerY = Mathf.Lerp(playerSeg.Y1, playerSeg.Y2, playerPercent);

            // ---- background with cross-fade between zones
            int zone = playerSeg.Zone, zoneIdx = playerSeg.ZoneIdx;
            Backgrounds.Draw(canvas, backgrounds[zone], cloudOff, farOff, nearOff, Horizon);
            if (zoneIdx + 1 < track.ZoneStart.Count)
            {
                int dist = track.ZoneStart[zoneIdx + 1] - playerSeg.Index;
                const int blendLen = 120;
                if (dist < blendLen)
                {
                    float t = 1f - dist / (float)blendLen;
                    Backgrounds.Draw(scratch, backgrounds[track.ZoneRegion[zoneIdx + 1]], cloudOff, farOff, nearOff, Horizon);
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

                float camX = player.X * Track.RoadWidth;
                float camY = playerY + CameraHeight;
                Project(s.Z1, s.Y1, camX - x, camY, out s.SX1, out s.SY1, out s.SW1, out s.Scale1);
                Project(s.Z2, s.Y2, camX - x - dx, camY, out s.SX2, out s.SY2, out s.SW2, out s.Scale2);
                x += dx;
                dx += s.Curve;

                if (s.Z1 - position <= cameraDepth || s.SY2 >= s.SY1 || s.SY2 >= maxy) continue;
                DrawSegment(s, maxy);
                maxy = s.SY2;
            }

            // ---- sprites, opponents, missiles and the player (back to front)
            bool showRacers = state != State.Title;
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
                    if (showRacers) DrawMissilesIn(s);
                }
                if (!showRacers) continue;
                if (s == playerSeg)
                {
                    DrawRacersIn(s, player.Z, float.MaxValue);
                    DrawPlayer();
                    DrawRacersIn(s, float.MinValue, player.Z);
                }
                else DrawRacersIn(s, float.MinValue, float.MaxValue);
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

        /// <summary>Screen position of a point on the road (from this frame's projection). False when off screen.</summary>
        bool ScreenPos(float z, float laneX, out Vector2 p, out float scale, out float clip)
        {
            p = Vector2.zero; scale = 0; clip = H;
            Segment s = track.Find(z);
            int n = s.Index - track.Find(position).Index;
            if (n <= 0 || n >= DrawDistance || s.Scale1 <= 0 || s.Scale2 <= 0) return false;
            float t = Mathf.Clamp01((z - s.Z1) / Track.SegLen);
            scale = Mathf.Lerp(s.Scale1, s.Scale2, t);
            float cx = Mathf.Lerp(s.SX1, s.SX2, t);
            float y = Mathf.Lerp(s.SY1, s.SY2, t);
            p = new Vector2(cx + scale * laneX * Track.RoadWidth * W / 2f, y);
            clip = s.Clip;
            return true;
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
            Color32 abyss = Fogged(s.Alt ? p.AbyssA : p.AbyssB, p.Fog, f * 0.5f);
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

                if (s.Gap)
                {
                    // the missing bridge section: nothing but the glowing city far below
                    canvas.HLine(0, W - 1, y, abyss);
                    if (((y + s.Index) & 3) == 0)
                    {
                        Span(y, cx - 1.3f * w, cx - 1.25f * w, rumble);
                        Span(y, cx + 1.25f * w, cx + 1.3f * w, rumble);
                    }
                    continue;
                }
                if (s.Bridge)
                {
                    canvas.HLine(0, W - 1, y, abyss);
                    float rail = w * 0.16f;
                    Span(y, cx - w - rail, cx - w, rumble);
                    Span(y, cx + w, cx + w + rail, rumble);
                    Span(y, cx - w, cx + w, road);
                    if (s.Ramp)
                        for (float k = -1; k < 1; k += 0.25f) Span(y, cx + k * w, cx + (k + 0.125f) * w, Fogged(C(0xffb300), p.Fog, f));
                    else if (s.Alt) LaneLines(y, cx, w, lane);
                    continue;
                }

                canvas.HLine(0, W - 1, y, grass);
                if (p.Beach)
                {
                    Span(y, -1, cx - 1.62f * w, water);
                    Span(y, cx - 1.62f * w, cx - 1.52f * w, foam);
                    Span(y, cx - 1.52f * w, cx - w, sand);
                }
                else
                {
                    Span(y, -1, cx - 1.6f * w, outer);
                    Span(y, cx + 1.6f * w, W + 1, outer);
                }

                float rw = w * 0.12f;
                Span(y, cx - w - rw, cx - w, rumble);
                Span(y, cx + w, cx + w + rw, rumble);
                Span(y, cx - w, cx + w, road);

                if (s.Checker || s.Checkpoint)
                {
                    float sq = 2f * w / 12f;
                    int x0 = Mathf.Max(0, Mathf.RoundToInt(cx - w)), x1 = Mathf.Min(W, Mathf.RoundToInt(cx + w));
                    int row = y * W;
                    Color32 c2 = s.Checkpoint ? Fogged(C(0x2e7d32), p.Fog, f) : black;
                    for (int xx = x0; xx < x1; xx++)
                    {
                        int k = Mathf.FloorToInt((xx - (cx - w)) / sq) + s.Index;
                        canvas.Px[row + xx] = (k & 1) == 0 ? white : c2;
                    }
                }
                else if (s.Alt) LaneLines(y, cx, w, lane);
            }
        }

        void LaneLines(int y, float cx, float w, Color32 lane)
        {
            float lw = Mathf.Max(0.5f, w * 0.025f);
            for (int k = 1; k < Track.Lanes; k++)
            {
                float lx = cx - w + k * 2f * w / Track.Lanes;
                Span(y, lx - lw, lx + lw, lane);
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

        HorsePose PoseOf(Racer r, float alpha)
        {
            return new HorsePose
            {
                LegPhase = r.LegPhase,
                SpeedPct = Mathf.Min(1f, r.Speed / MaxSpeed),
                Steer = r.SteerVis,
                Braking = r.BrakeHeld && r.Speed > 0,
                Time = Time.time + r.TimeOffset,
                Soot = r.Soot,
                Alpha = alpha,
                Ship = r.ShipT,
                Boosting = r.Boosting,
                Charging = r.Charging,
                Armor = r.Armor
            };
        }

        float RacerAlpha(Racer r)
        {
            if (r.State == RState.Crashed) return (Mathf.FloorToInt(r.StateTime * 12f) % 2 == 0) ? 1f : 0.35f;
            if (r.Ghost) return 0.3f + 0.7f * (0.5f + 0.5f * Mathf.Sin(Time.time * 18f)); // overlapping another horse
            if (r.Invuln > 0) return (Mathf.FloorToInt(r.Invuln * 14f) % 2 == 0) ? 1f : 0.45f;
            return 1f;
        }

        bool Exploding(Racer r) { return r.State == RState.Crashed && r.StateTime < CrashBoomTime(r); }

        void DrawPlayer()
        {
            float pxPerUnit = W / 2f / CameraHeight; // scale at the player's depth
            float ground = HorseGroundY();
            float lift = player.JumpY * pxPerUnit * 0.6f + player.ShipT * 14f; // visual arc (collision uses world units)

            // shadow on the road
            if (player.State != RState.Falling)
            {
                float sh = Mathf.Clamp01(1f - player.JumpY / 900f) * (1f - player.ShipT * 0.4f);
                canvas.BlendEllipse(W / 2f, ground + 1, 24 * sh, 5 * sh, C(0x000000), 0.35f);
            }

            if (Exploding(player)) return; // blown up!

            var pose = PoseOf(player, RacerAlpha(player));
            // slight sideways shake on bumps when off-road
            float shakeX = (Mathf.Abs(player.X) > 1f && !player.Airborne && !player.Ship && player.Speed > 0) ? Random.Range(-1f, 1f) * pose.SpeedPct * 2f : 0;
            if (player.Grinding > 0) shakeX += Random.Range(-1f, 1f);
            player.ExhaustPos = HorseDrawer.DrawRear(canvas, W / 2f + shakeX, ground - lift, 1.15f, pose, player.Horse);
        }

        // opponent horses are painted into an offscreen buffer at "player size", then scaled like any sprite
        const int RacerBufW = 128, RacerBufH = 118;

        void DrawRacersIn(Segment s, float zMin, float zMax)
        {
            foreach (var r in racers)
            {
                if (r.IsPlayer) continue;
                if (r.Z < s.Z1 || r.Z >= s.Z2 || r.Z < zMin || r.Z >= zMax) continue;
                DrawOpponent(r, s);
            }
        }

        void DrawOpponent(Racer r, Segment s)
        {
            if (Exploding(r)) return;
            Vector2 p; float scale, clip;
            if (!ScreenPos(r.Z, r.X, out p, out scale, out clip)) return;

            racerBuf.Clear(new Color32(0, 0, 0, 0));
            float ground = RacerBufH - 4;
            HorseDrawer.DrawRear(racerBuf, RacerBufW / 2f, ground, 1.15f, PoseOf(r, 1f), r.Horse);

            float pxPerUnit = W / 2f / CameraHeight;
            float worldW = RacerBufW / pxPerUnit;
            float dw = worldW * scale * W / 2f;
            float dh = dw * RacerBufH / RacerBufW;
            float lift = (r.JumpY * 0.6f) * scale * W / 2f + r.ShipT * 14f * dw / RacerBufW;
            float groundOff = 4f * dh / RacerBufH;
            // fallen into a gap: let it sink below the deck without clipping it away
            float clipY = r.State == RState.Falling ? H : clip;
            if (r.State != RState.Falling) canvas.BlendEllipse(p.x, p.y, 24 * dw / RacerBufW, 5 * dw / RacerBufW, C(0x000000), 0.3f);
            canvas.DrawSprite(racerBuf, p.x - dw / 2f, p.y - dh + groundOff - lift, dw, dh, clipY, 1f - s.Fog, palettes[s.Zone].Fog, false, RacerAlpha(r));
        }

        void DrawMissilesIn(Segment s)
        {
            foreach (var m in missiles)
            {
                if (m.Z < s.Z1 || m.Z >= s.Z2) continue;
                Vector2 p; float scale, clip;
                if (!ScreenPos(m.Z, m.X, out p, out scale, out clip)) continue;
                SpriteDef def = m.Bullet ? Sprites.Bullet : Sprites.Missile;
                float dw = Mathf.Max(def.WorldW * scale * W / 2f, m.Bullet ? 2f : 1f);
                float y = p.y - (m.Bullet ? 220f : 160f) * scale * H / 2f;
                canvas.BlendEllipse(p.x, y, dw * 1.2f, dw * 0.8f, m.Bullet ? C(0xfff176) : C(0xff9800), 0.4f);
                canvas.DrawSprite(def.Img, p.x - dw / 2f, y - dw / 2f, dw, dw, clip, 0, default(Color32));
            }
        }

        // ------------------------------------------------------------ mouse
        Rect canvasRect;
        Vector2 mouseCanvas = new Vector2(-1, -1), lastMouse;
        bool mouseMoved, clickPending, mouseHeld;

        void OnGUI()
        {
            if (canvas == null) return;
            Event e = Event.current;
            if (canvasRect.width > 0)
            {
                Vector2 mp = e.mousePosition;
                mouseCanvas = new Vector2((mp.x - canvasRect.x) / canvasRect.width * W, (mp.y - canvasRect.y) / canvasRect.height * H);
            }
            if (e.type == EventType.MouseDown && e.button == 0)
            {
                clickPending = true;
                mouseHeld = true;
                e.Use();
                return;
            }
            if (e.type == EventType.MouseUp && e.button == 0)
            {
                mouseHeld = false;
                dragSlider = -1;
                e.Use();
                return;
            }
            if (e.type != EventType.Repaint) return;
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
