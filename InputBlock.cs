using System.Reflection;
using EFT;
using EFT.InputSystem;
using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using SPTushonka.Reflection.Patching;

namespace MyModMenu
{
    // ---------- Stops the game reacting to your mouse and keys while the menu is open ----------

    // Button presses: shooting, reloading, grenades and so on
    internal class BlockCommandsPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod() =>
            AccessTools.Method(typeof(GamePlayerOwner), "TranslateCommand");

        [PatchPrefix]
        private static bool Prefix(ECommand command, ref InputNode.ETranslateResult __result)
        {
            if (!Menu.IsOpen) return true;

            // Let "you released a button" messages through, or the game thinks you're still holding it
            if (command.ToString().Contains("End")) return true;

            __result = InputNode.ETranslateResult.Block;
            return false;
        }
    }

    // Movement of the mouse and movement keys
    internal class BlockAxesPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod() =>
            AccessTools.Method(typeof(GamePlayerOwner), "TranslateAxes");

        [PatchPrefix]
        private static void Prefix(ref Il2CppStructArray<float> axes)
        {
            if (!Menu.IsOpen || axes == null) return;

            // Set every direction to "not moving"
            for (int i = 0; i < axes.Length; i++) axes[i] = 0f;
        }
    }
}
