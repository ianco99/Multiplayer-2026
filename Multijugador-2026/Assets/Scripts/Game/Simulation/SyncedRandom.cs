using Game.Model;

namespace Game.Simulation
{
    public static class SyncedRandom
    {
        private const long Multiplier = 1103515245L;
        private const long Increment = 12345L;
        private const long Modulus = 0x7FFFFFFFL;

        public static void Seed(GameModel model, long seed)
        {
            model.rngState = seed & Modulus;
        }

        public static int Next(GameModel model)
        {
            model.rngState = (Multiplier * model.rngState + Increment) & Modulus;
            return (int)model.rngState;
        }

        public static int Range(GameModel model, int minInclusive, int maxInclusive)
        {
            int span = maxInclusive - minInclusive + 1;
            int raw = Next(model) % span;

            if (raw < 0)
                raw += span;

            return minInclusive + raw;
        }
    }
}
