using System.Collections.Generic;

namespace RaceGame
{
    /// <summary>
    /// The heart of the rubber-banding: a position-weighted draw, NOT pure RNG. Leaders
    /// pull defensive/low-impact items; the back of the pack pulls catch-up power. This is
    /// the inventory-based balancing from the design doc — no artificial speed caps.
    /// </summary>
    public static class ItemRoulette
    {
        struct Weight { public ItemType item; public float w; public Weight(ItemType i, float x){ item=i; w=x; } }

        // Three brackets by normalized position (0 = leader, 1 = last). Leaders pull
        // defensive/weak items; the back of the pack pulls the heavy catch-up power
        // (Star, Lightning, Blue Shell) — the dynamic-tension rubber-band from the design.
        static readonly Weight[] Front =
        {
            new Weight(ItemType.Coin, 4f), new Weight(ItemType.Banana, 4f),
            new Weight(ItemType.GreenShell, 2.5f), new Weight(ItemType.Mushroom, 0.6f),
        };
        static readonly Weight[] Mid =
        {
            new Weight(ItemType.GreenShell, 3f), new Weight(ItemType.RedShell, 3f),
            new Weight(ItemType.Banana, 2f), new Weight(ItemType.Mushroom, 2f),
            new Weight(ItemType.SpinyShell, 0.8f), new Weight(ItemType.Star, 0.6f),
        };
        static readonly Weight[] Back =
        {
            new Weight(ItemType.Mushroom, 3.5f), new Weight(ItemType.RedShell, 2.5f),
            new Weight(ItemType.Star, 2.5f), new Weight(ItemType.Lightning, 2f),
            new Weight(ItemType.SpinyShell, 1.8f), new Weight(ItemType.Banana, 0.6f),
        };

        /// <param name="position">1 = leader.</param>
        /// <param name="totalRacers">Field size.</param>
        public static ItemType Roll(int position, int totalRacers, System.Random rng)
        {
            float frac = totalRacers > 1 ? (position - 1f) / (totalRacers - 1f) : 0.5f;
            Weight[] table = frac < 0.34f ? Front : (frac < 0.67f ? Mid : Back);

            float total = 0f;
            foreach (var w in table) total += w.w;
            double r = rng.NextDouble() * total;
            foreach (var w in table)
            {
                r -= w.w;
                if (r <= 0) return w.item;
            }
            return table[table.Length - 1].item;
        }
    }
}
