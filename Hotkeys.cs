using BepInEx.Configuration;
using UnityEngine;

namespace MyModMenu
{
    // ---------- Keyboard shortcuts. Players change these under SETTINGS > KEYS ----------
    internal static class Hotkeys
    {
        internal class Binding
        {
            internal string Name;
            internal ConfigEntry<KeyCode> Key;
            internal ConfigEntry<bool> Feature;   // what it switches on and off
            internal System.Action Action;        // or something it does once
        }

        internal static Binding Menu;
        internal static Binding HoldToAim;   // held down, not pressed
        internal static Binding[] All;
        internal static Binding Waiting;   // the row waiting for you to press a key

        // Must run after the feature settings have been created
        internal static void Load(ConfigFile config)
        {
            Menu = Make(config, "Open Menu", KeyCode.Insert, null);
            HoldToAim = Make(config, "Hold To Aim", KeyCode.Mouse1, null);
            All = new[]
            {
                Menu,
                Make(config, "Bot ESP", KeyCode.None, Plugin.ShowBots),
                Make(config, "Loot ESP", KeyCode.None, Plugin.ShowLoot),
                Make(config, "Extract ESP", KeyCode.None, Plugin.ShowExits),
                Make(config, "Exit List", KeyCode.None, Plugin.ShowExitList),
                Make(config, "God Mode", KeyCode.None, Plugin.GodMode),
                Make(config, "Infinite Stamina", KeyCode.None, Plugin.InfiniteStamina),
                Make(config, "No Recoil", KeyCode.None, Plugin.NoRecoil),
                Make(config, "Open Aimed Door", KeyCode.None, null),
                Make(config, "Night Vision", KeyCode.None, Plugin.NightVision),
                Make(config, "Thermal Vision", KeyCode.None, Plugin.ThermalVision),
                Make(config, "Load Profile 1", KeyCode.None, null),
                Make(config, "Load Profile 2", KeyCode.None, null),
                Make(config, "Load Profile 3", KeyCode.None, null),
                Make(config, "Aimbot", KeyCode.None, Plugin.Aimbot),
                HoldToAim,
            };
            foreach (var binding in All)
            {
                if (binding.Name == "Open Aimed Door") binding.Action = AimedDoor.Open;
                if (binding.Name == "Load Profile 1") binding.Action = () => Profiles.Apply(0);
                if (binding.Name == "Load Profile 2") binding.Action = () => Profiles.Apply(1);
                if (binding.Name == "Load Profile 3") binding.Action = () => Profiles.Apply(2);
            }
        }

        private static Binding Make(ConfigFile config, string name, KeyCode start, ConfigEntry<bool> feature) =>
            new Binding { Name = name, Feature = feature, Key = config.Bind("Keys", name, start, "Hotkey") };

        // Called on every key press. Returns true if the menu should open or close
        internal static bool Press(KeyCode key)
        {
            if (key == KeyCode.None) return false;

            if (Waiting != null)
            {
                Assign(Waiting, key);
                Waiting = null;
                return false;
            }

            if (key == Menu.Key.Value) return true;

            foreach (var binding in All)
            {
                if (binding.Action != null && binding.Key.Value == key) binding.Action();

                if (binding.Feature != null && binding.Key.Value == key)
                {
                    binding.Feature.Value = !binding.Feature.Value;
                    Notices.Show(binding.Name, binding.Feature.Value);
                }
            }
            return false;
        }

        private static void Assign(Binding target, KeyCode key)
        {
            if (key == KeyCode.Escape) return;   // changed your mind

            if (key == KeyCode.Delete || key == KeyCode.Backspace)
            {
                if (target != Menu) target.Key.Value = KeyCode.None;   // the menu always needs a key
                return;
            }

            if (target != Menu && key == Menu.Key.Value) return;   // don't steal the menu's key

            // One key does one thing
            foreach (var binding in All)
                if (binding != target && binding.Key.Value == key) binding.Key.Value = KeyCode.None;
            target.Key.Value = key;
        }
    }
}
