using System.Reflection;
using EFT;
using HarmonyLib;
using SPTushonka.Reflection.Patching;

namespace MyModMenu
{
    // A "patch" runs our code whenever the game runs one of its own functions.

    // When a raid starts, remember the game world (it knows who the player is)
    internal class RaidStartPatch : ModulePatch
    {
        internal static GameWorld World;

        // Which of the game's functions are we hooking into?
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(GameWorld), "OnGameStarted");
        }

        // "Postfix" means: run this after the game's function
        [PatchPostfix]
        private static void Postfix(GameWorld __instance)
        {
            World = __instance;
            Plugin.Logger.LogInfo("Raid started");
        }
    }

    // Runs every frame and refills your stamina if the setting is on
    internal static class StaminaFeature
    {
        internal static void Run()
        {
            if (!Plugin.InfiniteStamina.Value) return;

            // Not in a raid? Then there is nothing to do
            if (RaidStartPatch.World == null) return;

            var player = RaidStartPatch.World.MainPlayer;
            if (player == null) return;

            var physical = player.Physical;
            if (physical == null) return;

            float full = physical.StaminaCapacity;

            if (physical.Stamina != null) physical.Stamina.Current = full;           // legs
            if (physical.HandsStamina != null) physical.HandsStamina.Current = full; // arms
        }
    }
}
