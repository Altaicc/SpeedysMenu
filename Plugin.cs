// "using" lines let us use code that other people have already written
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;

namespace MyModMenu
{
    // This label tells BepInEx that this is a mod: unique ID, name, version
    [BepInPlugin("com.yourname.mymodmenu", "My Mod Menu", Version)]
    public class Plugin : BasePlugin
    {
        // Raise this before every release, or the updater won't notice it
        internal const string Version = "1.11.0";

        // "static" lets other files, like Menu.cs, use these
        internal static ManualLogSource Logger;
        internal static ConfigEntry<bool> InfiniteStamina;
        internal static ConfigEntry<bool> ShowSkeleton;
        internal static ConfigEntry<bool> ShowBots;
        internal static ConfigEntry<bool> ShowBoxes;
        internal static ConfigEntry<bool> ShowNames;
        internal static ConfigEntry<bool> ShowDistance;
        internal static ConfigEntry<bool> FreezeTimer;
        internal static ConfigEntry<bool> ShowVersion;
        internal static ConfigEntry<float> MenuOpacity;
        internal static ConfigEntry<float> EspRange;
        internal static ConfigEntry<bool> ShowLoot;
        internal static ConfigEntry<float> LootRange;
        internal static ConfigEntry<int> LootMinValue;
        internal static ConfigEntry<bool> InfiniteEnergy;
        internal static ConfigEntry<bool> InfiniteHydration;
        internal static ConfigEntry<bool> InfiniteAmmo;
        internal static ConfigEntry<bool> NoRecoil;
        internal static ConfigEntry<bool> NoSway;
        internal static ConfigEntry<bool> NoMalfunctions;
        internal static ConfigEntry<bool> GodMode;
        internal static ConfigEntry<bool> NoWeight;
        internal static ConfigEntry<bool> NoFallDamage;

        // BepInEx runs Load() once, when the game starts
        public override void Load()
        {
            Logger = Log;
            Logger.LogInfo("Hello from my mod menu!");

            InfiniteStamina = Config.Bind("Player", "Infinite Stamina", false, "Stamina never runs out");

            GodMode = Config.Bind("Player", "God Mode", false, "You take no damage");
            NoWeight = Config.Bind("Player", "No Weight Limit", false, "Your gear weighs nothing");
            NoFallDamage = Config.Bind("Player", "No Fall Damage", false, "Falling never hurts");

            InfiniteEnergy = Config.Bind("Player", "Infinite Energy", false, "Energy never runs out");
            InfiniteHydration = Config.Bind("Player", "Infinite Hydration", false, "You never get thirsty");
            InfiniteAmmo = Config.Bind("Weapon", "Infinite Ammo", false, "Your gun never runs dry");
            NoRecoil = Config.Bind("Weapon", "No Recoil", false, "No kick when shooting");
            NoSway = Config.Bind("Weapon", "No Sway", false, "Your aim stays steady");
            NoMalfunctions = Config.Bind("Weapon", "No Malfunctions", false, "Your gun never jams");

            FreezeTimer = Config.Bind("World", "Freeze Raid Timer", false, "The raid clock stops counting down. NO WORKY");
            ShowVersion = Config.Bind("Settings", "Show Mod Version", true, "Show the version in the menu");
            MenuOpacity = Config.Bind("Menu", "Opacity", 0.95f, "How solid the menu background is, from 0.2 to 1");

            EspRange = Config.Bind("ESP", "Range", 200f, "Range of the ESP");


            ShowBots = Config.Bind("ESP", "Show Bots", false, "ESP: Show Bots");
            ShowBoxes = Config.Bind("ESP", "Boxes", true, "ESP: Boxes");
            ShowNames = Config.Bind("ESP", "Names", true, "ESP: Names");
            ShowDistance = Config.Bind("ESP", "Distance", true, "ESP: Distance");

            ShowSkeleton = Config.Bind("ESP", "Skeleton", true, "ESP: Skeleton");
            ShowLoot = Config.Bind("Loot", "Show Loot", false, "Label valuable items through walls");
            LootRange = Config.Bind("Loot", "Range", 100f, "How far away loot is shown");
            LootMinValue = Config.Bind("Loot", "Minimum Value", 20000, "Cheaper items are hidden (roubles)");

            Colors.Load(Config);
            Hotkeys.Load(Config);
            Updater.Check();

            // Switch on our patches
            new RaidStartPatch().Enable();
            new ApplyDamagePatch().Enable();
            new ChangeHealthPatch().Enable();
            new DestroyBodyPartPatch().Enable();
            new KillPatch().Enable();
            new WeightPatch().Enable();
            new EliteWeightPatch().Enable();
            new BlockCommandsPatch().Enable();
            new BlockAxesPatch().Enable();
            new RecoilPatch().Enable();
            new BreathPatch().Enable();
            new SwayPatch().Enable();
            new AllowMalfunctionPatch().Enable();
            new MalfunctionChancePatch().Enable();
            new AmmoPatch().Enable();

            // Put our menu into the game
            AddComponent<Menu>();
        }
    }
}