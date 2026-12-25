using System.Collections.Generic;
using UnityEngine;

namespace HorseRacer
{
    public partial class RaceGame
    {
        enum Menu { Main, Horses, Career, Settings }

        Menu menu = Menu.Main;
        int focus, itemCount, lastItemCount;
        int horseBrowse = -1;
        int dragSlider = -1;
        State pausedFrom;
        float pausedStateTime;
        bool pauseSettings;
        bool confirmPressed;

        static readonly Color32 White = PixelBuffer.C(0xffffff);
        static readonly Color32 Ink = PixelBuffer.C(0x14101e);
        static readonly Color32 Yellow = PixelBuffer.C(0xffd54f);
        static readonly Color32 Red = PixelBuffer.C(0xff5252);
        static readonly Color32 Cyan = PixelBuffer.C(0x4dd0e1);
        static readonly Color32 Green = PixelBuffer.C(0x76ff03);
        static readonly Color32 Grey = PixelBuffer.C(0x8a84a0);
        static readonly Color32 Lilac = PixelBuffer.C(0xb0a8c8);
        static readonly Color32 Purple = PixelBuffer.C(0x7e57c2);

        // ------------------------------------------------------------ immediate-mode widgets

        /// <summary>Call once per frame before drawing a menu: keyboard moves the focus between its items.</summary>
        void BeginMenu()
        {
            lastItemCount = itemCount;
            itemCount = 0;
            confirmPressed = GameInput.Confirm;
            if (lastItemCount > 0)
            {
                if (GameInput.MenuUp) { focus = (focus - 1 + lastItemCount) % lastItemCount; audioFx.Click(); }
                if (GameInput.MenuDown) { focus = (focus + 1) % lastItemCount; audioFx.Click(); }
                if (focus >= lastItemCount) focus = 0;
            }
        }

        bool Hover(RectInt r)
        {
            return mouseCanvas.x >= r.x && mouseCanvas.x < r.x + r.width && mouseCanvas.y >= r.y && mouseCanvas.y < r.y + r.height;
        }

        bool Button(RectInt r, string label, Color32 textCol, bool enabled = true)
        {
            int id = itemCount++;
            bool hover = Hover(r);
            if (hover && mouseMoved) focus = id;
            bool focused = focus == id;

            canvas.BlendRect(r.x, r.y, r.width, r.height, Ink, focused ? 0.85f : 0.65f);
            canvas.RectOutline(r.x, r.y, r.width, r.height, focused ? Yellow : Purple);
            if (focused) canvas.RectOutline(r.x - 1, r.y - 1, r.width + 2, r.height + 2, Ink);
            Color32 tc = enabled ? (focused ? Yellow : textCol) : Grey;
            int tw = canvas.TextWidth(label, 1);
            canvas.TextOutline(label, r.x + r.width / 2 - tw / 2, r.y + r.height / 2 - 3, 1, tc, Ink);
            if (focused && Mathf.FloorToInt(Time.unscaledTime * 3f) % 2 == 0)
                canvas.TextOutline(">", r.x - 9, r.y + r.height / 2 - 3, 1, Yellow, Ink);

            bool activate = enabled && ((clickPending && hover) || (focused && confirmPressed));
            if (activate)
            {
                clickPending = false;
                confirmPressed = false;
                audioFx.Click();
            }
            return activate;
        }

        float Slider(RectInt r, string label, float value)
        {
            int id = itemCount++;
            bool hover = Hover(new RectInt(r.x - 4, r.y - 4, r.width + 8, r.height + 8));
            if (hover && mouseMoved) focus = id;
            bool focused = focus == id;

            if (clickPending && hover) { dragSlider = id; clickPending = false; }
            if (dragSlider == id && mouseHeld) value = Mathf.Clamp01((mouseCanvas.x - r.x) / r.width);
            if (focused)
            {
                if (GameInput.MenuLeft) value = Mathf.Clamp01(Mathf.Round(value * 10f - 1f) / 10f);
                if (GameInput.MenuRight) value = Mathf.Clamp01(Mathf.Round(value * 10f + 1f) / 10f);
            }

            canvas.TextOutline(label, r.x - 76, r.y + r.height / 2 - 3, 1, focused ? Yellow : White, Ink);
            canvas.FillRect(r.x - 1, r.y - 1, r.width + 2, r.height + 2, Ink);
            canvas.FillRect(r.x, r.y, r.width, r.height, C(0x3a3348));
            canvas.FillRect(r.x, r.y, Mathf.RoundToInt(r.width * value), r.height, focused ? Yellow : Cyan);
            int hx = r.x + Mathf.RoundToInt(r.width * value);
            canvas.FillRect(hx - 2, r.y - 3, 5, r.height + 6, White);
            canvas.RectOutline(hx - 3, r.y - 4, 7, r.height + 8, Ink);
            string pct = Mathf.RoundToInt(value * 100f) + "%";
            canvas.TextOutline(pct, r.x + r.width + 8, r.y + r.height / 2 - 3, 1, White, Ink);
            if (focused) canvas.TextOutline(">", r.x - 86, r.y + r.height / 2 - 3, 1, Yellow, Ink);
            return value;
        }

        void Panel(int x, int y, int w, int h)
        {
            canvas.BlendRect(x, y, w, h, Ink, 0.82f);
            canvas.RectOutline(x, y, w, h, Yellow);
            canvas.RectOutline(x + 2, y + 2, w - 4, h - 4, Purple);
        }

        static List<string> Wrap(string text, int maxChars)
        {
            var lines = new List<string>();
            string line = "";
            foreach (string word in text.Split(' '))
            {
                if (line.Length > 0 && line.Length + 1 + word.Length > maxChars) { lines.Add(line); line = word; }
                else line = line.Length == 0 ? word : line + " " + word;
            }
            if (line.Length > 0) lines.Add(line);
            return lines;
        }

        void TextBlock(string text, int x, int y, int maxChars, Color32 col, bool centered = false)
        {
            foreach (string l in Wrap(text, maxChars))
            {
                if (centered) canvas.TextCentered(l, x, y, 1, col, Ink);
                else canvas.TextOutline(l, x, y, 1, col, Ink);
                y += 10;
            }
        }

        /// <summary>Draws a horse's side view; locked horses are a dark silhouette.</summary>
        void HorsePortrait(HorseDef h, float cx, float by, float s, bool locked)
        {
            float legs = Time.time * 14f;
            canvas.BlendEllipse(cx, by + 1, 42 * s, 4 * s, C(0x000000), 0.4f);
            if (!locked)
            {
                HorseDrawer.DrawSide(canvas, cx - 6 * s, by, s, legs, Time.time, h);
                return;
            }
            // silhouette: draw into a scratch buffer, then stamp it in a single dark colour
            iconBuf.Clear(new Color32(0, 0, 0, 0));
            float bs = Mathf.Min(s, 1.4f);
            HorseDrawer.DrawSide(iconBuf, iconBuf.W / 2f, iconBuf.H - 6, bs, legs * 0.2f, Time.time, h);
            Color32 sil = C(0x0c0a14);
            int ox = Mathf.RoundToInt(cx - 6 * s - iconBuf.W / 2f), oy = Mathf.RoundToInt(by - (iconBuf.H - 6));
            for (int y = 0; y < iconBuf.H; y++)
                for (int x = 0; x < iconBuf.W; x++)
                    if (iconBuf.Px[y * iconBuf.W + x].a > 127) canvas.Set(ox + x, oy + y, sil);
            canvas.TextCentered("?", (int)cx, (int)(by - 40 * s), 3, Lilac, Ink);
        }

        // ------------------------------------------------------------ HUD

        void DrawHud()
        {
            switch (state)
            {
                case State.Title: DrawTitle(); return;
            }

            DrawRaceHud();

            if (state == State.Finished) DrawResults();
            else if (state == State.Paused) DrawPause();
            else if (state == State.Resuming)
            {
                canvas.BlendRect(0, 0, W, H, Ink, 0.35f);
                int n = 3 - Mathf.FloorToInt(stateTime);
                float local = stateTime - Mathf.Floor(stateTime);
                int sc = 7 + (int)((1 - local) * 3);
                canvas.TextCentered(n.ToString(), W / 2, 60 - sc * 3, sc, n == 1 ? Yellow : White, Ink);
                canvas.TextCentered("GET READY!", W / 2, 120, 1, Yellow, Ink);
            }
        }

        void DrawRaceHud()
        {
            float shownTime = state == State.Finished ? finalTime : raceTime;

            if (mode == GameMode.Timegate)
            {
                bool low = timeLeft < 6f && state == State.Racing;
                bool blink = low && Mathf.FloorToInt(Time.time * 4) % 2 == 0;
                canvas.TextOutline("TIME LEFT", 6, 5, 1, Yellow, Ink);
                canvas.TextOutline(Mathf.CeilToInt(Mathf.Max(0, timeLeft)).ToString(), 6, 14, 3, blink ? Red : White, Ink);

                string dist = DistanceKm(player.Z).ToString("0.00") + " KM";
                string best = "BEST " + Progress.TimegateBest.ToString("0.00") + " KM";
                canvas.TextOutline("DISTANCE", W - 6 - canvas.TextWidth("DISTANCE", 1), 5, 1, Yellow, Ink);
                canvas.TextOutline(dist, W - 6 - canvas.TextWidth(dist, 2), 14, 2, White, Ink);
                canvas.TextOutline(best, W - 6 - canvas.TextWidth(best, 1), 30, 1, Lilac, Ink);
                DrawCheckpointBar();
            }
            else
            {
                canvas.TextOutline("TIME", 6, 5, 1, Yellow, Ink);
                canvas.TextOutline(Records.Format(shownTime), 6, 14, 2, White, Ink);

                if (mode == GameMode.Arcade)
                {
                    string best = bestTimes.Count > 0 ? Records.Format(bestTimes[0]) : "--'--\"--";
                    int bw = canvas.TextWidth(best, 1);
                    canvas.TextOutline("BEST", W - 6 - canvas.TextWidth("BEST", 1), 5, 1, Yellow, Ink);
                    canvas.TextOutline(best, W - 6 - bw, 14, 1, White, Ink);
                }
                else if (opponent != null)
                {
                    bool ahead = player.Z >= opponent.Z;
                    string pos = ahead ? "1ST" : "2ND";
                    canvas.TextOutline("POS", W - 6 - canvas.TextWidth("POS", 1), 5, 1, Yellow, Ink);
                    canvas.TextOutline(pos, W - 6 - canvas.TextWidth(pos, 2), 14, 2, ahead ? Green : Red, Ink);
                    string vs = "VS " + opponent.Horse.Name;
                    if (vs.Length > 22) vs = vs.Substring(0, 22);
                    canvas.TextOutline(vs, W - 6 - canvas.TextWidth(vs, 1), 30, 1, Lilac, Ink);
                }
                DrawProgressBar();
            }

            DrawSpeedo();
            DrawAbilityHud();

            // zone banner
            if (zoneBanner > 0 && state != State.Countdown && currentZone >= 0 && currentZone < track.ZoneRegion.Count)
            {
                string name = backgrounds[track.ZoneRegion[currentZone]].Name;
                float slide = Mathf.Clamp01((3f - zoneBanner) * 4f) * Mathf.Clamp01(zoneBanner * 3f);
                int y = (int)Mathf.Lerp(-20, 44, slide);
                canvas.BlendRect(0, y - 3, W, 15, Ink, 0.55f);
                canvas.TextCentered(name, W / 2, y, 1, White, Ink);
            }

            if (checkpointBanner > 0)
            {
                int y = 58;
                canvas.TextCentered("CHECKPOINT!", W / 2, y, 2, Green, Ink);
                canvas.TextCentered("+" + Mathf.RoundToInt(checkpointBonus) + " SEC", W / 2, y + 18, 1, White, Ink);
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
                if (mode == GameMode.Career && opponent != null)
                    canvas.TextCentered("FIRST TO THE FINISH WINS", W / 2, 132, 1, White, Ink);
                if (mode == GameMode.Timegate)
                    canvas.TextCentered("REACH CHECKPOINTS FOR MORE TIME", W / 2, 132, 1, White, Ink);
            }
            else if (state == State.Racing && stateTime < 1f && raceTime < 1.2f)
            {
                canvas.TextCentered("GO!", W / 2, 50, 8, C(0x76ff03), Ink);
            }

            if (state == State.Racing || state == State.Finished)
            {
                if (player.State == RState.Crashed && player.StateTime < 1.2f && Mathf.FloorToInt(player.StateTime * 8) % 2 == 0)
                    canvas.TextCentered("KABOOM!", W / 2, 46, 4, C(0xff7043), Ink);
                if (player.State == RState.Falling)
                    canvas.TextCentered("TOO SLOW!", W / 2, 46, 4, C(0xff7043), Ink);
                if (player.Charging)
                {
                    int jx = Random.Range(-1, 2), jy = Random.Range(-1, 2);
                    canvas.TextCentered("AAAAAARGH!", W / 2 + jx, 80 + jy, 2, Yellow, Ink);
                }
                if (state == State.Racing) DrawProjectileWarning();
                if (opponent != null && state == State.Racing && opponent.State == RState.Driving)
                {
                    float d = opponent.Z - player.Z;
                    if (d < 0 && d > -30 * Track.SegLen)
                        canvas.TextCentered("<< " + opponent.Horse.Name + " BEHIND >>", W / 2, H - 22, 1, Lilac, Ink);
                }
            }
        }

        /// <summary>Flashing text plus an arrow on the lane the projectile is in: red if it is going to hit, yellow if it will miss.</summary>
        void DrawProjectileWarning()
        {
            float eta;
            Missile m = IncomingProjectile(out eta);
            bool drawn = m == null && GunDrawn();
            if (m == null && !drawn) return;

            bool bullet = drawn || m.Bullet;
            bool fromAhead = !drawn && m.Z > player.Z;
            float laneX = drawn ? opponent.X : m.X;
            bool onCourse = Mathf.Abs(laneX - player.X) < (m != null && m.Target != null ? 0.22f : 0.32f);
            Color32 col = onCourse ? Red : Yellow;

            if (Mathf.FloorToInt(Time.time * 8) % 2 == 0)
                canvas.TextCentered(bullet ? "! BULLET INCOMING !" : "! ROCKET INCOMING !", W / 2, 98, 2, col, Ink);

            // at the player's depth one road half-width is RoadWidth / CameraHeight half-screens
            int x = Mathf.RoundToInt(Mathf.Clamp(W / 2f + (laneX - player.X) * Track.RoadWidth / CameraHeight * W / 2f, 10, W - 10));
            if (fromAhead)
            {
                canvas.FillTriangle(x - 9, 118, x + 9, 118, x, 132, Ink);
                canvas.FillTriangle(x - 7, 119, x + 7, 119, x, 130, col);
            }
            else
            {
                canvas.FillTriangle(x - 9, H - 1, x + 9, H - 1, x, H - 15, Ink);
                canvas.FillTriangle(x - 7, H - 2, x + 7, H - 2, x, H - 13, col);
            }
        }

        /// <summary>The race overview: zones, the player (yellow, above) and the opponent (below).</summary>
        void DrawProgressBar()
        {
            int barX = W / 2 - 70, barY = 7, barW = 140;
            canvas.FillRect(barX - 1, barY - 1, barW + 2, 6, Ink);
            float finish = track.FinishZ;
            for (int z = 0; z < track.ZoneStart.Count; z++)
            {
                float a = track.ZoneStart[z] * Track.SegLen / finish;
                float b = z + 1 < track.ZoneStart.Count ? track.ZoneStart[z + 1] * Track.SegLen / finish : 1f;
                a = Mathf.Clamp01(a); b = Mathf.Clamp01(b);
                canvas.FillRect(barX + (int)(a * barW), barY, Mathf.Max(1, (int)((b - a) * barW)), 4, C(Regions.BarColors[track.ZoneRegion[z]]));
            }
            // bridges
            for (int i = 0; i < track.FinishIndex; i += 4)
                if (track.Segs[i].Gap) canvas.FillRect(barX + (int)(track.Segs[i].Z1 / finish * barW), barY, 1, 4, Ink);
            canvas.FillRect(barX + barW - 2, barY - 2, 3, 8, White);

            if (opponent != null)
            {
                float op = Mathf.Clamp01(opponent.Z / finish);
                int ox = barX + (int)(op * barW);
                Color32 oc = opponent.Horse.Coat;
                canvas.FillTriangle(ox, barY + 5, ox - 4, barY + 11, ox + 4, barY + 11, Ink);
                canvas.FillTriangle(ox, barY + 6, ox - 3, barY + 10, ox + 3, barY + 10, oc);
                canvas.FillRect(ox, barY - 1, 1, 6, oc);
                string tag = "CPU";
                canvas.TextOutline(tag, ox - canvas.TextWidth(tag, 1) / 2, barY + 13, 1, oc, Ink);
            }

            float prog = Mathf.Clamp01(player.Z / finish);
            int hx = barX + (int)(prog * barW);
            canvas.FillRect(hx - 1, barY - 2, 3, 8, Yellow);
            canvas.RectOutline(hx - 2, barY - 3, 5, 10, Ink);
        }

        void DrawCheckpointBar()
        {
            int barX = W / 2 - 60, barY = 7, barW = 120;
            canvas.FillRect(barX - 1, barY - 1, barW + 2, 6, Ink);
            float prevZ = nextCheckpoint == 0 ? 0 : track.Segs[track.Checkpoints[nextCheckpoint - 1]].Z1;
            float nextZ = nextCheckpoint < track.Checkpoints.Count ? track.Segs[track.Checkpoints[nextCheckpoint]].Z1 : track.FinishZ;
            float prog = Mathf.Clamp01((player.Z - prevZ) / Mathf.Max(1f, nextZ - prevZ));
            int region = track.Find(player.Z).Zone;
            canvas.FillRect(barX, barY, barW, 4, C(0x3a3348));
            canvas.FillRect(barX, barY, (int)(prog * barW), 4, C(Regions.BarColors[region]));
            canvas.FillRect(barX + barW - 2, barY - 2, 3, 8, Green);
            int hx = barX + (int)(prog * barW);
            canvas.FillRect(hx - 1, barY - 2, 3, 8, Yellow);
            canvas.RectOutline(hx - 2, barY - 3, 5, 10, Ink);
            canvas.TextCentered("CHECKPOINT " + (nextCheckpoint + 1), W / 2, barY + 9, 1, Lilac, Ink);
        }

        void DrawSpeedo()
        {
            float speedPct = player.Speed / MaxSpeed;
            int kmh = Mathf.RoundToInt(speedPct * 240f);
            string sp = kmh.ToString();
            int spW = canvas.TextWidth(sp, 3);
            canvas.TextOutline(sp, W - 34 - spW, H - 28, 3, player.Boosting ? C(0x40c4ff) : White, Ink);
            canvas.TextOutline("KM/H", W - 30, H - 14, 1, Yellow, Ink);
            float g = Mathf.Min(Mathf.Min(speedPct, 1f) * 5f, 4.999f);
            int gear = 1 + (int)g;
            canvas.TextOutline(player.Boosting ? "NITRO!" : "GEAR " + gear, W - 76, H - 38, 1, player.Boosting ? C(0x40c4ff) : Cyan, Ink);
            // rev bar
            for (int i = 0; i < 12; i++)
            {
                float rpm = g - (int)g;
                bool on = i < Mathf.RoundToInt(rpm * 12f) || (player.ThrottleHeld && i == 0);
                Color32 c = i < 7 ? C(0x66bb6a) : (i < 10 ? C(0xffca28) : C(0xef5350));
                canvas.FillRect(W - 76 + i * 6, H - 46, 5, 5, on ? c : C(0x3a3348));
            }
        }

        /// <summary>Bottom-left widget for the selected horse's special ability.</summary>
        void DrawAbilityHud()
        {
            int x = 6, y = H - 30;
            switch (player.Horse.Ability)
            {
                case Ability.Nitro:
                    {
                        canvas.TextOutline("NITRO", x, y - 10, 1, C(0x40c4ff), Ink);
                        int bw = 80, bh = 8;
                        canvas.FillRect(x - 1, y - 1, bw + 2, bh + 2, Ink);
                        canvas.FillRect(x, y, bw, bh, C(0x3a3348));
                        bool canLight = player.Fuel >= 0.3f || player.Boosting;
                        Color32 fc = player.Boosting ? C(0x40c4ff) : (canLight ? C(0x1e88e5) : C(0xef5350));
                        canvas.FillRect(x, y, Mathf.RoundToInt(bw * player.Fuel), bh, fc);
                        int mark = x + Mathf.RoundToInt(bw * 0.3f);
                        canvas.FillRect(mark, y - 2, 1, bh + 4, White);
                        string hint = player.Boosting ? "BOOSTING!" : (canLight ? "HOLD SPACE" : "RECHARGING");
                        canvas.TextOutline(hint, x, y + 11, 1, canLight ? White : Red, Ink);
                        break;
                    }
                case Ability.Armor:
                    canvas.TextOutline("ARMOR", x, y - 10, 1, Lilac, Ink);
                    for (int i = 0; i < 3; i++)
                    {
                        bool on = i < player.Armor;
                        canvas.FillRect(x + i * 14, y, 11, 9, Ink);
                        canvas.FillRect(x + i * 14 + 1, y + 1, 9, 7, on ? C(0x90a4ae) : C(0x3a3348));
                        if (on) canvas.FillRect(x + i * 14 + 2, y + 2, 3, 2, White);
                    }
                    canvas.TextOutline("WALLS = DEATH", x, y + 13, 1, Red, Ink);
                    break;
                case Ability.Saucer:
                    canvas.TextOutline(player.Ship ? "SAUCER MODE" : "HORSE MODE", x, y - 4, 1, player.Ship ? Green : Lilac, Ink);
                    canvas.TextOutline("SPACE: TRANSFORM", x, y + 7, 1, White, Ink);
                    break;
                case Ability.Tank:
                    {
                        bool ready = player.MissileCd <= 0;
                        canvas.TextOutline(ready ? "BILL READY" : "RELOADING", x, y - 4, 1, ready ? Green : Red, Ink);
                        int bw = 60;
                        canvas.FillRect(x - 1, y + 6, bw + 2, 5, Ink);
                        canvas.FillRect(x, y + 7, Mathf.RoundToInt(bw * (1f - Mathf.Clamp01(player.MissileCd / 1.2f))), 3, ready ? Green : Yellow);
                        canvas.TextOutline("SPACE: FIRE", x, y + 14, 1, White, Ink);
                        break;
                    }
                case Ability.Charge:
                    {
                        bool resting = player.ChargeCd > 0;
                        canvas.TextOutline(player.Charging ? "CHARGING!" : (resting ? "RESTING " + Mathf.CeilToInt(player.ChargeCd) : "CHARGES"), x, y - 8, 1, player.Charging ? Yellow : (resting ? Red : Green), Ink);
                        if (resting)
                        {
                            int bw = 56;
                            canvas.FillRect(x - 1, y + 3, bw + 2, 7, Ink);
                            canvas.FillRect(x, y + 4, Mathf.RoundToInt(bw * (1f - Mathf.Clamp01(player.ChargeCd / ChargeRest))), 5, Red);
                        }
                        else
                            for (int i = 0; i < MustangCharges; i++)
                            {
                                canvas.FillRect(x - 1 + i * 20, y + 2, 18, 9, Ink);
                                canvas.FillRect(x + i * 20, y + 3, 16, 7, i < player.Charges ? Green : C(0x3a3348));
                            }
                        canvas.TextOutline("SPACE: CHARGE", x, y + 14, 1, White, Ink);
                        break;
                    }
                case Ability.Gun:
                    canvas.TextOutline("NEXT SHOT " + Mathf.CeilToInt(player.ShotTimer), x, y + 7, 1, Lilac, Ink);
                    break;
                case Ability.SpeedBomb:
                    {
                        float fuse = MaxSpeed * 180f / 240f;
                        bool danger = player.ToxicArmed && player.Speed < fuse * 1.12f;
                        if (player.ToxicArmed)
                        {
                            bool blink = !danger || Mathf.FloorToInt(Time.time * 8) % 2 == 0;
                            if (blink) canvas.TextOutline(danger ? "SLOW = BOOM!" : "ARMED", x, y - 4, 1, Red, Ink);
                        }
                        else canvas.TextOutline("SAFE", x, y - 4, 1, Green, Ink);
                        canvas.TextOutline("KEEP ABOVE 180", x, y + 7, 1, White, Ink);
                        break;
                    }
                case Ability.QuickRecovery:
                    canvas.TextOutline("UNDEAD", x, y + 7, 1, C(0x9fb38a), Ink);
                    break;
            }
        }

        // ------------------------------------------------------------ results

        void DrawResults()
        {
            float t = Mathf.Clamp01(stateTime * 2f);
            int pw = 236, ph = 168;
            int px = W / 2 - pw / 2, py = (int)Mathf.Lerp(-ph, H / 2 - ph / 2, t);
            Panel(px, py, pw, ph);
            bool active = stateTime > 1.2f;
            if (active) BeginMenu(); else { itemCount = 0; confirmPressed = false; }

            int by = py + ph - 20;
            if (mode == GameMode.Arcade)
            {
                canvas.TextCentered("FINISH!", W / 2, py + 8, 3, Yellow, Ink);
                canvas.TextCentered("YOUR TIME", W / 2, py + 32, 1, Cyan, Ink);
                canvas.TextCentered(Records.Format(finalTime), W / 2, py + 42, 2, White, Ink);
                if (finishRank == 0 && Mathf.FloorToInt(stateTime * 4) % 2 == 0)
                    canvas.TextCentered("NEW RECORD!", W / 2, py + 60, 1, Red, Ink);
                canvas.TextCentered("BEST TIMES", W / 2, py + 72, 1, Yellow, Ink);
                for (int i = 0; i < 5; i++)
                {
                    string line = (i + 1) + ". " + (i < bestTimes.Count ? Records.Format(bestTimes[i]) : "--'--\"--");
                    bool mine = i == finishRank;
                    canvas.TextCentered(line, W / 2, py + 83 + i * 10, 1, mine ? C(0x76ff03) : White, Ink);
                }
                if (Button(new RectInt(W / 2 - 104, by, 96, 13), "RACE AGAIN", White, active)) RestartRace();
                if (Button(new RectInt(W / 2 + 8, by, 96, 13), "MAIN MENU", White, active)) GoToTitle();
            }
            else if (mode == GameMode.Timegate)
            {
                canvas.TextCentered(resultWon ? "END OF THE ROAD!" : "TIME UP!", W / 2, py + 8, resultWon ? 2 : 3, Yellow, Ink);
                canvas.TextCentered("DISTANCE", W / 2, py + 36, 1, Cyan, Ink);
                canvas.TextCentered(DistanceKm(player.Z).ToString("0.00") + " KM", W / 2, py + 46, 2, White, Ink);
                if (newBestDistance && Mathf.FloorToInt(stateTime * 4) % 2 == 0)
                    canvas.TextCentered("NEW BEST!", W / 2, py + 64, 1, Red, Ink);
                canvas.TextCentered("BEST " + Progress.TimegateBest.ToString("0.00") + " KM", W / 2, py + 78, 1, Lilac, Ink);
                canvas.TextCentered("CHECKPOINTS  " + nextCheckpoint, W / 2, py + 92, 1, White, Ink);
                canvas.TextCentered("TIME DRIVEN  " + Records.Format(finalTime), W / 2, py + 104, 1, White, Ink);
                if (Button(new RectInt(W / 2 - 104, by, 96, 13), "RACE AGAIN", White, active)) RestartRace();
                if (Button(new RectInt(W / 2 + 8, by, 96, 13), "MAIN MENU", White, active)) GoToTitle();
            }
            else
            {
                canvas.TextCentered(resultWon ? "YOU WIN!" : "YOU LOSE", W / 2, py + 8, 3, resultWon ? Green : Red, Ink);
                canvas.TextCentered("RACE " + (careerRace + 1) + ": " + Career.RegionName(careerRace), W / 2, py + 32, 1, Cyan, Ink);
                canvas.TextCentered("YOUR TIME " + (resultWon ? Records.Format(finalTime) : "--'--\"--"), W / 2, py + 44, 1, White, Ink);
                if (!resultWon)
                    canvas.TextCentered(opponent.Horse.Name + " GOT THERE FIRST", W / 2, py + 56, 1, Lilac, Ink);
                if (unlockedHorse >= 0)
                {
                    HorseDef h = Horses.All[unlockedHorse];
                    if (Mathf.FloorToInt(stateTime * 4) % 2 == 0)
                        canvas.TextCentered("NEW HORSE UNLOCKED!", W / 2, py + 58, 1, Yellow, Ink);
                    HorsePortrait(h, W / 2f, py + 120, 0.75f, false);
                    canvas.TextCentered(h.Name, W / 2, py + 126, 1, White, Ink);
                }
                else if (resultWon)
                    canvas.TextCentered("ALREADY UNLOCKED: " + Horses.All[Career.RivalHorse(careerRace)].Name, W / 2, py + 60, 1, Lilac, Ink);

                bool hasNext = resultWon && careerRace + 1 < Progress.CareerRaces;
                if (hasNext)
                {
                    if (Button(new RectInt(px + 10, by, 68, 13), "NEXT RACE", Green, active)) StartRace(GameMode.Career, careerRace + 1);
                    if (Button(new RectInt(px + 84, by, 68, 13), "RETRY", White, active)) RestartRace();
                    if (Button(new RectInt(px + 158, by, 68, 13), "MENU", White, active)) GoToTitle();
                }
                else
                {
                    if (Button(new RectInt(W / 2 - 104, by, 96, 13), resultWon ? "RACE AGAIN" : "RETRY", White, active)) RestartRace();
                    if (Button(new RectInt(W / 2 + 8, by, 96, 13), "MAIN MENU", White, active)) GoToTitle();
                }
            }
        }

        // ------------------------------------------------------------ pause

        void DrawPause()
        {
            canvas.BlendRect(0, 0, W, H, Ink, 0.55f);
            if (pauseSettings) { DrawSettingsPanel(true); return; }
            BeginMenu();
            canvas.TextCentered("PAUSED", W / 2, 40, 4, Yellow, Ink);
            int bx = W / 2 - 60;
            if (Button(new RectInt(bx, 86, 120, 14), "RESUME", Green)) Resume();
            if (Button(new RectInt(bx, 104, 120, 14), "SETTINGS", White)) { pauseSettings = true; focus = 0; }
            if (Button(new RectInt(bx, 122, 120, 14), "MAIN MENU", Red)) GoToTitle();
            canvas.TextCentered("ESC TO RESUME", W / 2, 150, 1, Lilac, Ink);
        }

        // ------------------------------------------------------------ title & menus

        void DrawTitle()
        {
            canvas.BlendRect(0, 0, W, H, Ink, 0.35f);
            switch (menu)
            {
                case Menu.Main: DrawMainMenu(); break;
                case Menu.Horses: DrawHorseMenu(); break;
                case Menu.Career: DrawCareerMenu(); break;
                case Menu.Settings: DrawSettingsPanel(false); break;
            }
            string ver = GameVersion;
            canvas.TextOutline(ver, W - 4 - canvas.TextWidth(ver, 1), H - 11, 1, Lilac, Ink);
        }

        void GoMenu(Menu m)
        {
            menu = m;
            focus = 0;
            itemCount = 0;
            if (m == Menu.Horses) { horseBrowse = Progress.SelectedHorse; focus = 2; }
            if (m == Menu.Career)
            {
                // focus the first race not won yet
                for (int i = 0; i < Progress.CareerRaces; i++) { focus = i; if (!Progress.IsWon(i)) break; }
            }
        }

        void DrawLogo(int ly)
        {
            string logo = "HORSEPOWER";
            int sc = 4;
            int lw = canvas.TextWidth(logo, sc);
            int lx = W / 2 - lw / 2;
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
            canvas.TextCentered("A RETRO HORSE RACING GAME", W / 2, ly + 33, 1, White, Ink);
        }

        static readonly string[] MainItems = { "ARCADE", "TIMEGATE", "CAREER", "HORSES", "SETTINGS", "QUIT" };
        static readonly string[] MainHelp =
        {
            "THE CLASSIC RACE THROUGH SUNSET CITY, WHISPER FOREST AND SUNNY BEACH. BEAT YOUR BEST TIME.",
            "DRIVE AS FAR AS YOU CAN BEFORE THE CLOCK RUNS OUT. EVERY CHECKPOINT ADDS TIME.",
            "10 RACES, ONE REGION EACH, AGAINST A RIVAL HORSE. WIN TO UNLOCK YOUR RIVAL.",
            "PICK WHICH HORSE YOU RIDE. NEW HORSES ARE UNLOCKED IN THE CAREER.",
            "MUSIC AND SOUND VOLUME, CRT SCANLINES.",
            "LEAVE THE GAME."
        };

        void DrawMainMenu()
        {
            BeginMenu();
            DrawLogo(8);

            int bx = W / 2 - 55, by = 56, bw = 110, bh = 13, step = 16;
            for (int i = 0; i < MainItems.Length; i++)
            {
                Color32 col = i == MainItems.Length - 1 ? Red : White;
                if (Button(new RectInt(bx, by + i * step, bw, bh), MainItems[i], col))
                {
                    switch (i)
                    {
                        case 0: StartRace(GameMode.Arcade, 0); return;
                        case 1: StartRace(GameMode.Timegate, 0); return;
                        case 2: GoMenu(Menu.Career); return;
                        case 3: GoMenu(Menu.Horses); return;
                        case 4: GoMenu(Menu.Settings); return;
                        case 5: QuitGame(); return;
                    }
                }
            }

            // help for the focused item
            int hx = 262, hy = 56, hw = 116, hh = 92;
            canvas.BlendRect(hx, hy, hw, hh, Ink, 0.6f);
            canvas.RectOutline(hx, hy, hw, hh, Purple);
            if (focus >= 0 && focus < MainItems.Length)
            {
                canvas.TextOutline(MainItems[focus], hx + 5, hy + 5, 1, Yellow, Ink);
                TextBlock(MainHelp[focus], hx + 5, hy + 18, 18, White);
            }

            // current horse
            HorseDef h = Horses.All[Progress.SelectedHorse];
            canvas.TextCentered("YOUR HORSE", 66, 56, 1, Yellow, Ink);
            HorsePortrait(h, 66, 128, 0.78f, false);
            int ny = 136;
            foreach (string l in Wrap(h.Name, 20)) { canvas.TextCentered(l, 66, ny, 1, White, Ink); ny += 10; }

            // records
            string best = bestTimes.Count > 0 ? "ARCADE BEST " + Records.Format(bestTimes[0]) : "ARCADE BEST --'--\"--";
            canvas.TextCentered(best, W / 2, 160, 1, Cyan, Ink);
            int won = 0;
            for (int i = 0; i < Progress.CareerRaces; i++) if (Progress.IsWon(i)) won++;
            canvas.TextCentered("TIMEGATE BEST " + Progress.TimegateBest.ToString("0.00") + " KM    CAREER " + won + "/10", W / 2, 171, 1, Cyan, Ink);

            canvas.TextCentered("MOUSE OR W/S + ENTER", W / 2, 188, 1, Lilac, Ink);
            canvas.TextCentered("ESC PAUSE  H HORN  R RESTART  C CRT  M MUSIC", W / 2, 200, 1, C(0x8f88a8), Ink);
        }

        void DrawHorseMenu()
        {
            if (GameInput.Back || GameInput.Pause) { GoMenu(Menu.Main); return; }
            int n = Horses.All.Length;
            if (horseBrowse < 0) horseBrowse = Progress.SelectedHorse;
            if (GameInput.MenuLeft) { horseBrowse = Career.StepHorse(horseBrowse, -1); audioFx.Click(); }
            if (GameInput.MenuRight) { horseBrowse = Career.StepHorse(horseBrowse, 1); audioFx.Click(); }
            BeginMenu();

            canvas.TextCentered("CHOOSE YOUR HORSE", W / 2, 6, 2, Yellow, Ink);
            // a dot per horse
            int dx0 = W / 2 - n * 5;
            for (int i = 0; i < n; i++)
            {
                int id = Career.HorseAt(i);
                Color32 c = id == horseBrowse ? Yellow : (Progress.IsUnlocked(id) ? Horses.All[id].Coat : C(0x3a3348));
                canvas.FillRect(dx0 + i * 10, 25, 7, 5, Ink);
                canvas.FillRect(dx0 + i * 10 + 1, 26, 5, 3, c);
                if (id == Progress.SelectedHorse) canvas.FillRect(dx0 + i * 10 + 2, 32, 3, 2, Green);
            }

            HorseDef h = Horses.All[horseBrowse];
            bool unlocked = Progress.IsUnlocked(horseBrowse);
            canvas.BlendEllipse(W / 2f, 92, 90, 46, Purple, 0.25f);
            HorsePortrait(h, W / 2f, 108, 1.1f, !unlocked);

            canvas.TextCentered(unlocked ? h.Name : "???", W / 2, 116, 2, unlocked ? White : Grey, Ink);
            if (unlocked)
            {
                string spd = h.Ability == Ability.Saucer ? "TOP SPEED 240 KM/H (SAUCER 120)"
                    : h.Ability == Ability.Nitro ? "TOP SPEED 240 KM/H (NITRO 300)"
                    : "TOP SPEED " + h.TopKmh + " KM/H";
                canvas.TextCentered(spd, W / 2, 134, 1, Cyan, Ink);
                canvas.TextCentered(h.AbilityText, W / 2, 145, 1, Yellow, Ink);
                TextBlock(h.Description, W / 2, 158, 58, White, true);
            }
            else
            {
                canvas.TextCentered("LOCKED", W / 2, 136, 1, Red, Ink);
                canvas.TextCentered("WIN CAREER RACE " + (Career.RaceFor(horseBrowse) + 1) + ": " + Regions.Names[horseBrowse - 1], W / 2, 150, 1, White, Ink);
            }

            if (Button(new RectInt(20, 76, 22, 22), "<", White)) horseBrowse = Career.StepHorse(horseBrowse, -1);
            if (Button(new RectInt(W - 42, 76, 22, 22), ">", White)) horseBrowse = Career.StepHorse(horseBrowse, 1);
            bool selected = Progress.SelectedHorse == horseBrowse;
            string selLabel = !unlocked ? "LOCKED" : (selected ? "SELECTED" : "SELECT");
            if (Button(new RectInt(W / 2 - 104, 196, 96, 13), selLabel, selected ? Green : White, unlocked && !selected))
                Progress.SelectedHorse = horseBrowse;
            if (Button(new RectInt(W / 2 + 8, 196, 96, 13), "BACK", White)) GoMenu(Menu.Main);
            canvas.TextOutline("A/D BROWSE", 6, H - 11, 1, Lilac, Ink);
        }

        void DrawCareerMenu()
        {
            if (GameInput.Back || GameInput.Pause) { GoMenu(Menu.Main); return; }
            if (GameInput.MenuLeft && focus >= 5 && focus < 10) { focus -= 5; audioFx.Click(); }
            if (GameInput.MenuRight && focus < 5) { focus += 5; audioFx.Click(); }
            BeginMenu();

            canvas.TextCentered("CAREER", W / 2, 6, 2, Yellow, Ink);
            int colW = 172, bh = 14;
            for (int i = 0; i < Progress.CareerRaces; i++)
            {
                int cx = i < 5 ? 14 : W - 14 - colW;
                int cy = 28 + (i % 5) * 17;
                bool avail = Progress.IsRaceAvailable(i), won = Progress.IsWon(i);
                string label = (i + 1) + " " + Career.RegionName(i);
                var r = new RectInt(cx, cy, colW, bh);
                // draw the button with a left-aligned label and a status tag
                if (Button(r, "", White, avail)) { StartRace(GameMode.Career, i); return; }
                bool focused = focus == i;
                canvas.TextOutline(label, cx + 6, cy + 4, 1, !avail ? Grey : (focused ? Yellow : White), Ink);
                string tag = won ? "WON" : (avail ? "NEW" : "LOCKED");
                Color32 tc = won ? Green : (avail ? Yellow : Grey);
                canvas.TextOutline(tag, cx + colW - 6 - canvas.TextWidth(tag, 1), cy + 4, 1, tc, Ink);
                canvas.FillRect(cx + 2, cy + 2, 2, bh - 4, C(Regions.BarColors[Career.Region(i)]));
            }

            // details of the focused race
            int py = 116, ph = 74;
            canvas.BlendRect(14, py, W - 28, ph, Ink, 0.7f);
            canvas.RectOutline(14, py, W - 28, ph, Purple);
            if (focus < Progress.CareerRaces)
            {
                int i = focus;
                HorseDef rival = Horses.All[Career.RivalHorse(i)];
                bool avail = Progress.IsRaceAvailable(i);
                canvas.TextOutline("RACE " + (i + 1) + ": " + Career.RegionName(i), 22, py + 6, 1, Yellow, Ink);
                canvas.TextOutline("RIVAL   " + (avail ? rival.Name : "???"), 22, py + 20, 1, White, Ink);
                canvas.TextOutline("REWARD  " + (avail ? rival.Name : "???"), 22, py + 31, 1, Green, Ink);
                float len = (1f + 0.12f * i);
                canvas.TextOutline("LENGTH  " + len.ToString("0.00") + "X ARCADE", 22, py + 42, 1, White, Ink);
                if (Career.Region(i) == Regions.NeonCity) canvas.TextOutline("BRIDGES! KEEP YOUR SPEED UP", 22, py + 53, 1, Red, Ink);
                else canvas.TextOutline("YOU RIDE " + Horses.All[Progress.SelectedHorse].Name, 22, py + 53, 1, Lilac, Ink);
                if (!avail) canvas.TextOutline("WIN RACE " + i + " FIRST", 22, py + 64, 1, Red, Ink);
                HorsePortrait(rival, W - 76, py + 62, 0.62f, !avail);
            }
            else
            {
                canvas.TextCentered("BEAT EACH RIVAL TO UNLOCK THEM.", W / 2, py + 24, 1, White, Ink);
                canvas.TextCentered("EARLY RIVALS MAKE LOTS OF MISTAKES. LATER ONES DON'T.", W / 2, py + 38, 1, Lilac, Ink);
            }

            if (Button(new RectInt(W / 2 - 48, 196, 96, 13), "BACK", White)) GoMenu(Menu.Main);
        }

        void DrawSettingsPanel(bool fromPause)
        {
            if (!fromPause && (GameInput.Back || GameInput.Pause)) { GoMenu(Menu.Main); return; }
            if (fromPause && GameInput.Back) { pauseSettings = false; focus = 1; return; }
            BeginMenu();
            int px = 40, py = 30, pw = W - 80, ph = 150;
            Panel(px, py, pw, ph);
            canvas.TextCentered("SETTINGS", W / 2, py + 8, 2, Yellow, Ink);

            float m = Slider(new RectInt(150, py + 42, 150, 8), "MUSIC", audioFx.MusicVol);
            if (Mathf.Abs(m - audioFx.MusicVol) > 0.001f) audioFx.SetMusicVolume(m);
            float s = Slider(new RectInt(150, py + 66, 150, 8), "SOUND", audioFx.SfxVol);
            if (Mathf.Abs(s - audioFx.SfxVol) > 0.001f) { audioFx.SetSfxVolume(s); if (!mouseHeld) audioFx.Click(); }

            if (Button(new RectInt(150, py + 86, 150, 13), crt ? "CRT SCANLINES: ON" : "CRT SCANLINES: OFF", crt ? Green : Lilac))
            {
                crt = !crt;
                Progress.Crt = crt;
            }
            if (Button(new RectInt(W / 2 - 48, py + ph - 24, 96, 13), "BACK", White))
            {
                if (fromPause) { pauseSettings = false; focus = 1; }
                else GoMenu(Menu.Main);
            }
            canvas.TextCentered("A/D OR DRAG TO ADJUST", W / 2, py + 108, 1, Lilac, Ink);
        }
    }
}
