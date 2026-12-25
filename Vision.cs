using Comfort.Common;
using EFT;
using EFT.CameraControl;
using EFT.InventoryLogic;
using RenderStackStructure.ImageEffects.TextureMaskStructure;
using UnityEngine;

namespace MyModMenu
{
    // ---------- Night and thermal vision, no goggles needed ----------
    internal static class Vision
    {
        private const string NightGoggles = "5c0558060db834001b735271";     // GPNVG-18
        private const string ThermalGoggles = "5c110624d174af029e69734c";   // T-7
        private const float MaskZoom = 3f;

        // "ours" is true while WE switched it on, so your real goggles are left alone.
        // "tidied" means we've already adjusted the picture
        private static bool ourNight, ourThermal, tidiedNight, tidiedThermal;
        private static bool toldNight, toldThermal;

        // Runs every frame
        internal static void Run()
        {
            if (Me.Player == null || !CameraManager.Exist)   // not in a raid
            {
                ourNight = ourThermal = tidiedNight = tidiedThermal = toldNight = toldThermal = false;
                return;
            }

            // The game keeps a controller for all its screen effects
            var effects = CameraManager.Instance.EffectsController;
            if (effects == null) return;

            Night(effects.NightVision);
            Thermal(effects.ThermalVision);
        }

        private static void Night(BSG.CameraEffects.INightVision vision)
        {
            bool want = Plugin.NightVision.Value;
            if (!want && !ourNight) return;
            if (vision == null) { Report(ref toldNight, "Night vision: the game has no night vision effect"); return; }
            if (vision.InProcessSwitching) return;   // wait for it to finish

            if (!want)
            {
                if (vision.On) vision.StartSwitch(false);
                ourNight = tidiedNight = toldNight = false;
            }
            else if (!vision.On)
            {
                // Without goggles the effect has no brightness or color, so borrow a real pair's settings first
                var template = Goggles<NightVisionTemplate>(NightGoggles)?.TryCast<INightVisionComponentTemplate>();
                var settings = vision.TryCast<NightVisionController>();
                if (settings != null && template != null) settings.ApplySettings(template);
                else Report(ref toldNight, "Night vision: couldn't borrow goggle settings");

                vision.StartSwitch(true);
                ourNight = true;
                tidiedNight = false;
            }
            else if (ourNight)
            {
                // The game keeps these in a "controller" that holds the effect and the goggle mask
                var controller = vision.TryCast<NightVisionController>();
                var effect = controller?._nightVisionEffect;
                var mask = controller?._textureMaskEffect;

                if (!tidiedNight && effect != null)
                {
                    tidiedNight = true;
                    effect.NoiseIntensity = 0f;   // no grain
                    effect.ApplySettings();
                    WidenMask(mask);
                }
                Report(ref toldNight, "Night vision: on, " + (effect == null ? "unknown type " + TypeName(vision.Pointer)
                    : "intensity=" + effect.Intensity + ", color=" + effect.CurrentColor + ", " + Describe(mask)));
            }
        }

        private static void Thermal(global::IThermalVision vision)
        {
            bool want = Plugin.ThermalVision.Value;
            if (!want && !ourThermal) return;
            if (vision == null) { Report(ref toldThermal, "Thermal vision: the game has no thermal effect"); return; }
            if (vision.InProcessSwitching) return;

            if (!want)
            {
                if (vision.On) vision.StartSwitch(false);
                ourThermal = tidiedThermal = toldThermal = false;
            }
            else if (!vision.On)
            {
                var template = Goggles<ThermalVisionTemplate>(ThermalGoggles)?.TryCast<IThermalVisionComponentTemplate>();
                var settings = vision.TryCast<ThermalVisionController>();
                if (settings != null && template != null) settings.ApplySettings(template);
                else Report(ref toldThermal, "Thermal vision: couldn't borrow goggle settings");

                vision.StartSwitch(true);
                ourThermal = true;
                tidiedThermal = false;
            }
            else if (ourThermal)
            {
                var controller = vision.TryCast<ThermalVisionController>();
                var mask = controller?._textureMaskEffect;

                if (!tidiedThermal)
                {
                    tidiedThermal = true;
                    WidenMask(mask);
                }
                Report(ref toldThermal, "Thermal vision: on, " + (controller == null ? "unknown type " + TypeName(vision.Pointer) : Describe(mask)));
            }
        }

        // Makes the goggle outline bigger, so it sits outside the screen
        private static void WidenMask(TextureMask mask)
        {
            if (mask == null || mask.Mask == null) return;
            mask.Size *= MaskZoom;
            mask.ApplySettings();
        }

        // Looks up a pair of goggles in the game's item list. Takes the preferred pair,
        // or any other of the same kind if that one isn't there
        private static T Goggles<T>(string preferredId) where T : Il2CppInterop.Runtime.InteropTypes.Il2CppObjectBase
        {
            if (!Singleton<ItemFactory>.Instantiated) return null;

            T other = null;
            foreach (var pair in Singleton<ItemFactory>.Instance.ItemTemplates)
            {
                var found = pair.Value.TryCast<T>();
                if (found == null) continue;
                if (pair.Key.ToString() == preferredId) return found;
                other = found;
            }
            return other;
        }

        private static string Describe(TextureMask mask) => mask == null ? "no mask found"
            : "mask=" + (mask.Mask == null ? "none" : mask.Mask.name) + " size=" + mask.Size + ", mask on=" + mask.IsEnabled;

        private static string TypeName(System.IntPtr pointer) => new Il2CppSystem.Object(pointer).GetIl2CppType().FullName;

        // Writes to the log once each time it's turned on, so we can see what happened
        private static void Report(ref bool told, string message)
        {
            if (told) return;
            told = true;
            Plugin.Logger.LogInfo(message);
        }
    }
}
