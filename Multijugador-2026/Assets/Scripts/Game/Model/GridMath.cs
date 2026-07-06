using Game.Simulation;

namespace Game.Model
{
    public static class GridMath
    {
        public static bool IsInsideMap(int x, int y)
        {
            return x >= 0 && x < GameRules.MapSize && y >= 0 && y < GameRules.MapSize;
        }

        public static int ChebyshevDistance(int ax, int ay, int bx, int by)
        {
            int dx = ax > bx ? ax - bx : bx - ax;
            int dy = ay > by ? ay - by : by - ay;
            return dx > dy ? dx : dy;
        }

        public static bool IsAdjacent(int ax, int ay, int bx, int by)
        {
            if (ax == bx && ay == by)
                return false;

            return ChebyshevDistance(ax, ay, bx, by) == 1;
        }
    }
}
