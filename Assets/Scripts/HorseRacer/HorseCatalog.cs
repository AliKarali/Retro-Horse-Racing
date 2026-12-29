using UnityEngine;

namespace HorseRacer
{
    public enum Ability { None, Charge, Gun, QuickRecovery, SpeedBomb, Nitro, Armor, Saucer, Tank }

    /// <summary>How a horse looks: decides which extra bits HorseDrawer paints on top of the base horse.</summary>
    public enum Look { Plain, Mustang, Sea, Outlaw, Zombie, GasMask, Nitro, Armor, Alien, Tank }

    public class HorseDef
    {
        public int Id;
        public string Name, Description, AbilityText;
        public int TopKmh;
        public Ability Ability;
        public Look Look;
        public Color32 Coat, CoatLight, CoatDark, Mane, Blanket, BlanketText;
        public string Number;

        /// <summary>Top speed in world units per second (240 km/h = RaceGame.MaxSpeed).</summary>
        public float MaxSpeed { get { return RaceGame.MaxSpeed * TopKmh / 240f; } }

        /// <summary>Horses whose jump button does something else can't jump.</summary>
        public bool CanJump { get { return Ability != Ability.Charge && Ability != Ability.Nitro && Ability != Ability.Saucer && Ability != Ability.Tank; } }
    }

    public static class Horses
    {
        static Color32 C(int hex) { return PixelBuffer.C(hex); }

        static HorseDef H(int id, string name, int kmh, Ability ab, Look look, int coat, int light, int dark, int mane, int blanket, string number, string desc, string abilityText)
        {
            return new HorseDef
            {
                Id = id, Name = name, TopKmh = kmh, Ability = ab, Look = look,
                Coat = C(coat), CoatLight = C(light), CoatDark = C(dark), Mane = C(mane), Blanket = C(blanket),
                BlanketText = C(0x1a237e), Number = number, Description = desc, AbilityText = abilityText
            };
        }

        public static readonly HorseDef[] All =
        {
            H(0, "STANDARD HORSE", 240, Ability.None, Look.Plain, 0x9c5a2c, 0xc27a3e, 0x6e3b1a, 0x2b1a10, 0xd32f2f, "7",
                "THE ORIGINAL. FOUR LEGS THAT SPIN LIKE WHEELS, FIVE GEARS AND A CHROME EXHAUST.",
                "NO SPECIAL ABILITY"),
            H(1, "BLUE HORSE", 240, Ability.None, Look.Plain, 0x2f6fd6, 0x5c95ec, 0x1c4597, 0x0d1f4d, 0xfdd835, "1",
                "WHY ARE YOU BLUE?",
                "NO SPECIAL ABILITY"),
            H(2, "MUSTANG", 200, Ability.Charge, Look.Mustang, 0x8a4a22, 0xb06a34, 0x5a2c10, 0x1a0e06, 0x2e7d32, "2",
                "ALL MUSCLE UP FRONT: HUGE FRONT LEGS, TINY BACK LEGS. CAN'T JUMP, BUT CHARGES SCREAMING THROUGH ANYTHING.",
                "SPACE: 3 SMASHING CHARGES, THEN AN 8 SEC REST"),
            H(3, "SEA HORSE", 240, Ability.None, Look.Sea, 0x1fa3a0, 0x4fd1c5, 0x0f6e6b, 0xff8a65, 0x0277bd, "3",
                "FRESH OUT OF THE OCEAN AND STILL A LITTLE DAMP. FINS INCLUDED.",
                "NO SPECIAL ABILITY"),
            H(4, "NO HONOR AMONG HORSES", 240, Ability.Gun, Look.Outlaw, 0x3e2a1e, 0x5d4030, 0x24170f, 0x111111, 0x6d4c41, "4",
                "A WANTED OUTLAW WITH A SIX-SHOOTER. EVERY 8 SECONDS HE FIRES A BULLET STRAIGHT AHEAD AT WHOEVER IS IN FRONT.",
                "FIRES A BULLET FORWARD EVERY 8 SEC"),
            H(5, "ZOMBIE HORSE", 200, Ability.QuickRecovery, Look.Zombie, 0x7d8f69, 0x9fb38a, 0x55634a, 0x2d2a26, 0x4e342e, "5",
                "IT DIED ONCE. IT DID NOT TAKE. SLOWER NOW, BUT IT PULLS ITSELF BACK TOGETHER FAST.",
                "RECOVERS FROM CRASHES TWICE AS FAST"),
            H(6, "TOXIC HORSE", 280, Ability.SpeedBomb, Look.GasMask, 0x7cb342, 0xaed581, 0x4b7a1e, 0x1f2a14, 0xfdd835, "6",
                "A GREEN HORSE IN A GAS MASK, FULL OF SOMETHING VOLATILE. ONCE IT PASSES 180 KM/H, DROPPING BELOW 180 BLOWS IT UP.",
                "TOP 280 - BELOW 180 AFTER PASSING IT = BOOM"),
            H(7, "NITRO HORSE", 300, Ability.Nitro, Look.Nitro, 0x263238, 0x455a64, 0x101518, 0xff6d00, 0xff6d00, "7",
                "TWO TANKS OF LAUGHING GAS STRAPPED TO THE RUMP. TOPS OUT AT 300 KM/H ON BOOST.",
                "HOLD JUMP TO BOOST - NEEDS 30% FUEL TO IGNITE"),
            H(8, "ARMORED HORSE", 180, Ability.Armor, Look.Armor, 0x8d6e63, 0xa98274, 0x5d4037, 0x3e2723, 0x546e7a, "8",
                "PLATED IN STEEL. SHRUGS OFF 3 OBSTACLES BEFORE IT CRASHES. WALLS STILL KILL IT INSTANTLY.",
                "ABSORBS 3 OBSTACLE HITS"),
            H(9, "ALIEN HORSE", 240, Ability.Saucer, Look.Alien, 0x9575cd, 0xb39ddb, 0x5e35b1, 0x76ff03, 0x76ff03, "9",
                "NOT FROM AROUND HERE. TURNS INTO A SAUCER THAT HOVERS OVER OBSTACLES AND GAPS AT 120 KM/H.",
                "JUMP: SAUCER MODE - WALLS STILL HURT"),
            H(10, "CV 9040 BILL", 200, Ability.Tank, Look.Tank, 0x556b2f, 0x6b8e23, 0x3b4a20, 0x2e3a18, 0x1565c0, "10",
                "A SWEDISH INFANTRY FIGHTING VEHICLE. IT IS A REFERENCE TO MAIN BACKGROUND MUSIC WHICH ACTUALLY PLAYS IN THE ARMORED VEHICLES DEMONSTRATION VIDEO. THE VERSION IN THE GAME IS A REMIX MADE BY TACHY BUNKER.",
                "JUMP: FIRES A BILL MISSILE"),
        };
    }

    public static class Regions
    {
        public const int Count = 10;
        public const int SunsetCity = 0, WhisperForest = 1, SunnyBeach = 2, Desert = 3, DeadForest = 4,
            Facility = 5, NeonCity = 6, Kingdom = 7, Space = 8, Mountains = 9;

        public static readonly string[] Names =
        {
            "SUNSET CITY", "WHISPER FOREST", "SUNNY BEACH", "DESERT", "DEAD FOREST",
            "FACILITY", "NEON CITY", "KINGDOM", "SPACE", "MOUNTAINS"
        };

        /// <summary>Colour used for each region on the progress bar.</summary>
        public static readonly int[] BarColors =
        {
            0xb85c8a, 0x2e7d32, 0x1e88e5, 0xe0a040, 0x6d5f7a, 0x8a9a7a, 0xff2bd6, 0x43a047, 0x5c6bc0, 0xe0f0ff
        };
    }

    /// <summary>
    /// The career: each race is one region against that region's rival, starting with the three arcade regions.
    /// After those the rivals get faster, with the CV 9040 as the final boss; how careful each rival is (RaceGame.RivalMistake)
    /// makes every race harder than the last. The rival of region R is horse R + 1.
    /// </summary>
    public static class Career
    {
        static readonly int[] RegionOrder =
        {
            Regions.SunsetCity,     // Blue 240, very careless
            Regions.WhisperForest,  // Mustang 200
            Regions.SunnyBeach,     // Sea 240
            Regions.Kingdom,        // Armored 180
            Regions.DeadForest,     // Zombie 200
            Regions.Desert,         // Outlaw 240 + gun
            Regions.Space,          // Alien 240 + saucer
            Regions.Facility,       // Toxic 280
            Regions.NeonCity,       // Nitro 300
            Regions.Mountains       // CV 9040: rockets
        };

        public static int Region(int race) { return RegionOrder[race]; }
        public static string RegionName(int race) { return Regions.Names[RegionOrder[race]]; }
        /// <summary>The horse you race against, and win.</summary>
        public static int RivalHorse(int race) { return RegionOrder[race] + 1; }
        /// <summary>The race that unlocks a horse (-1 for the standard horse).</summary>
        public static int RaceFor(int horse) { return System.Array.IndexOf(RegionOrder, horse - 1); }
        /// <summary>The horse a number of steps along in the order they are unlocked.</summary>
        public static int StepHorse(int horse, int step)
        {
            int n = Horses.All.Length;
            int pos = (RaceFor(horse) + 1 + step + n) % n;
            return HorseAt(pos);
        }
        public static int HorseAt(int pos) { return pos == 0 ? 0 : RivalHorse(pos - 1); }
    }

    /// <summary>Career progress, selected horse, settings and Timegate best — all in PlayerPrefs.</summary>
    public static class Progress
    {
        const string WonKey = "HorsePower_CareerWon";
        const string HorseKey = "HorsePower_Horse";
        const string TimegateKey = "HorsePower_TimegateBest";
        const string MusicKey = "HorsePower_MusicVolume";
        const string SfxKey = "HorsePower_SfxVolume";
        const string CrtKey = "HorsePower_Crt";

        public const int CareerRaces = 10;

        static int Won { get { return PlayerPrefs.GetInt(WonKey, 0); } }

        // wins are stored per rival horse, so saves survive changes to the race order
        public static bool IsWon(int race) { return IsUnlocked(Career.RivalHorse(race)); }

        public static void SetWon(int race)
        {
            PlayerPrefs.SetInt(WonKey, Won | (1 << (Career.RivalHorse(race) - 1)));
            PlayerPrefs.Save();
        }

        public static bool IsRaceAvailable(int race) { return race == 0 || IsWon(race) || IsWon(race - 1); }

        /// <summary>Horse 0 is always available; the others are won by beating them in the career.</summary>
        public static bool IsUnlocked(int horse) { return horse == 0 || (Won & (1 << (horse - 1))) != 0; }

        public static int SelectedHorse
        {
            get
            {
                int h = Mathf.Clamp(PlayerPrefs.GetInt(HorseKey, 0), 0, Horses.All.Length - 1);
                return IsUnlocked(h) ? h : 0;
            }
            set { PlayerPrefs.SetInt(HorseKey, value); PlayerPrefs.Save(); }
        }

        public static float TimegateBest
        {
            get { return PlayerPrefs.GetFloat(TimegateKey, 0f); }
            set { PlayerPrefs.SetFloat(TimegateKey, value); PlayerPrefs.Save(); }
        }

        public static float MusicVolume
        {
            get { return PlayerPrefs.GetFloat(MusicKey, 0.8f); }
            set { PlayerPrefs.SetFloat(MusicKey, Mathf.Clamp01(value)); PlayerPrefs.Save(); }
        }

        public static float SfxVolume
        {
            get { return PlayerPrefs.GetFloat(SfxKey, 0.8f); }
            set { PlayerPrefs.SetFloat(SfxKey, Mathf.Clamp01(value)); PlayerPrefs.Save(); }
        }

        public static bool Crt
        {
            get { return PlayerPrefs.GetInt(CrtKey, 1) == 1; }
            set { PlayerPrefs.SetInt(CrtKey, value ? 1 : 0); PlayerPrefs.Save(); }
        }
    }
}
