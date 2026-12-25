using Comfort.Common;
using EFT.UI;

namespace MyModMenu
{
    // ---------- UI sounds. We borrow the game's own, so they fit in with Tarkov ----------
    internal static class Sounds
    {
        internal static void Hover() => Play(EUISoundType.ButtonOver);
        internal static void Click() => Play(EUISoundType.ButtonClick);
        internal static void Switch() => Play(EUISoundType.MenuCheckBox);
        internal static void Open() => Play(EUISoundType.MenuInspectorWindowOpen);
        internal static void Close() => Play(EUISoundType.MenuInspectorWindowClose);

        private static bool warned;

        private static void Play(EUISoundType sound)
        {
            if (!Plugin.UiSounds.Value) return;

            // A missing sound should never break the menu
            try
            {
                if (Singleton<GUISounds>.Instantiated) Singleton<GUISounds>.Instance.PlayUISound(sound);
            }
            catch (System.Exception error)
            {
                if (!warned) Plugin.Logger.LogWarning("UI sounds failed: " + error.Message);
                warned = true;
            }
        }
    }
}
