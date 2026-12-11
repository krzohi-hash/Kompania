using AmigaNet.Amos.Screens;

namespace AmigaNet.Legion.Pathfinding
{
    /// <summary>
    /// Rasterizes a screen's static-terrain <see cref="Zone"/> rectangles (id &gt;= 20)
    /// into a walkability grid, so a pathfinder can query cells in O(1) instead of
    /// linear-scanning the zone list per lookup. Rebuilt lazily whenever
    /// <see cref="ScreensManager.ZoneEpoch"/> changes.
    ///
    /// Per-unit occupancy zones (id 1-20, rewritten every frame in A_RUCH - I2
    /// ranges 1-10 for the player army and 11-20 for the enemy army) are
    /// intentionally excluded - those stay dynamic and are handled by A_RUCH's
    /// existing per-tick probe check, not baked into this cached grid.
    ///
    /// Walkability is army-dependent, mirroring A_RUCH's original check
    /// (`ST == 0 || ((ST>100 && ST<120 || ST>30 && ST<41) && A == ARM)`): shop/trap
    /// zones (30-40, 100-119) are only passable for the player army.
    /// </summary>
    public class NavGrid
    {
        public const int CellSize = 8;
        private const int MinStaticZoneId = 21;

        private int builtForEpoch = -1;
        private bool[,] blockedForPlayer = new bool[0, 0];
        private bool[,] blockedForOther = new bool[0, 0];

        public int Cols { get; private set; }
        public int Rows { get; private set; }

        public void RebuildIfNeeded(ScreensManager screens)
        {
            if (builtForEpoch == screens.ZoneEpoch && Cols > 0) return;

            var (width, height) = screens.GetScreenSize();
            Cols = Math.Max(1, (width + CellSize - 1) / CellSize);
            Rows = Math.Max(1, (height + CellSize - 1) / CellSize);
            blockedForPlayer = new bool[Cols, Rows];
            blockedForOther = new bool[Cols, Rows];

            foreach (var zone in screens.GetZones())
            {
                if (zone.Number < MinStaticZoneId) continue;

                var rawX1 = Math.Max(0, Math.Min(zone.X1, zone.X2));
                var rawY1 = Math.Max(0, Math.Min(zone.Y1, zone.Y2));
                var rawX2 = Math.Min(width - 1, Math.Max(zone.X1, zone.X2));
                var rawY2 = Math.Min(height - 1, Math.Max(zone.Y1, zone.Y2));
                if (rawX2 < rawX1 || rawY2 < rawY1) continue;

                var isShopOrTrap = (zone.Number > 100 && zone.Number < 120) || (zone.Number > 30 && zone.Number < 41);

                var cellX1 = rawX1 / CellSize;
                var cellY1 = rawY1 / CellSize;
                var cellX2 = rawX2 / CellSize;
                var cellY2 = rawY2 / CellSize;

                for (var y = cellY1; y <= cellY2; y++)
                {
                    for (var x = cellX1; x <= cellX2; x++)
                    {
                        if (!isShopOrTrap) blockedForPlayer[x, y] = true;
                        blockedForOther[x, y] = true;
                    }
                }
            }

            builtForEpoch = screens.ZoneEpoch;
        }

        public bool InBounds(int cellX, int cellY) => cellX >= 0 && cellX < Cols && cellY >= 0 && cellY < Rows;

        public bool IsWalkableCell(bool isPlayerArmy, int cellX, int cellY)
        {
            if (!InBounds(cellX, cellY)) return false;
            return isPlayerArmy ? !blockedForPlayer[cellX, cellY] : !blockedForOther[cellX, cellY];
        }

        public bool IsWalkablePixel(bool isPlayerArmy, int pixelX, int pixelY)
        {
            var (cellX, cellY) = ToCell(pixelX, pixelY);
            return IsWalkableCell(isPlayerArmy, cellX, cellY);
        }

        public (int X, int Y) ToCell(int pixelX, int pixelY) => (pixelX / CellSize, pixelY / CellSize);

        public (int X, int Y) ToPixelCenter(int cellX, int cellY) => (cellX * CellSize + (CellSize / 2), cellY * CellSize + (CellSize / 2));
    }
}
