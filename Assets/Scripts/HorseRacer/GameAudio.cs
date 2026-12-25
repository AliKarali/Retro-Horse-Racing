using UnityEngine;

namespace HorseRacer
{
    /// <summary>
    /// Real-time synthesized car engine (runs on the audio thread).
    /// The horse sounds like a 5-gear sports car.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class EngineSynth : MonoBehaviour
    {
        [System.NonSerialized] public volatile float TargetFreq = 40f;
        [System.NonSerialized] public volatile float TargetVol = 0f;
        [System.NonSerialized] public volatile float Throttle = 0f;

        float sampleRate = 48000f;
        double ph1, ph2, ph3;
        float freq = 40f, vol, lp, lp2, thr;
        uint noise = 22222;

        void Awake()
        {
            sampleRate = AudioSettings.outputSampleRate;
        }

        float Noise()
        {
            noise ^= noise << 13; noise ^= noise >> 17; noise ^= noise << 5;
            return (noise & 0xFFFF) / 32768f - 1f;
        }

        void OnAudioFilterRead(float[] data, int channels)
        {
            float tf = TargetFreq, tv = TargetVol, tt = Throttle;
            float sr = sampleRate;
            for (int i = 0; i < data.Length; i += channels)
            {
                freq += (tf - freq) * 0.0006f;
                vol += (tv - vol) * 0.0004f;
                thr += (tt - thr) * 0.0005f;

                ph1 += freq / sr; if (ph1 >= 1) ph1 -= 1;
                ph2 += freq * 0.5 / sr; if (ph2 >= 1) ph2 -= 1;
                ph3 += freq * 2.01 / sr; if (ph3 >= 1) ph3 -= 1;

                float saw = (float)(ph1 * 2 - 1);
                float sq = ph2 < 0.5 ? 0.8f : -0.8f;
                float pop = ph1 < 0.12 ? 1f : -0.15f;          // combustion pulses
                float hi = (float)(ph3 * 2 - 1);
                float raw = saw * 0.35f + sq * 0.25f + pop * (0.25f + thr * 0.25f) + hi * 0.08f * thr + Noise() * (0.04f + 0.06f * thr);

                float cut = 0.12f + 0.25f * thr;
                lp += (raw - lp) * cut;
                lp2 += (lp - lp2) * 0.5f;
                float s = lp2 * vol;
                for (int c = 0; c < channels; c++) data[i + c] = s;
            }
        }
    }

    /// <summary>Generates all sound effects procedurally and plays them.</summary>
    public class GameAudio : MonoBehaviour
    {
        const int SR = 44100;
        const string MusicResource = "Music/stridsfordon-menumusic";
        const float MusicVolume = 0.45f;
        const string MusicMutedPref = "HorsePower_MusicMuted";

        public EngineSynth Engine;
        AudioSource music, sfx, screech, rumble, grind;
        AudioClip explosion, jump, land, beep, go, backfire, horn, fanfare, crashThud, whoosh;
        AudioClip scream, missile, boost, fall, checkpoint, clank, drop, morph, lose, click, gunshot, warning;
        float musicVol = 0.8f, sfxVol = 0.8f;
        float engineFreqMul = 1f;

        static System.Random rng = new System.Random(5);
        static float N() { return (float)rng.NextDouble() * 2f - 1f; }

        public void Init()
        {
            musicVol = Progress.MusicVolume;
            sfxVol = Progress.SfxVolume;
            // background music: loops for as long as the game runs
            var musicClip = Resources.Load<AudioClip>(MusicResource);
            if (musicClip != null)
            {
                music = gameObject.AddComponent<AudioSource>();
                music.clip = musicClip;
                music.loop = true;
                music.volume = MusicVolume * musicVol;
                music.spatialBlend = 0;
                music.priority = 0;
                music.mute = PlayerPrefs.GetInt(MusicMutedPref, 0) == 1;
                music.Play();
            }
            else Debug.LogWarning("HorsePower: music not found at Resources/" + MusicResource);

            // engine
            var engGo = new GameObject("Engine");
            engGo.transform.SetParent(transform, false);
            var engSrc = engGo.AddComponent<AudioSource>();
            engSrc.clip = AudioClip.Create("carrier", SR, 1, SR, false);
            engSrc.loop = true;
            engSrc.spatialBlend = 0;
            Engine = engGo.AddComponent<EngineSynth>();
            engSrc.Play();

            sfx = gameObject.AddComponent<AudioSource>();
            sfx.spatialBlend = 0;

            screech = gameObject.AddComponent<AudioSource>();
            screech.clip = MakeScreech();
            screech.loop = true; screech.volume = 0; screech.spatialBlend = 0;
            screech.Play();

            rumble = gameObject.AddComponent<AudioSource>();
            rumble.clip = MakeRumble();
            rumble.loop = true; rumble.volume = 0; rumble.spatialBlend = 0;
            rumble.Play();

            grind = gameObject.AddComponent<AudioSource>();
            grind.clip = MakeGrind();
            grind.loop = true; grind.volume = 0; grind.spatialBlend = 0;
            grind.Play();

            explosion = MakeExplosion();
            jump = MakeJump();
            land = MakeLand();
            beep = MakeTone("beep", 523f, 0.18f, 0.35f);
            go = MakeTone("go", 1046f, 0.55f, 0.35f);
            backfire = MakeBackfire();
            horn = MakeHorn();
            fanfare = MakeFanfare();
            crashThud = MakeLand();
            whoosh = MakeWhoosh();
            scream = MakeScream();
            missile = MakeMissile();
            boost = MakeBoost();
            fall = MakeFall();
            checkpoint = MakeArpeggio("checkpoint", new float[] { 784, 988, 1175, 1568 }, 0.07f);
            clank = MakeClank();
            drop = MakeLand();
            morph = MakeTransform();
            gunshot = MakeGunshot();
            warning = MakeTone("warning", 1175f, 0.07f, 0.35f);
            lose = MakeArpeggio("lose", new float[] { 523, 466, 415, 349 }, 0.22f);
            click = MakeTone("click", 880f, 0.04f, 0.3f);
            sfx.volume = sfxVol;
        }

        public float MusicVol { get { return musicVol; } }
        public float SfxVol { get { return sfxVol; } }

        public void SetMusicVolume(float v)
        {
            musicVol = Mathf.Clamp01(v);
            if (music != null) music.volume = MusicVolume * musicVol;
            Progress.MusicVolume = musicVol;
        }

        public void SetSfxVolume(float v)
        {
            sfxVol = Mathf.Clamp01(v);
            if (sfx != null) sfx.volume = sfxVol;
            Progress.SfxVolume = sfxVol;
        }

        /// <summary>True when the background music is muted (remembered between launches).</summary>
        public bool MusicMuted { get { return music != null ? music.mute : PlayerPrefs.GetInt(MusicMutedPref, 0) == 1; } }

        public void ToggleMusic()
        {
            bool muted = !MusicMuted;
            if (music != null) music.mute = muted;
            PlayerPrefs.SetInt(MusicMutedPref, muted ? 1 : 0);
            PlayerPrefs.Save();
        }

        /// <summary>Pitch multiplier for the engine (a tank rumbles low, a saucer whines high).</summary>
        public void SetEngineCharacter(float freqMul) { engineFreqMul = freqMul; }

        public void SetEngine(float speedPct, float throttle, bool running)
        {
            if (Engine == null) return;
            // five gears: rpm climbs and drops back on each shift
            float gears = 5f;
            float g = Mathf.Min(speedPct * gears, gears - 0.001f);
            int gear = (int)g;
            float rpm = g - gear;
            if (speedPct < 0.02f) rpm = 0;
            float freq = 38f + rpm * 95f + gear * 12f + throttle * 10f;
            Engine.TargetFreq = freq * engineFreqMul;
            Engine.Throttle = throttle;
            Engine.TargetVol = running ? (0.22f + 0.12f * throttle + speedPct * 0.08f) * sfxVol : 0f;
        }

        public void SetScreech(float v) { if (screech != null) screech.volume = Mathf.Lerp(screech.volume, Mathf.Clamp01(v) * 0.35f * sfxVol, 0.25f); }
        public void SetRumble(float v) { if (rumble != null) rumble.volume = Mathf.Lerp(rumble.volume, Mathf.Clamp01(v) * 0.5f * sfxVol, 0.25f); }
        public void SetGrind(float v) { if (grind != null) grind.volume = Mathf.Lerp(grind.volume, Mathf.Clamp01(v) * 0.45f * sfxVol, 0.3f); }

        public void Explosion() { Explosion(1f); }
        public void Explosion(float vol) { sfx.PlayOneShot(explosion, vol); sfx.PlayOneShot(crashThud, 0.8f * vol); }
        public void Scream(float vol = 0.8f) { sfx.PlayOneShot(scream, vol); }
        public void Missile(float vol = 0.7f) { sfx.PlayOneShot(missile, vol); }
        public void Boost() { sfx.PlayOneShot(boost, 0.6f); }
        public void Fall() { sfx.PlayOneShot(fall, 0.6f); }
        public void Checkpoint() { sfx.PlayOneShot(checkpoint, 0.6f); }
        public void Clank(float vol = 0.7f) { sfx.PlayOneShot(clank, vol); }
        public void Drop(float vol = 0.6f) { sfx.PlayOneShot(drop, vol); }
        public void Gunshot(float vol = 0.7f) { sfx.PlayOneShot(gunshot, vol); }
        public void Morph() { sfx.PlayOneShot(morph, 0.5f); }
        public void Lose() { sfx.PlayOneShot(lose, 0.6f); }
        public void Click() { sfx.PlayOneShot(click, 0.4f); }
        public void Jump() { sfx.PlayOneShot(jump, 0.6f); }
        public void Land() { sfx.PlayOneShot(land, 0.7f); }
        public void Warning() { sfx.PlayOneShot(warning, 0.55f); }
        public void Beep() { sfx.PlayOneShot(beep, 0.6f); }
        public void Go() { sfx.PlayOneShot(go, 0.6f); }
        public void Backfire() { sfx.PlayOneShot(backfire, 0.5f); }
        public void Horn() { sfx.PlayOneShot(horn, 0.5f); }
        public void Fanfare() { sfx.PlayOneShot(fanfare, 0.6f); }
        public void Whoosh() { sfx.PlayOneShot(whoosh, 0.5f); }

        // ------------------------------------------------------------------ synthesis

        static AudioClip Clip(string name, float[] d)
        {
            var c = AudioClip.Create(name, d.Length, 1, SR, false);
            c.SetData(d, 0);
            return c;
        }

        static AudioClip MakeExplosion()
        {
            int n = (int)(SR * 1.8f);
            var d = new float[n];
            float lp = 0, lp2 = 0;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SR;
                float env = Mathf.Exp(-t * 2.6f);
                float cut = 0.03f + 0.5f * Mathf.Exp(-t * 7f);
                lp += (N() - lp) * cut;
                lp2 += (lp - lp2) * 0.3f;
                float boom = Mathf.Sin(2 * Mathf.PI * (60f - 25f * t) * t) * Mathf.Exp(-t * 4f);
                float crackle = (t < 0.6f && rng.NextDouble() < 0.002) ? N() * 2f : 0;
                d[i] = Mathf.Clamp((lp2 * 2.2f + boom * 0.9f + crackle) * env, -1, 1);
            }
            return Clip("explosion", d);
        }

        static AudioClip MakeJump()
        {
            int n = (int)(SR * 0.32f);
            var d = new float[n];
            double ph = 0;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SR;
                float f = 180f + 520f * (t / 0.32f) + Mathf.Sin(t * 60f) * 40f;
                ph += f / SR;
                float env = Mathf.Min(1, t * 80f) * (1 - t / 0.32f);
                d[i] = (ph % 1.0 < 0.5 ? 0.5f : -0.5f) * env * 0.6f + Mathf.Sin((float)(ph * 2 * Mathf.PI)) * env * 0.4f;
            }
            return Clip("jump", d);
        }

        static AudioClip MakeLand()
        {
            int n = (int)(SR * 0.25f);
            var d = new float[n];
            float lp = 0;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SR;
                float env = Mathf.Exp(-t * 18f);
                lp += (N() - lp) * 0.08f;
                d[i] = (Mathf.Sin(2 * Mathf.PI * (90f - 120f * t) * t) * 0.8f + lp * 1.5f) * env;
            }
            return Clip("land", d);
        }

        static AudioClip MakeTone(string name, float f, float len, float vol)
        {
            int n = (int)(SR * len);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SR;
                float env = Mathf.Min(1, t * 200f) * Mathf.Min(1, (len - t) * 30f);
                d[i] = ((t * f) % 1f < 0.5f ? vol : -vol) * env;
            }
            return Clip(name, d);
        }

        static AudioClip MakeBackfire()
        {
            int n = (int)(SR * 0.12f);
            var d = new float[n];
            float lp = 0;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SR;
                lp += (N() - lp) * 0.25f;
                d[i] = lp * 2.5f * Mathf.Exp(-t * 40f);
            }
            return Clip("backfire", d);
        }

        static AudioClip MakeHorn()
        {
            int n = (int)(SR * 0.5f);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SR;
                float env = Mathf.Min(1, t * 60f) * Mathf.Min(1, (0.5f - t) * 20f);
                float a = (t * 392f) % 1f < 0.5f ? 1 : -1;
                float b = (t * 494f) % 1f < 0.5f ? 1 : -1;
                d[i] = (a + b) * 0.2f * env;
            }
            return Clip("horn", d);
        }

        static AudioClip MakeFanfare()
        {
            float[] notes = { 523, 659, 784, 1046, 784, 1046 };
            float[] lens = { 0.12f, 0.12f, 0.12f, 0.3f, 0.12f, 0.6f };
            float total = 0; foreach (var l in lens) total += l;
            int n = (int)(SR * total);
            var d = new float[n];
            int idx = 0;
            for (int k = 0; k < notes.Length; k++)
            {
                int len = (int)(SR * lens[k]);
                for (int i = 0; i < len && idx < n; i++, idx++)
                {
                    float t = (float)i / SR;
                    float env = Mathf.Min(1, t * 100f) * Mathf.Min(1, (lens[k] - t) * 25f);
                    float sq = (t * notes[k]) % 1f < 0.5f ? 1 : -1;
                    float sq2 = (t * notes[k] * 0.5f) % 1f < 0.25f ? 1 : -1;
                    d[idx] = (sq * 0.22f + sq2 * 0.1f) * env;
                }
            }
            return Clip("fanfare", d);
        }

        static AudioClip MakeScreech()
        {
            int n = SR; // 1 second loop
            var d = new float[n];
            float bp = 0, lp = 0;
            double ph = 0;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SR;
                float f = 2300f + Mathf.Sin(t * 2 * Mathf.PI * 7f) * 180f;
                ph += f / SR;
                lp += (N() - lp) * 0.5f;
                bp = lp - bp * 0.3f;
                d[i] = (Mathf.Sin((float)(ph * 2 * Mathf.PI)) * 0.5f + bp * 0.35f) * 0.8f;
            }
            return Clip("screech", d);
        }

        static AudioClip MakeRumble()
        {
            int n = SR;
            var d = new float[n];
            float lp = 0;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SR;
                lp += (N() - lp) * 0.04f;
                float bump = 0.6f + 0.4f * Mathf.Abs(Mathf.Sin(t * 2 * Mathf.PI * 9f));
                d[i] = lp * 3f * bump;
            }
            return Clip("rumble", d);
        }

        static AudioClip MakeGrind()
        {
            int n = SR;
            var d = new float[n];
            float lp = 0;
            double ph = 0;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SR;
                lp += (N() - lp) * 0.35f;
                ph += (140f + Mathf.Sin(t * 2 * Mathf.PI * 11f) * 30f) / SR;
                float saw = (float)(ph % 1.0) * 2f - 1f;
                d[i] = (lp * 0.6f + saw * 0.35f) * (0.7f + 0.3f * Mathf.Abs(Mathf.Sin(t * 2 * Mathf.PI * 23f)));
            }
            return Clip("grind", d);
        }

        /// <summary>A horse whinny pushed into a scream: wobbling, falling pitch with breathy noise.</summary>
        static AudioClip MakeScream()
        {
            float len = 0.9f;
            int n = (int)(SR * len);
            var d = new float[n];
            double ph = 0;
            float lp = 0;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SR;
                float f = 950f - 420f * (t / len) + Mathf.Sin(t * 2 * Mathf.PI * 22f) * 90f * (0.4f + t);
                ph += f / SR;
                float env = Mathf.Min(1, t * 30f) * Mathf.Pow(1 - t / len, 0.6f);
                float saw = (float)(ph % 1.0) * 2f - 1f;
                lp += (N() - lp) * 0.3f;
                d[i] = (saw * 0.45f + Mathf.Sin((float)(ph * 2 * Mathf.PI * 2)) * 0.2f + lp * 0.25f) * env;
            }
            return Clip("scream", d);
        }

        static AudioClip MakeMissile()
        {
            float len = 1.1f;
            int n = (int)(SR * len);
            var d = new float[n];
            float lp = 0;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SR;
                float env = (t < 0.05f ? t / 0.05f : 1f) * Mathf.Exp(-t * 2.2f);
                lp += (N() - lp) * (0.05f + 0.25f * Mathf.Exp(-t * 3f));
                float pop = t < 0.06f ? N() * (1 - t / 0.06f) : 0;
                d[i] = Mathf.Clamp(lp * 2.6f * env + pop, -1, 1);
            }
            return Clip("missile", d);
        }

        static AudioClip MakeBoost()
        {
            float len = 0.7f;
            int n = (int)(SR * len);
            var d = new float[n];
            float lp = 0;
            double ph = 0;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SR;
                float env = Mathf.Min(1, t * 40f) * (1 - t / len);
                lp += (N() - lp) * 0.15f;
                ph += (80f + 300f * t) / SR;
                d[i] = (lp * 2f + Mathf.Sin((float)(ph * 2 * Mathf.PI)) * 0.5f) * env;
            }
            return Clip("boost", d);
        }

        static AudioClip MakeFall()
        {
            float len = 1.2f;
            int n = (int)(SR * len);
            var d = new float[n];
            double ph = 0;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SR;
                float f = 1400f * Mathf.Pow(0.18f, t / len);
                ph += f / SR;
                float env = Mathf.Min(1, t * 50f) * Mathf.Min(1, (len - t) * 8f);
                d[i] = Mathf.Sin((float)(ph * 2 * Mathf.PI)) * 0.4f * env;
            }
            return Clip("fall", d);
        }

        static AudioClip MakeArpeggio(string name, float[] notes, float noteLen)
        {
            int per = (int)(SR * noteLen);
            int n = per * notes.Length + SR / 5;
            var d = new float[n];
            for (int k = 0; k < notes.Length; k++)
            {
                float hold = k == notes.Length - 1 ? noteLen + 0.2f : noteLen;
                int len = (int)(SR * hold);
                for (int i = 0; i < len && k * per + i < n; i++)
                {
                    float t = (float)i / SR;
                    float env = Mathf.Min(1, t * 150f) * Mathf.Min(1, (hold - t) * 20f);
                    float sq = (t * notes[k]) % 1f < 0.5f ? 1 : -1;
                    d[k * per + i] += sq * 0.22f * env;
                }
            }
            return Clip(name, d);
        }

        static AudioClip MakeClank()
        {
            float len = 0.35f;
            int n = (int)(SR * len);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SR;
                float env = Mathf.Exp(-t * 14f);
                float ring = Mathf.Sin(2 * Mathf.PI * 1230f * t) * 0.4f + Mathf.Sin(2 * Mathf.PI * 1870f * t) * 0.3f + Mathf.Sin(2 * Mathf.PI * 620f * t) * 0.3f;
                d[i] = (ring + (t < 0.01f ? N() : 0)) * env * 0.8f;
            }
            return Clip("clank", d);
        }

        static AudioClip MakeGunshot()
        {
            float len = 0.45f;
            int n = (int)(SR * len);
            var d = new float[n];
            float lp = 0;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SR;
                lp += (N() - lp) * (0.08f + 0.6f * Mathf.Exp(-t * 40f));
                float crack = Mathf.Exp(-t * 60f) * N();
                float thump = Mathf.Sin(2 * Mathf.PI * (120f - 80f * t) * t) * Mathf.Exp(-t * 18f);
                d[i] = Mathf.Clamp((crack * 0.9f + lp * 1.4f * Mathf.Exp(-t * 9f) + thump * 0.6f), -1, 1);
            }
            return Clip("gunshot", d);
        }

        static AudioClip MakeTransform()
        {
            float len = 0.6f;
            int n = (int)(SR * len);
            var d = new float[n];
            double ph = 0;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SR;
                float f = 300f + 900f * (t / len) + Mathf.Sin(t * 2 * Mathf.PI * 18f) * 120f;
                ph += f / SR;
                float env = Mathf.Min(1, t * 40f) * (1 - t / len);
                d[i] = Mathf.Sin((float)(ph * 2 * Mathf.PI)) * 0.45f * env;
            }
            return Clip("transform", d);
        }

        static AudioClip MakeWhoosh()
        {
            int n = (int)(SR * 0.9f);
            var d = new float[n];
            float lp = 0;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SR;
                float env = Mathf.Sin(Mathf.PI * t / 0.9f);
                lp += (N() - lp) * (0.02f + 0.1f * env);
                d[i] = lp * 2.5f * env;
            }
            return Clip("whoosh", d);
        }
    }
}
