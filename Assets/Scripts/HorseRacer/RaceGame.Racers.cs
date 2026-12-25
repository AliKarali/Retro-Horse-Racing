using System.Collections.Generic;
using UnityEngine;

namespace HorseRacer
{
    public enum RState { Driving, Crashed, Falling }

    /// <summary>One horse on the track: the player or an AI opponent. Both use the same physics.</summary>
    public class Racer
    {
        public HorseDef Horse;
        public bool IsPlayer;
        public float TimeOffset;              // so two horses don't animate in lockstep

        public float Z, X, Speed, JumpY, JumpV;
        public bool Airborne;
        public RState State;
        public float StateTime;
        public float CrashFromX, Invuln, Soot, LegPhase, SteerVis;
        public bool CrashStars;
        public bool ShotDown;                 // crashed by a projectile: gets a longer grace period afterwards
        public bool ThrottleHeld, BrakeHeld;
        public float Grinding;
        public bool Finished;
        public float FinishTime;
        public int LastGear;
        public float ExhaustTimer;
        public Vector2 ExhaustPos = new Vector2(RaceGame.W / 2f + 9, RaceGame.H - 25);

        // abilities
        public int Armor;
        public float Fuel = 1f;
        public bool Boosting, Ship, Charging;
        public float ShipT, ShotTimer, MissileCd;
        public int Charges;                   // mustang: charges left before it has to rest
        public float ChargeT, ChargeCd;
        public bool ToxicArmed;               // toxic horse: passed 180 km/h, must not drop below it
        public bool Ghost;                    // overlapping another horse after a collision: invisible, can't collide again

        // AI
        public float TargetX, Skill, Mistake;
        public SpriteInst PlanObs;
        public readonly HashSet<SpriteInst> Seen = new HashSet<SpriteInst>(), Missed = new HashSet<SpriteInst>();
        public int PlanAction;                // see RaceGame.Plan*
        public bool PlanDone;
        public float WobbleTimer, ShipTimer;
        public bool WantBoost, AvoidingPlayer;
    }

    public struct RacerInput
    {
        public bool Left, Right, Accel, Brake, AbilityDown, AbilityHeld;
    }

    public class Missile
    {
        public float Z, X, Speed, Life;
        public Racer Owner;
        public bool Bullet;                   // the outlaw's shot: stopped by obstacles, only hurts horses
        public Racer Target;                  // homing: drifts towards this racer's lane until it gets close
    }

    public partial class RaceGame
    {
        Racer player, opponent;
        readonly List<Racer> racers = new List<Racer>();
        readonly List<Missile> missiles = new List<Missile>();

        /// <summary>Chance per obstacle that the rival of career race N doesn't react to it (the armored horse can afford a lot of them).</summary>
        static readonly float[] RivalMistake = { 0.65f, 0.27f, 0.24f, 0.14f, 0.11f, 0.08f, 0.075f, 0.055f, 0.035f, 0.05f };

        const int MustangCharges = 3;
        const float ChargeTime = 1.4f, ChargeRest = 8f;
        const float ShotEvery = 8f, GunWarning = 1f;                  // the outlaw draws a second before he fires
        const float RocketRange = 300 * Track.SegLen;                 // how far the AI tank shoots at the player
        const float TankLead = 100 * Track.SegLen;
        const float RocketClosing = 9000f;                            // speed of an aimed rocket relative to the player
        const float RocketTurn = 0.35f, RocketLockOff = 0.65f;        // homing: lanes per second, and how many seconds before impact it stops steering
        float projectileBeep;

        const float TimegateStartTime = 35f;
        float timeLeft;
        int nextCheckpoint;
        float checkpointBanner, checkpointBonus;
        bool resultWon, newBestDistance;
        int unlockedHorse = -1;

        void SetupRacers(bool withOpponent)
        {
            racers.Clear();
            missiles.Clear();
            player = NewRacer(Horses.All[Progress.SelectedHorse], true);
            racers.Add(player);
            opponent = null;
            if (withOpponent)
            {
                opponent = NewRacer(Horses.All[Career.RivalHorse(careerRace)], false);
                float k = careerRace / 9f;
                opponent.Mistake = RivalMistake[careerRace];
                opponent.Skill = Mathf.Lerp(0.9f, 1f, k);
                opponent.TimeOffset = 0.37f;
                player.X = -0.4f;
                opponent.X = opponent.TargetX = 0.4f;
                racers.Add(opponent);
            }
        }

        Racer NewRacer(HorseDef h, bool isPlayer)
        {
            return new Racer
            {
                Horse = h,
                IsPlayer = isPlayer,
                Z = playerZ,
                Armor = h.Ability == Ability.Armor ? 3 : 0,
                ShotTimer = ShotEvery,
                Charges = MustangCharges,
                Fuel = 1f,
            };
        }

        /// <summary>Top speed right now (the nitro horse cruises at 240 and boosts to 300; the saucer is slow).</summary>
        float TopSpeed(Racer r)
        {
            if (r.Ship) return MaxSpeed * 120f / 240f;
            if (r.Charging) return MaxSpeed;
            if (r.Horse.Ability == Ability.Nitro) return r.Boosting ? r.Horse.MaxSpeed : MaxSpeed;
            return r.Horse.MaxSpeed;
        }

        float BaseTopSpeed(Racer r) { return r.Horse.Ability == Ability.Nitro ? MaxSpeed : r.Horse.MaxSpeed; }

        float CrashBoomTime(Racer r) { return r.Horse.Ability == Ability.QuickRecovery ? 0.45f : 1.0f; }
        float CrashReturnTime(Racer r) { return r.Horse.Ability == Ability.QuickRecovery ? 0.8f : 1.8f; }

        float HalfWidth(Racer r) { return r.Horse.Ability == Ability.Tank ? 0.22f : HorseHalfWidth; }

        // ------------------------------------------------------------ per-frame race update

        void UpdateCountdownRevs(float dt)
        {
            player.ThrottleHeld = GameInput.Accelerate;
            foreach (var r in racers)
            {
                bool rev = r.IsPlayer ? r.ThrottleHeld : Mathf.Repeat(stateTime + r.TimeOffset, 0.8f) < 0.4f;
                r.LegPhase += dt * (rev ? 6f : 0.5f);
            }
            player.ExhaustTimer -= dt;
            if (player.ThrottleHeld && player.ExhaustTimer <= 0)
            {
                player.ExhaustTimer = 0.06f;
                bool pop = Random.value < 0.08f;
                fx.Exhaust(player.ExhaustPos.x, player.ExhaustPos.y, pop);
                if (pop) audioFx.Backfire();
            }
        }

        void UpdateRace(float dt)
        {
            bool racing = state == State.Racing;
            float oldPlayerZ = player.Z;

            // player
            var pin = new RacerInput
            {
                Left = GameInput.Left, Right = GameInput.Right, Accel = GameInput.Accelerate, Brake = GameInput.Brake,
                AbilityDown = GameInput.Jump, AbilityHeld = GameInput.JumpHeld
            };
            StepRacer(player, pin, dt, racing && !player.Finished, racing);
            PlayerEffects(dt);

            // opponents
            foreach (var r in racers)
            {
                if (r.IsPlayer) continue;
                RacerInput ain = AiInput(r, dt);
                StepRacer(r, ain, dt, !r.Finished && (racing || state == State.Finished), racing);
            }

            if (racing)
            {
                UpdateMissiles(dt);
                CheckRacerContacts();
                UpdateProjectileWarning(dt);
            }
            else missiles.Clear();

            UpdateParallax(track.Find(player.Z), Mathf.Max(0, player.Z - oldPlayerZ));

            // zone banner
            int z = track.Find(player.Z).ZoneIdx;
            if (z != currentZone)
            {
                currentZone = z;
                zoneBanner = 3f;
            }

            if (racing) CheckRaceEnd(dt);
        }

        void CheckRaceEnd(float dt)
        {
            float finishZ = track.FinishZ;
            foreach (var r in racers)
            {
                if (!r.Finished && r.Z >= finishZ)
                {
                    r.Finished = true;
                    r.FinishTime = raceTime;
                }
            }

            switch (mode)
            {
                case GameMode.Arcade:
                    if (player.Finished)
                    {
                        finalTime = player.FinishTime;
                        finishRank = Records.Add(finalTime);
                        bestTimes = Records.Load();
                        EndRace(true);
                    }
                    break;

                case GameMode.Career:
                    if (player.Finished)
                    {
                        finalTime = player.FinishTime;
                        // whoever crossed the line first wins (same frame: closest to the line wins, i.e. the player who is driving it)
                        bool won = opponent == null || !opponent.Finished || opponent.FinishTime >= player.FinishTime;
                        if (won)
                        {
                            bool firstTime = !Progress.IsWon(careerRace);
                            Progress.SetWon(careerRace);
                            if (firstTime) unlockedHorse = Career.RivalHorse(careerRace);
                        }
                        EndRace(won);
                    }
                    else if (opponent != null && opponent.Finished)
                    {
                        finalTime = raceTime;
                        EndRace(false);
                    }
                    break;

                case GameMode.Timegate:
                    // checkpoints add time
                    while (nextCheckpoint < track.Checkpoints.Count && player.Z >= track.Segs[track.Checkpoints[nextCheckpoint]].Z1)
                    {
                        checkpointBonus = Mathf.Max(6f, 13f - 0.25f * nextCheckpoint);
                        timeLeft += checkpointBonus;
                        nextCheckpoint++;
                        checkpointBanner = 2f;
                        audioFx.Checkpoint();
                    }
                    timeLeft -= dt;
                    if (timeLeft <= 0 || player.Finished)
                    {
                        timeLeft = Mathf.Max(0, timeLeft);
                        finalTime = raceTime;
                        float d = DistanceKm(player.Z);
                        newBestDistance = d > Progress.TimegateBest;
                        if (newBestDistance) Progress.TimegateBest = d;
                        EndRace(player.Finished);
                    }
                    break;
            }
        }

        void EndRace(bool won)
        {
            resultWon = won;
            state = State.Finished;
            stateTime = 0;
            focus = 0;
            player.Boosting = false;
            if (won) audioFx.Fanfare(); else audioFx.Lose();
        }

        /// <summary>World units to kilometres (MaxSpeed = 240 km/h).</summary>
        static float DistanceKm(float z) { return z / MaxSpeed * 240f / 3600f; }

        // ------------------------------------------------------------ physics shared by every racer

        void StepRacer(Racer r, RacerInput inp, float dt, bool control, bool raceActive)
        {
            r.StateTime += dt;
            if (r.Invuln > 0) r.Invuln -= dt;
            if (r.MissileCd > 0) r.MissileCd -= dt;
            if (r.Grinding > 0) r.Grinding -= dt;
            if (r.Charging)
            {
                r.ChargeT -= dt;
                if (r.ChargeT <= 0) r.Charging = false;
            }
            if (r.ChargeCd > 0)
            {
                r.ChargeCd -= dt;
                if (r.ChargeCd <= 0) r.Charges = MustangCharges;
            }
            else if (r.Charges == 0 && !r.Charging) r.ChargeCd = ChargeRest; // the last charge is over: rest
            r.Soot = Mathf.MoveTowards(r.Soot, 0, dt * 0.6f);
            r.ShipT = Mathf.MoveTowards(r.ShipT, r.Ship ? 1f : 0f, dt * 3f);

            if (r.State == RState.Crashed) { UpdateCrash(r, dt); return; }
            if (r.State == RState.Falling) { UpdateFall(r, dt); return; }

            HorseDef h = r.Horse;
            Segment seg = track.Find(r.Z);
            float speedPct = r.Speed / MaxSpeed;
            float dx = dt * 2f * Mathf.Min(speedPct, 1.1f);

            bool left = control && inp.Left, right = control && inp.Right;
            bool accel = control && inp.Accel, brake = control && inp.Brake;
            r.ThrottleHeld = accel;
            r.BrakeHeld = brake || !control;

            float steerMul = r.Airborne ? 0.7f : 1f;
            if (left) r.X -= dx * steerMul;
            else if (right) r.X += dx * steerMul;
            r.SteerVis = Mathf.MoveTowards(r.SteerVis, left ? -1f : (right ? 1f : 0f), dt * 6f);
            r.X -= dx * Mathf.Min(speedPct, 1f) * seg.Curve * Centrifugal;

            if (control) HandleAbility(r, inp, dt);
            else { r.Boosting = false; r.Fuel = Mathf.Min(1f, r.Fuel + dt / 9f); }

            float top = TopSpeed(r);
            if (!control)
            {
                r.Speed += Decel * 2.5f * dt;               // finished: coast to a stop
                if (r.IsPlayer) r.X = Mathf.Lerp(r.X, 0f, dt * 1.5f);
            }
            else if (accel || r.Charging) r.Speed += Accel * (r.Boosting || r.Charging ? 2.5f : 1f) * dt;
            else if (brake) r.Speed += Braking * dt;
            else r.Speed += Decel * dt;
            if (r.Speed > top) r.Speed = Mathf.MoveTowards(r.Speed, top, MaxSpeed * 0.6f * dt);

            bool grounded = !r.Airborne && !r.Ship;
            if (grounded && Mathf.Abs(r.X) > 1f && r.Speed > OffRoadLimit)
                r.Speed += OffRoadDecel * dt;

            r.X = Mathf.Clamp(r.X, -3f, 3f);
            if (r.Speed < 0) r.Speed = 0;

            // the toxic horse explodes if it slows below 180 km/h after passing it
            if (h.Ability == Ability.SpeedBomb)
            {
                float fuse = MaxSpeed * 180f / 240f;
                if (!control || !raceActive) r.ToxicArmed = false;
                else if (r.Speed >= fuse) r.ToxicArmed = true;
                else if (r.ToxicArmed)
                {
                    r.ToxicArmed = false;
                    Crash(r);
                    return;
                }
            }

            if (control && inp.AbilityDown && h.CanJump && !r.Airborne)
            {
                Launch(r, JumpVelocity);
                if (r.IsPlayer) audioFx.Jump();
            }
            if (r.Airborne)
            {
                r.JumpY += r.JumpV * dt;
                r.JumpV -= Gravity * dt;
                if (r.JumpY <= 0)
                {
                    r.JumpY = 0; r.JumpV = 0; r.Airborne = false;
                    if (r.IsPlayer)
                    {
                        audioFx.Land();
                        fx.LandingPuff(W / 2f, HorseGroundY());
                    }
                }
            }

            // move forward
            float oldZ = r.Z;
            r.Z += r.Speed * dt;
            float maxZ = (track.Segs.Count - DrawDistance - 2) * Track.SegLen + playerZ;
            if (r.Z > maxZ) r.Z = maxZ;

            // legs spin like wheels (even in mid-air!)
            r.LegPhase += dt * (r.Speed / MaxSpeed) * 30f;

            // the outlaw shoots straight ahead every 8 seconds
            if (raceActive && h.Ability == Ability.Gun)
            {
                r.ShotTimer -= dt;
                if (r.ShotTimer <= 0)
                {
                    r.ShotTimer = ShotEvery;
                    FireBullet(r);
                }
            }

            if (raceActive && control) CheckCollisions(r, oldZ, dt);
        }

        void Launch(Racer r, float v)
        {
            r.Airborne = true;
            r.JumpV = v;
            if (r.JumpY < 0) r.JumpY = 0;
        }

        static bool CanCharge(Racer r) { return !r.Charging && r.Charges > 0 && r.ChargeCd <= 0; }

        void HandleAbility(Racer r, RacerInput inp, float dt)
        {
            switch (r.Horse.Ability)
            {
                case Ability.Charge:
                    if (inp.AbilityDown && CanCharge(r))
                    {
                        r.Charging = true;
                        r.ChargeT = ChargeTime;
                        r.Charges--;
                        PlayAt(r, v => audioFx.Scream(v), 0.8f);
                    }
                    break;

                case Ability.Nitro:
                    if (r.Boosting)
                    {
                        r.Fuel = Mathf.Max(0, r.Fuel - dt / 3f);
                        if (!inp.AbilityHeld || r.Fuel <= 0) r.Boosting = false;
                    }
                    else
                    {
                        // needs 30% to ignite, but once lit it burns down to empty
                        if (inp.AbilityDown && r.Fuel >= 0.3f)
                        {
                            r.Boosting = true;
                            PlayAt(r, v => audioFx.Boost(), 1f);
                        }
                        else r.Fuel = Mathf.Min(1f, r.Fuel + dt / 9f);
                    }
                    break;

                case Ability.Saucer:
                    if (inp.AbilityDown && !r.Airborne)
                    {
                        r.Ship = !r.Ship;
                        r.ShipTimer = 0;
                        PlayAt(r, v => audioFx.Morph(), 1f);
                    }
                    break;

                case Ability.Tank:
                    if (inp.AbilityDown && r.MissileCd <= 0) FireMissile(r);
                    break;
            }
        }

        // ------------------------------------------------------------ collisions

        void CheckCollisions(Racer r, float oldZ, float dt)
        {
            Segment seg = track.Find(r.Z);

            // bridges: drive over the ramp to get launched, don't be on the ground over a gap
            if (!r.Ship)
            {
                if (!r.Airborne)
                {
                    int a = track.Find(oldZ).Index;
                    for (int i = a; i <= seg.Index; i++)
                        if (track.Segs[i].Ramp) { Launch(r, RampVelocity); if (r.IsPlayer) audioFx.Jump(); break; }
                }
                if (seg.Gap && !r.Airborne) { StartFall(r); return; }
            }

            if (r.Invuln > 0) return;

            // forest / buildings / sea / bridge railings act as walls
            float wall = seg.Bridge ? Track.BridgeWallX : Track.WallX;
            if (Mathf.Abs(r.X) > wall)
            {
                if (r.Horse.Ability == Ability.Tank)
                {
                    // the tank doesn't explode: it grinds along the wall
                    r.X = Mathf.Sign(r.X) * wall;
                    r.Speed *= 1f - 1.6f * dt;
                    r.Grinding = 0.15f;
                    if (r.IsPlayer) fx.Sparks(W / 2f + Mathf.Sign(r.X) * 26, HorseGroundY() - 10, Mathf.Sign(r.X));
                }
                else
                {
                    Crash(r);
                    return;
                }
            }

            if (r.Ship) return; // hovering over everything on the road

            bool immune = !r.IsPlayer && r.Z < player.Z; // passed by the player: catches up, ignores the track's obstacles
            float hw = HalfWidth(r);
            int from = track.Find(oldZ).Index;
            for (int i = from; i <= seg.Index; i++)
            {
                foreach (var sp in track.Segs[i].Sprites)
                {
                    if (sp.Destroyed || sp.Def.Kind != Collide.Obstacle) continue;
                    if (immune && !sp.Dropped) continue;
                    if (r.X + hw < sp.Left || r.X - hw > sp.Right) continue;
                    if (r.JumpY > sp.Def.WorldH * 0.7f) continue; // jumped over it
                    if (HitObstacle(r, sp, track.Segs[i])) return;
                }
            }
        }

        /// <summary>Returns true if the racer crashed.</summary>
        bool HitObstacle(Racer r, SpriteInst sp, Segment s)
        {
            sp.Destroyed = true;
            switch (r.Horse.Ability)
            {
                case Ability.Tank:
                    r.Speed *= 0.6f;
                    BoomAt(s.Z1, sp.Center, r.IsPlayer, 0.6f);
                    return false;
                case Ability.Armor:
                    if (r.Armor > 0)
                    {
                        r.Armor--;
                        r.Speed *= 0.7f;
                        BoomAt(s.Z1, sp.Center, r.IsPlayer, 0.5f);
                        PlayAt(r, v => audioFx.Clank(v), 0.8f);
                        return false;
                    }
                    break;
                case Ability.Charge:
                    if (r.Charging)
                    {
                        BoomAt(s.Z1, sp.Center, r.IsPlayer, 0.7f);
                        return false;
                    }
                    break;
                case Ability.Nitro:
                    if (r.Boosting)
                    {
                        BoomAt(s.Z1, sp.Center, r.IsPlayer, 0.7f);
                        return false;
                    }
                    break;
            }
            Crash(r);
            return true;
        }

        /// <summary>An obstacle smashed without the racer crashing.</summary>
        void BoomAt(float z, float laneX, bool atPlayer, float size)
        {
            if (atPlayer)
            {
                fx.SmallExplosion(W / 2f, HorseGroundY() - 30, size);
                fx.Shake = 0.25f; fx.ShakeAmp = 3f;
                audioFx.Explosion(0.5f);
                return;
            }
            Vector2 p; float scale, clip;
            if (ScreenPos(z, laneX, out p, out scale, out clip))
            {
                fx.SmallExplosion(p.x, p.y - 10 * scale * CameraHeight, size * scale * CameraHeight);
                audioFx.Explosion(Mathf.Clamp01(scale * CameraHeight) * 0.6f);
            }
        }

        void Crash(Racer r)
        {
            if (r.Horse.Ability == Ability.Tank)
            {
                // the tank can't explode: it just stalls
                r.Speed *= 0.3f;
                r.Invuln = 0.5f;
                PlayAt(r, v => audioFx.Clank(v), 0.8f);
                return;
            }
            r.State = RState.Crashed;
            r.StateTime = 0;
            r.CrashFromX = r.X;
            r.Speed = 0;
            r.JumpY = 0; r.JumpV = 0; r.Airborne = false;
            r.Ship = false; r.Boosting = false; r.Charging = false; r.ToxicArmed = false;
            r.CrashStars = false;
            if (r.IsPlayer)
            {
                fx.Explosion(W / 2f, HorseGroundY() - 26);
                audioFx.Explosion();
            }
            else
            {
                Vector2 p; float scale, clip;
                if (ScreenPos(r.Z, r.X, out p, out scale, out clip))
                {
                    float k = scale * CameraHeight;
                    fx.SmallExplosion(p.x, p.y - 26 * k, k);
                    audioFx.Explosion(Mathf.Clamp01(k) * 0.8f);
                }
            }
        }

        void UpdateCrash(Racer r, float dt)
        {
            float boomTime = CrashBoomTime(r), returnTime = CrashReturnTime(r);
            r.ThrottleHeld = false;
            if (r.StateTime < boomTime)
            {
                r.LegPhase += dt * 2f;
                return;
            }
            if (!r.CrashStars)
            {
                r.CrashStars = true;
                r.Soot = 1f;
                if (r.IsPlayer)
                {
                    fx.DizzyStars(W / 2f, HorseGroundY() - 62);
                    audioFx.Whoosh();
                }
            }
            float u = Mathf.Clamp01((r.StateTime - boomTime) / returnTime);
            float e = u * u * (3 - 2 * u); // smoothstep
            r.X = Mathf.Lerp(r.CrashFromX, 0f, e);
            r.JumpY = Mathf.Sin(u * Mathf.PI) * 140f;   // a slow floaty hop back onto the road
            r.LegPhase -= dt * 4f;                      // legs wind backwards, cartoon style
            r.SteerVis = Mathf.MoveTowards(r.SteerVis, -Mathf.Sign(r.CrashFromX) * 0.6f * (1 - u), dt * 3f);
            if (u >= 1f)
            {
                r.JumpY = 0;
                r.State = RState.Driving;
                r.StateTime = 0;
                r.Invuln = r.ShotDown ? 4f : 1.6f;
                r.ShotDown = false;
                r.SteerVis = 0;
                r.TargetX = 0;
                if (r.Horse.Ability == Ability.Armor) r.Armor = 3;
            }
        }

        void StartFall(Racer r)
        {
            r.State = RState.Falling;
            r.StateTime = 0;
            r.JumpV = 0;
            r.Boosting = false; r.Charging = false; r.ToxicArmed = false;
            if (r.IsPlayer) audioFx.Fall();
        }

        void UpdateFall(Racer r, float dt)
        {
            r.JumpV -= Gravity * dt;
            r.JumpY += r.JumpV * dt;
            r.Z += r.Speed * dt;
            r.Speed *= 1f - dt * 1.5f;
            r.LegPhase += dt * 20f;
            if (r.StateTime > 1.4f)
            {
                // respawn just beyond the bridge gap
                int idx = track.AfterGap(track.Find(r.Z).Index);
                r.Z = track.Segs[idx].Z1 + 1f;
                r.X = 0; r.TargetX = 0;
                r.Speed = 0; r.JumpY = 0; r.JumpV = 0; r.Airborne = false;
                r.State = RState.Driving;
                r.StateTime = 0;
                r.Invuln = 1.6f;
                if (r.IsPlayer) audioFx.Whoosh();
            }
        }

        /// <summary>
        /// Horses crash into each other once; while they stay inside each other afterwards they are
        /// "ghosts" (pulsing, no further collisions) so they don't keep blowing each other up.
        /// Rammers (tank, armor, charging, boosting) survive the hit.
        /// </summary>
        void CheckRacerContacts()
        {
            var overlapping = new HashSet<Racer>();
            for (int i = 0; i < racers.Count; i++)
                for (int j = i + 1; j < racers.Count; j++)
                {
                    Racer a = racers[i], b = racers[j];
                    if (a.Ship || b.Ship) continue;
                    if (Mathf.Abs(a.Z - b.Z) > 240f) continue;
                    if (Mathf.Abs(a.X - b.X) > (HalfWidth(a) + HalfWidth(b)) * 0.95f) continue;
                    if (Mathf.Abs(a.JumpY - b.JumpY) > 250f) continue;
                    overlapping.Add(a);
                    overlapping.Add(b);

                    bool canHit = !a.Ghost && !b.Ghost && a.State == RState.Driving && b.State == RState.Driving && a.Invuln <= 0 && b.Invuln <= 0;
                    if (canHit)
                    {
                        bool ra = Rams(a), rb = Rams(b);
                        if (ra && !rb) { UseRam(a); Crash(b); }
                        else if (rb && !ra) { UseRam(b); Crash(a); }
                        else { Crash(a); Crash(b); }
                    }
                    a.Ghost = true;
                    b.Ghost = true;
                }
            foreach (var r in racers) if (!overlapping.Contains(r)) r.Ghost = false;
        }

        bool Rams(Racer r)
        {
            switch (r.Horse.Ability)
            {
                case Ability.Tank: return true;
                case Ability.Armor: return r.Armor > 0;
                case Ability.Charge: return r.Charging;
                case Ability.Nitro: return r.Boosting;
                default: return false;
            }
        }

        void UseRam(Racer r)
        {
            if (r.Horse.Ability == Ability.Armor) { r.Armor--; PlayAt(r, v => audioFx.Clank(v), 0.8f); }
            if (r.Horse.Ability == Ability.Tank) r.Speed *= 0.8f;
        }

        // ------------------------------------------------------------ bullets & rockets

        void FireBullet(Racer r)
        {
            missiles.Add(new Missile { Z = r.Z + 250f, X = r.X, Speed = r.Speed + 30000f, Life = 2f, Owner = r, Bullet = true });
            PlayAt(r, v => audioFx.Gunshot(v), 0.8f);
            if (r.IsPlayer) fx.Sparks(W / 2f + 6, HorseGroundY() - 70, 0.3f);
        }

        void FireMissile(Racer r)
        {
            if (!r.IsPlayer && PlayerInRocketRange(r))
            {
                // the AI turret turns to face the player, ahead or behind
                float dir = player.Z >= r.Z ? 1f : -1f;
                missiles.Add(new Missile
                {
                    Z = r.Z + dir * 300f, X = r.X, Life = 8f, Owner = r, Target = player,
                    Speed = dir > 0 ? Mathf.Max(r.Speed, player.Speed) + RocketClosing : -RocketClosing
                });
            }
            else missiles.Add(new Missile { Z = r.Z + 300f, X = r.X, Speed = r.Speed + 24000f, Life = 1.6f, Owner = r });
            r.MissileCd = r.IsPlayer ? 1.2f : 1.5f;
            PlayAt(r, v => audioFx.Missile(v), 0.8f);
            if (r.IsPlayer) fx.SmallExplosion(W / 2f + 22, HorseGroundY() - 50, 0.25f);
        }

        bool PlayerInRocketRange(Racer r) { return Mathf.Abs(player.Z - r.Z) < RocketRange; }

        /// <summary>The most urgent projectile on its way to the player (null if there is none), and seconds until it arrives.</summary>
        Missile IncomingProjectile(out float eta)
        {
            Missile best = null;
            eta = 99f;
            foreach (var m in missiles)
            {
                float closing = m.Speed - player.Speed, gap = player.Z - m.Z;
                if (m.Owner == player || gap * closing <= 0) continue; // flying away, or already past
                float t = gap / closing;
                if (t < eta && t < 5f) { eta = t; best = m; }
            }
            return best;
        }

        /// <summary>The outlaw is about to shoot at the player's lane: he is too close and too fast to warn about it later.</summary>
        bool GunDrawn()
        {
            return opponent != null && opponent.Horse.Ability == Ability.Gun && opponent.State == RState.Driving && !opponent.Finished
                && opponent.ShotTimer < GunWarning && player.Z > opponent.Z && player.Z - opponent.Z < RocketRange;
        }

        /// <summary>Beeps while something is coming, faster the closer it gets.</summary>
        void UpdateProjectileWarning(float dt)
        {
            float eta;
            Missile m = IncomingProjectile(out eta);
            if (m == null && !GunDrawn()) { projectileBeep = 0; return; }
            projectileBeep -= dt;
            if (projectileBeep > 0) return;
            audioFx.Warning();
            projectileBeep = m == null ? 0.25f : Mathf.Clamp(eta * 0.25f, 0.1f, 0.5f);
        }

        void UpdateMissiles(float dt)
        {
            for (int k = missiles.Count - 1; k >= 0; k--)
            {
                Missile m = missiles[k];
                float oldZ = m.Z;
                m.Z += m.Speed * dt;
                m.Life -= dt;
                // it steers after the player but locks off just before it arrives (a slow target isn't chased at all), so it can be dodged
                if (m.Target != null && m.Target.Speed > MaxSpeed * 0.6f && Mathf.Abs(m.Target.Z - m.Z) > RocketLockOff * Mathf.Abs(m.Speed - m.Target.Speed))
                    m.X = Mathf.MoveTowards(m.X, m.Target.X, RocketTurn * dt);
                bool hit = false;

                float lo = Mathf.Min(oldZ, m.Z), hi = Mathf.Max(oldZ, m.Z); // rockets can fly backwards too
                int a = track.Find(lo).Index, b = track.Find(hi).Index;
                for (int i = a; i <= b && !hit; i++)
                    foreach (var sp in track.Segs[i].Sprites)
                    {
                        if (sp.Destroyed || sp.Def.Kind != Collide.Obstacle) continue;
                        if (m.X < sp.Left - 0.12f || m.X > sp.Right + 0.12f) continue;
                        if (m.Bullet)
                        {
                            // a bullet just thunks into the obstacle
                            Vector2 p; float sc, cl;
                            if (ScreenPos(track.Segs[i].Z1, m.X, out p, out sc, out cl)) fx.Sparks(p.x, p.y - 60 * sc * CameraHeight * 0.2f, 0);
                        }
                        else
                        {
                            sp.Destroyed = true;
                            BoomAt(track.Segs[i].Z1, sp.Center, false, 1f);
                        }
                        if (m.Target != null) continue; // an aimed rocket smashes through and keeps coming
                        hit = true;
                        break;
                    }

                if (!hit)
                    foreach (var r in racers)
                    {
                        if (r == m.Owner || r.State != RState.Driving || r.Ship || r.Invuln > 0) continue;
                        if (r.Z < lo - 150f || r.Z > hi + 150f || Mathf.Abs(r.X - m.X) > (m.Target != null ? 0.2f : 0.3f)) continue;
                        if (r.JumpY > 230f) continue; // jumped over it
                        if (r.Horse.Ability == Ability.Armor && r.Armor > 0)
                        {
                            r.Armor--;
                            BoomAt(r.Z, r.X, r.IsPlayer, 0.6f);
                            PlayAt(r, v => audioFx.Clank(v), 0.8f);
                        }
                        else
                        {
                            Crash(r);
                            if (r.State == RState.Crashed) r.ShotDown = true;
                        }
                        hit = true;
                        break;
                    }

                if (hit || m.Life <= 0 || m.Z > track.Length || m.Z < 0) missiles.RemoveAt(k);
            }
        }

        /// <summary>Plays a sound for a racer: full volume for the player, quieter the further away an opponent is.</summary>
        void PlayAt(Racer r, System.Action<float> play, float vol)
        {
            if (r.IsPlayer) { play(vol); return; }
            float d = Mathf.Abs(r.Z - player.Z);
            float k = Mathf.Clamp01(1f - d / (DrawDistance * Track.SegLen * 0.5f));
            if (k > 0.05f) play(vol * k);
        }

        // ------------------------------------------------------------ player-only effects

        void PlayerEffects(float dt)
        {
            Racer r = player;
            if (r.State != RState.Driving) return;
            float speedPct = Mathf.Min(1f, r.Speed / MaxSpeed);

            // gears, exhaust & backfire
            int gear = (int)Mathf.Min(speedPct * 5f, 4.999f);
            if (gear > r.LastGear && r.ThrottleHeld)
            {
                fx.Exhaust(r.ExhaustPos.x, r.ExhaustPos.y, true);
                audioFx.Backfire();
            }
            r.LastGear = gear;
            r.ExhaustTimer -= dt;
            if (r.ExhaustTimer <= 0 && (r.ThrottleHeld || speedPct > 0.05f))
            {
                r.ExhaustTimer = r.ThrottleHeld ? 0.05f : 0.15f;
                if (!r.Ship) fx.Exhaust(r.ExhaustPos.x, r.ExhaustPos.y, false);
            }
            if (r.Boosting) fx.BoostFlame(r.ExhaustPos.x, r.ExhaustPos.y);

            // hoof dust / flying grass
            if (!r.Airborne && !r.Ship && speedPct > 0.08f)
            {
                bool grass = Mathf.Abs(r.X) > 1f;
                float amount = speedPct * (grass ? 1.6f : 0.6f) * dt * 60f * 0.5f;
                float spread = r.Horse.Ability == Ability.Tank ? 22 : 12;
                fx.Dust(W / 2f - spread, HorseGroundY(), amount, grass);
                fx.Dust(W / 2f + spread, HorseGroundY(), amount, grass);
            }
        }

        // ------------------------------------------------------------ AI

        const int PlanNone = 0, PlanSteer = 1, PlanJump = 2, PlanFire = 3, PlanBoost = 4, PlanShip = 5, PlanIgnore = 6, PlanCharge = 7;

        RacerInput AiInput(Racer a, float dt)
        {
            var inp = new RacerInput();
            if (a.State != RState.Driving) return inp;
            if (state != State.Racing || a.Finished) { inp.Brake = state != State.Racing && a.Finished; return inp; }

            bool behind = a.Z < player.Z;
            Segment seg = track.Find(a.Z);

            // ---- speed: full effort when leading, "average speed" when the player has passed it
            float target = behind ? BaseTopSpeed(a) * 0.86f : TopSpeed(a) * a.Skill;
            if (a.Ship) target = TopSpeed(a);
            // the tank doesn't run away: it slows down to keep the player within reach of its rockets
            if (a.Horse.Ability == Ability.Tank && a.Z - player.Z > TankLead) target = BaseTopSpeed(a) * 0.6f;
            if (a.WantBoost || a.Boosting) target = TopSpeed(a);
            inp.Accel = a.Speed < target;

            // ---- look for trouble ahead
            float look = Mathf.Max(10 * Track.SegLen, a.Speed * 1.1f);
            float obZ;
            SpriteInst ob = FindObstacleAhead(a, look, behind, out obZ);
            if (ob != a.PlanObs)
            {
                a.PlanObs = ob;
                a.PlanDone = false;
                a.PlanAction = ob == null ? PlanNone : DecidePlan(a, ob, obZ);
            }
            float timeTo = ob != null ? (obZ - a.Z) / Mathf.Max(a.Speed, 1f) : 99f;

            // a curve is dragging it into the obstacle it wanted to steer around: use whatever else it has
            if (a.PlanAction == PlanSteer && timeTo < 0.45f && a.X + HalfWidth(a) > ob.Left && a.X - HalfWidth(a) < ob.Right)
            {
                a.PlanAction = EmergencyPlan(a);
                a.PlanDone = false;
            }

            switch (a.PlanAction)
            {
                case PlanJump:
                    if (!a.PlanDone && timeTo < 0.42f) { inp.AbilityDown = true; a.PlanDone = true; }
                    break;
                case PlanFire:
                    if (!a.PlanDone && timeTo < 1.2f && a.MissileCd <= 0 && Mathf.Abs(ob.Center - a.X) < 0.3f) { inp.AbilityDown = true; a.PlanDone = true; }
                    break;
                case PlanCharge:
                    if (!a.PlanDone && timeTo < 0.9f && CanCharge(a)) { inp.AbilityDown = true; a.PlanDone = true; }
                    break;
                case PlanBoost:
                    if (timeTo < 1.0f) { if (!a.Boosting) inp.AbilityDown = true; inp.AbilityHeld = true; }
                    break;
                case PlanShip:
                    if (!a.PlanDone && timeTo < 1.0f && !a.Ship) { inp.AbilityDown = true; a.PlanDone = true; a.ShipTimer = 1.8f; }
                    break;
            }

            // ---- bridge gaps: the saucer floats across, everybody else needs speed for the ramp
            if (a.Horse.Ability == Ability.Saucer && !a.Ship && UpcomingGap(a, a.Speed * 0.8f) && !a.PlanDone)
            {
                inp.AbilityDown = true; a.ShipTimer = 2.5f;
            }
            else if (UpcomingGap(a, a.Speed * 1.5f)) { inp.Accel = true; a.TargetX = 0; }

            // ---- back to horse form once clear
            if (a.Ship && a.PlanAction != PlanShip)
            {
                a.ShipTimer -= dt;
                if (a.ShipTimer <= 0 && ob == null && LaneClear(a.X, seg.Index + 3, HalfWidth(a) + 0.1f) && !seg.Gap && !UpcomingGap(a, 3000f)) inp.AbilityDown = true;
            }

            // ---- nitro on clear straights
            if (a.Horse.Ability == Ability.Nitro && !behind)
            {
                if (!a.WantBoost && a.Fuel > 0.75f && Mathf.Abs(seg.Curve) < 2f && ob == null) a.WantBoost = true;
                if (a.WantBoost)
                {
                    if (a.Fuel < 0.45f || Mathf.Abs(seg.Curve) > 4f) a.WantBoost = false;
                    else { inp.AbilityHeld = true; if (!a.Boosting) inp.AbilityDown = true; }
                }
            }
            else a.WantBoost = false;

            // ---- the tank fires every time it has reloaded: at the player if in range (see FireMissile), otherwise up the road
            if (a.Horse.Ability == Ability.Tank && a.MissileCd <= 0) inp.AbilityDown = true;

            // ---- don't drive into the player from behind (usually)
            float gapToPlayer = player.Z - a.Z;
            if (gapToPlayer > 0 && gapToPlayer < 14 * Track.SegLen && Mathf.Abs(player.X - a.X) < 0.45f && a.PlanAction != PlanSteer)
            {
                if (!a.AvoidingPlayer)
                {
                    a.AvoidingPlayer = true;
                    if (Random.value > a.Mistake) a.TargetX = player.X > 0 ? Track.LaneX[0] : Track.LaneX[2];
                }
            }
            else if (gapToPlayer > 20 * Track.SegLen || gapToPlayer < -2 * Track.SegLen) a.AvoidingPlayer = false;

            // ---- careless wobbles (early opponents do this a lot)
            if (a.WobbleTimer > 0)
            {
                a.WobbleTimer -= dt;
                if (a.WobbleTimer <= 0) a.TargetX = NearestLane(a.X);
            }
            else if (!behind && ob == null && Random.value < a.Mistake * 0.25f * dt)
            {
                a.WobbleTimer = 0.9f;
                a.TargetX = Mathf.Clamp(a.X + (Random.value < 0.5f ? -1f : 1f) * (0.7f + Random.value * 0.6f), -1.35f, 1.35f);
            }

            if (track.Find(a.Z + a.Speed * 0.6f).Bridge) a.TargetX = Mathf.Clamp(a.TargetX, -0.6f, 0.6f);

            // ---- steer towards the target line, leaning into curves
            float aim = a.TargetX + seg.Curve * 0.03f;
            if (a.X < aim - 0.04f) inp.Right = true;
            else if (a.X > aim + 0.04f) inp.Left = true;
            return inp;
        }

        static float NearestLane(float x)
        {
            float best = Track.LaneX[0];
            foreach (float l in Track.LaneX) if (Mathf.Abs(l - x) < Mathf.Abs(best - x)) best = l;
            return best;
        }

        bool UpcomingGap(Racer a, float dist)
        {
            int i0 = track.Find(a.Z).Index, i1 = track.Find(a.Z + dist).Index;
            for (int i = i0; i <= i1; i++) if (track.Segs[i].Gap) return true;
            return false;
        }

        SpriteInst FindObstacleAhead(Racer a, float look, bool behind, out float obZ)
        {
            obZ = 0;
            int i0 = track.Find(a.Z).Index + 1, i1 = track.Find(a.Z + look).Index;
            float hw = HalfWidth(a) + 0.12f;
            for (int i = i0; i <= i1; i++)
                foreach (var sp in track.Segs[i].Sprites)
                {
                    if (sp.Destroyed || sp.Def.Kind != Collide.Obstacle) continue;
                    if (behind && !sp.Dropped) continue;
                    bool inPath = (a.X + hw > sp.Left && a.X - hw < sp.Right) || (a.TargetX + hw > sp.Left && a.TargetX - hw < sp.Right);
                    if (!inPath) continue;
                    obZ = track.Segs[i].Z1;
                    return sp;
                }
            return null;
        }

        bool LaneClear(float laneX, int segIdx, float hw)
        {
            for (int i = Mathf.Max(0, segIdx - 4); i <= Mathf.Min(track.Segs.Count - 1, segIdx + 4); i++)
                foreach (var sp in track.Segs[i].Sprites)
                {
                    if (sp.Destroyed || sp.Def.Kind != Collide.Obstacle) continue;
                    if (laneX + hw > sp.Left && laneX - hw < sp.Right) return false;
                }
            return true;
        }

        int DecidePlan(Racer a, SpriteInst ob, float obZ)
        {
            // one roll per obstacle: it can leave and re-enter the path many times on the way there
            if (a.Seen.Add(ob) && Random.value < a.Mistake) a.Missed.Add(ob);
            if (a.Missed.Contains(ob)) return PlanIgnore; // didn't see it coming

            HorseDef h = a.Horse;
            if (h.Ability == Ability.Charge && CanCharge(a) && Random.value < 0.5f) return PlanCharge;

            int segIdx = track.Find(obZ).Index;
            float hw = HalfWidth(a) + 0.1f;
            float best = float.NaN;
            foreach (float l in Track.LaneX)
                if (LaneClear(l, segIdx, hw) && (float.IsNaN(best) || Mathf.Abs(l - a.X) < Mathf.Abs(best - a.X))) best = l;
            if (!float.IsNaN(best))
            {
                a.TargetX = best;
                return PlanSteer;
            }
            return EmergencyPlan(a);
        }

        /// <summary>How a racer gets past an obstacle it can't steer around.</summary>
        int EmergencyPlan(Racer a)
        {
            HorseDef h = a.Horse;
            if (h.Ability == Ability.Charge && CanCharge(a)) return PlanCharge;
            if (h.CanJump) return PlanJump;
            if (h.Ability == Ability.Nitro && a.Fuel >= 0.3f) return PlanBoost;
            if (h.Ability == Ability.Saucer) return PlanShip;
            if (h.Ability == Ability.Tank) return PlanFire;
            return PlanIgnore;
        }
    }
}
