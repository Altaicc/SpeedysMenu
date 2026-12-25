using System.Reflection;
using EFT;
using EFT.HealthSystem;
using EFT.InventoryLogic;
using HarmonyLib;
using SPTushonka.Reflection.Patching;

namespace MyModMenu
{
    // A "Prefix" runs before the game's function. Returning false skips the game's function.
    // A "Postfix" runs after it, and can change the answer (__result).

    // ---------- God Mode ----------
    internal static class GodMode
    {
        // True only if God Mode is on AND this health belongs to you, not a bot
        internal static bool Protects(ActiveHealthController health)
        {
            return Plugin.GodMode.Value
                && health != null
                && health.Player != null
                && health.Player.IsYourPlayer;
        }
    }

    // Blocks damage from bullets, explosions and so on
    internal class ApplyDamagePatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod() =>
            AccessTools.Method(typeof(ActiveHealthController), "ApplyDamage");

        [PatchPrefix]
        private static bool Prefix(ActiveHealthController __instance, ref float __result)
        {
            if (!GodMode.Protects(__instance)) return true;
            __result = 0f;
            return false;
        }
    }

    // Blocks health loss from other things, but still lets you heal
    internal class ChangeHealthPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod() =>
            AccessTools.Method(typeof(ActiveHealthController), "ChangeHealth");

        [PatchPrefix]
        private static bool Prefix(ActiveHealthController __instance, float value)
        {
            return value >= 0f || !GodMode.Protects(__instance);
        }
    }

    // Stops limbs from being blacked out
    internal class DestroyBodyPartPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod() =>
            AccessTools.Method(typeof(ActiveHealthController), "DestroyBodyPart");

        [PatchPrefix]
        private static bool Prefix(ActiveHealthController __instance) => !GodMode.Protects(__instance);
    }

    // Stops death
    internal class KillPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod() =>
            AccessTools.Method(typeof(ActiveHealthController), "Kill");

        [PatchPrefix]
        private static bool Prefix(ActiveHealthController __instance) => !GodMode.Protects(__instance);
    }

    // ---------- No Weight Limit ----------
    internal static class Weight
    {
        private static bool wasOn;

        // True if this is YOUR gear and not a bot's
        internal static bool IsMine(InventoryEquipment equipment)
        {
            var player = Me.Player;
            return player != null && equipment != null
                && equipment.Pointer == player.InventoryController.Inventory.Equipment.Pointer;
        }

        // When you flip the switch, ask the game to add up your weight again
        internal static void Run()
        {
            var player = Me.Player;
            if (player == null) { wasOn = false; return; }
            if (Plugin.NoWeight.Value == wasOn) return;

            wasOn = Plugin.NoWeight.Value;
            player.InventoryController.Inventory.UpdateTotalWeight(null);
            player.Physical.OnWeightUpdated();
        }
    }

    internal class WeightPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod() =>
            AccessTools.Method(typeof(InventoryEquipment), "GetEquipmentWeight");

        [PatchPostfix]
        private static void Postfix(InventoryEquipment __instance, ref float __result)
        {
            if (Plugin.NoWeight.Value && Weight.IsMine(__instance)) __result = 0f;
        }
    }

    // Same again, for characters with the maxed-out Strength skill
    internal class EliteWeightPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod() =>
            AccessTools.Method(typeof(InventoryEquipment), "GetEquipmentWeightEliteSkill");

        [PatchPostfix]
        private static void Postfix(InventoryEquipment __instance, ref float __result)
        {
            if (Plugin.NoWeight.Value && Weight.IsMine(__instance)) __result = 0f;
        }
    }

    // ---------- No Fall Damage ----------
    internal static class FallDamage
    {
        private static float normalHeight = -1f;   // -1 means "we haven't changed anything"

        // Runs every frame
        internal static void Run()
        {
            if (RaidStartPatch.World == null)
            {
                normalHeight = -1f;   // left the raid, so forget the old value
                return;
            }

            var player = RaidStartPatch.World.MainPlayer;
            if (player == null || player.ActiveHealthController == null) return;
            var health = player.ActiveHealthController;

            if (Plugin.NoFallDamage.Value)
            {
                if (normalHeight < 0f) normalHeight = health.FallSafeHeight;
                health.FallSafeHeight = 999999f;   // every height counts as safe
            }
            else if (normalHeight >= 0f)
            {
                health.FallSafeHeight = normalHeight;   // put it back
                normalHeight = -1f;
            }
        }
    }
}
