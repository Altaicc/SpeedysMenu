using Comfort.Common;
using EFT;
using EFT.Interactive;
using UnityEngine;

namespace MyModMenu
{
    // ---------- Freeze Raid Timer ----------
    internal static class RaidTimer
    {
        private static float waited;

        // Every second, add one second to the raid's length, so the time left stays the same
        internal static void Run()
        {
            if (!Plugin.FreezeTimer.Value || RaidStartPatch.World == null || !Singleton<AbstractGame>.Instantiated)
            {
                waited = 0f;
                return;
            }

            waited += Time.unscaledDeltaTime;
            if (waited < 1f) return;
            waited -= 1f;

            var timer = Singleton<AbstractGame>.Instance.GameTimer;
            if (timer == null || !timer.SessionTime.HasValue) return;

            long longer = timer.SessionTime.Value.Ticks + System.TimeSpan.TicksPerSecond;
            timer.ChangeSessionTime(new Il2CppSystem.TimeSpan(longer));
        }
    }

    // ---------- Open All Doors ----------
    internal static class Doors
    {
        internal static void OpenAll()
        {
            if (RaidStartPatch.World == null) return;   // only works in a raid

            int opened = 0;

            // Find every door on the map
            foreach (var door in Object.FindObjectsOfType<Door>())
            {
                // Leave sealed and already open doors alone
                if (door.DoorState == EDoorState.Locked) door.SetDoorState(EDoorState.Shut, true);
                if (door.DoorState != EDoorState.Shut) continue;

                door.Interact(EInteractionType.Open);
                opened++;
            }

            Plugin.Logger.LogInfo("Opened " + opened + " doors");
        }
    }
}
