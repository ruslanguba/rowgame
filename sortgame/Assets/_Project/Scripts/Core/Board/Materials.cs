namespace Hourglass.Core.Board
{
    public enum UnitMaterial
    {
        None = 0,
        Sand = 1,
        Oil = 2,
        Water = 3
    }

    /// <summary>
    /// What a unit is made of follows from its colour id, so the 4-bit packing and every sand-only level stay as
    /// they are (ai/specs/08-density.md): ids 1-10 sand, 11-12 oil (the lightest), 13-14 water.
    /// A glass always rests settled: sand at the bottom in the order it landed, liquids above it, heavier
    /// liquids lower, equal densities in the order they arrived.
    /// </summary>
    public static class Materials
    {
        public const int FirstOil = 11;
        public const int FirstWater = 13;

        public static UnitMaterial Of(int color) =>
            color <= 0 ? UnitMaterial.None : color >= FirstWater ? UnitMaterial.Water : color >= FirstOil ? UnitMaterial.Oil : UnitMaterial.Sand;

        public static bool IsLiquid(int color) => color >= FirstOil;

        /// <summary>Higher sinks lower: sand 3, water 2, oil 1.</summary>
        public static int Density(int color)
        {
            switch (Of(color))
            {
                case UnitMaterial.Sand: return 3;
                case UnitMaterial.Water: return 2;
                case UnitMaterial.Oil: return 1;
                default: return 0;
            }
        }

        /// <summary>
        /// Index where a unit of <paramref name="color"/> comes to rest when added to a settled stack: above every
        /// unit at least as dense (it arrives last among equals), below every lighter one.
        /// </summary>
        public static int LandingIndex(byte[] cells, int count, int color)
        {
            int density = Density(color);
            int index = 0;
            while (index < count && Density(cells[index]) >= density)
            {
                index++;
            }

            return index;
        }

        /// <summary>Settles the first <paramref name="count"/> cells in place (stable sort by density, heavy first).</summary>
        public static void Settle(byte[] cells, int count)
        {
            bool hasLiquid = false;
            for (int i = 0; i < count && !hasLiquid; i++)
            {
                hasLiquid = IsLiquid(cells[i]);
            }

            if (!hasLiquid)
            {
                return; // sand only: the order is the landing order
            }

            // Insertion sort is stable and the stack is at most six units.
            for (int i = 1; i < count; i++)
            {
                byte unit = cells[i];
                int density = Density(unit);
                int j = i - 1;
                while (j >= 0 && Density(cells[j]) < density)
                {
                    cells[j + 1] = cells[j];
                    j--;
                }

                cells[j + 1] = unit;
            }
        }
    }
}
