namespace MyModMenu
{
    // ---------- Infinite Energy and Hydration ----------
    internal static class Survival
    {
        // Runs every frame and tops the bars back up
        internal static void Run()
        {
            var player = Me.Player;
            if (player == null || player.ActiveHealthController == null) return;
            var health = player.ActiveHealthController;

            if (Plugin.InfiniteEnergy.Value)
            {
                var energy = health.Energy;
                float missing = energy.Maximum - energy.Current;
                if (missing > 1f) health.ChangeEnergy(missing, null);
            }

            if (Plugin.InfiniteHydration.Value)
            {
                var water = health.Hydration;
                float missing = water.Maximum - water.Current;
                if (missing > 1f) health.ChangeHydration(missing, null);
            }
        }
    }
}
