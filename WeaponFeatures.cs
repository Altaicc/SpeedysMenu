using System;
using System.Reflection;
using Comfort.Common;
using EFT;
using EFT.Animations;
using EFT.Ballistics;
using EFT.InventoryLogic;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using UnityEngine;

namespace MyModMenu
{
    // Shortcuts, so our features only affect YOU and not the bots
    internal static class Me
    {
        internal static EFT.Player Player =>
            RaidStartPatch.World == null ? null : RaidStartPatch.World.MainPlayer;

        // Is this the gun you're holding?
        internal static bool IsHolding(Item item)
        {
            var player = Player;
            if (player == null || player.HandsController == null || item == null) return false;
            var held = player.HandsController.Item;
            return held != null && held.Pointer == item.Pointer;
        }

        // Is this your own weapon animation?
        internal static bool Owns(ProceduralWeaponAnimation animation)
        {
            var player = Player;
            return player != null && player.ProceduralWeaponAnimation != null
                && player.ProceduralWeaponAnimation.Pointer == animation.Pointer;
        }
    }

    // ---------- No Recoil ----------
    internal class RecoilPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod() =>
            AccessTools.Method(typeof(ProceduralWeaponAnimation), "Shoot");

        // "str" is how strong the kick is. "ref" lets us change it
        [PatchPrefix]
        private static void Prefix(ProceduralWeaponAnimation __instance, ref float str)
        {
            if (Plugin.NoRecoil.Value && Me.Owns(__instance)) str = 0f;
        }
    }

    // ---------- No Sway ----------
    // Turns breathing movement off just while the game calculates it, then puts the value back
    internal class BreathPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod() =>
            AccessTools.Method(typeof(BreathEffector), "Process");

        [PatchPrefix]
        private static void Prefix(BreathEffector __instance, out float __state)
        {
            __state = -1f;   // -1 means "we didn't change anything"
            if (!Plugin.NoSway.Value) return;

            var player = Me.Player;
            if (player == null || player.ProceduralWeaponAnimation == null) return;
            var mine = player.ProceduralWeaponAnimation.Breath;
            if (mine == null || mine.Pointer != __instance.Pointer) return;

            __state = __instance.Intensity;
            __instance.Intensity = 0f;
        }

        [PatchPostfix]
        private static void Postfix(BreathEffector __instance, float __state)
        {
            if (__state >= 0f) __instance.Intensity = __state;
        }
    }

    // The slow drift while aiming
    internal class SwayPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod() =>
            AccessTools.Method(typeof(ProceduralWeaponAnimation), "UpdateSwaySettings");

        [PatchPostfix]
        private static void Postfix(ProceduralWeaponAnimation __instance)
        {
            if (!Plugin.NoSway.Value || !Me.Owns(__instance)) return;
            __instance._aimSwayStrength = 0f;
            __instance._swayStrength = 0f;
        }
    }

    internal static class SwayFeature
    {
        private static bool wasOn;

        // When you flip the switch, ask the game to recalculate sway right away
        internal static void Run()
        {
            if (Plugin.NoSway.Value == wasOn) return;

            var player = Me.Player;
            if (player == null || player.ProceduralWeaponAnimation == null) return;

            wasOn = Plugin.NoSway.Value;
            player.ProceduralWeaponAnimation.UpdateSwaySettings();
        }
    }

    // ---------- No Malfunctions ----------
    internal class AllowMalfunctionPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod() =>
            AccessTools.PropertyGetter(typeof(Weapon), "AllowMalfunction");

        [PatchPostfix]
        private static void Postfix(Weapon __instance, ref bool __result)
        {
            if (Plugin.NoMalfunctions.Value && Me.IsHolding(__instance)) __result = false;
        }
    }

    internal class MalfunctionChancePatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod() =>
            AccessTools.Method(typeof(EFT.Player.FirearmController), "GetTotalMalfunctionChance");

        [PatchPostfix]
        private static void Postfix(EFT.Player.FirearmController __instance, ref float __result)
        {
            if (Plugin.NoMalfunctions.Value && Me.IsHolding(__instance.Item)) __result = 0f;
        }
    }

    // ---------- Infinite Ammo ----------
    // Each time you fire, put a new round of the same type back into the gun
    internal class AmmoPatch : ModulePatch
    {
        private static int lastFrame = -1;

        protected override MethodBase GetTargetMethod() =>
            AccessTools.Method(typeof(BallisticsCalculator), "Shoot", new[] { typeof(Shot) });

        [PatchPostfix]
        private static void Postfix(Shot shot)
        {
            if (!Plugin.InfiniteAmmo.Value || shot == null) return;
            if (shot.Parent != null || !Me.IsHolding(shot.Weapon)) return;   // skip bullet fragments and bots

            // A shotgun makes several pellets at once, but it only used one shell
            if (Time.frameCount == lastFrame) return;
            lastFrame = Time.frameCount;

            var weapon = shot.Weapon.TryCast<Weapon>();
            if (weapon == null || shot.Ammo == null) return;

            var magazine = weapon.GetCurrentMagazine();
            if (magazine == null)
            {
                Fill(weapon.Chambers, shot.Ammo);         // e.g. double-barrel shotguns
                return;
            }

            var revolver = magazine.TryCast<CylinderMagazine>();
            if (revolver != null)
            {
                Fill(revolver.Camoras, shot.Ammo);
            }
            else if (magazine.Count < magazine.MaxCount)
            {
                var round = NewRound(shot.Ammo);
                if (round != null) magazine.Cartridges.Add(round, false);
            }
        }

        // Put one round into the first empty slot
        private static void Fill(Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<Slot> slots, Item ammo)
        {
            foreach (var slot in slots)
            {
                if (slot.ContainedItem != null) continue;
                var round = NewRound(ammo);
                if (round != null) slot.Add(round, false, true);
                return;
            }
        }

        private static Item NewRound(Item ammo)
        {
            if (!Singleton<ItemFactory>.Instantiated) return null;
            string id = Guid.NewGuid().ToString("N").Substring(0, 24);   // every item needs its own ID
            return Singleton<ItemFactory>.Instance.CreateItem(id, ammo.StringTemplateId, null);
        }
    }
}
