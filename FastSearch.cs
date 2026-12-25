using System.Reflection;
using EFT.InventoryLogic.Operations;
using HarmonyLib;
using SPTushonka.Reflection.Patching;

namespace MyModMenu
{
    // ---------- Fast Search ----------
    // The game's search job has its own "instant" switch. We flip it just before the job starts
    internal class FastSearchPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod() =>
            AccessTools.Method(typeof(SinglePlayerSearchContentOperation), "ExecuteInternal");

        [PatchPrefix]
        private static void Prefix(SinglePlayerSearchContentOperation __instance)
        {
            if (Plugin.FastSearch.Value) __instance.Instant = true;
        }
    }
}
