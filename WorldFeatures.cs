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

    // ---------- Open the door you're looking at ----------
    internal static class AimedDoor
    {
        private const float Reach = 6f;   // how far away it works, in meters

        internal static void Open()
        {
            var camera = Camera.main;
            if (Me.Player == null || camera == null) return;   // only works in a raid

            // Shoot an invisible line out of the middle of your view and find the nearest door on it
            WorldInteractiveObject door = null;
            float nearest = float.MaxValue;
            foreach (var hit in Physics.RaycastAll(camera.transform.position, camera.transform.forward, Reach))
            {
                if (hit.distance >= nearest || hit.collider == null) continue;

                var found = hit.collider.GetComponentInParent<WorldInteractiveObject>();
                // Containers and switches count as "interactive" too, so skip them
                if (found == null || found.TryCast<LootableContainer>() != null || found.TryCast<Switch>() != null) continue;

                door = found;
                nearest = hit.distance;
            }

            if (door == null) { Notices.Show("Door", false, "NONE"); return; }

            if (door.DoorState == EDoorState.Locked) door.SetDoorState(EDoorState.Shut, true);   // unlock it
            if (door.DoorState != EDoorState.Shut) return;   // already open, or can't be opened

            door.Interact(EInteractionType.Open);
            Notices.Show("Door", true, "OPENED");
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
