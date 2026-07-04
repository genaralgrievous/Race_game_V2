using UnityEngine;

namespace RaceGame
{
    /// <summary>The items a kart can hold. (A subset is wired up in this prototype.)</summary>
    public enum ItemType
    {
        None,
        Coin,        // defensive filler — tiny instant nudge
        Banana,      // dropped hazard
        GreenShell,  // straight projectile, bounces off walls
        RedShell,    // homing projectile that rides the spline to the kart ahead
        Mushroom,    // instant speed boost
        Star,        // invincible + blazing fast for a few seconds
        Lightning,   // shrinks & slows every rival simultaneously
        SpinyShell,  // "blue shell": flies to the leader and explodes on them
    }

    public static class ItemTypeExtensions
    {
        public static Color Color(this ItemType t) => t switch
        {
            ItemType.Coin => new Color(1f, 0.85f, 0.2f),
            ItemType.Banana => new Color(1f, 0.9f, 0.2f),
            ItemType.GreenShell => new Color(0.3f, 0.85f, 0.3f),
            ItemType.RedShell => new Color(0.9f, 0.2f, 0.2f),
            ItemType.Mushroom => new Color(1f, 0.4f, 0.5f),
            ItemType.Star => new Color(1f, 0.95f, 0.25f),
            ItemType.Lightning => new Color(0.95f, 0.85f, 0.1f),
            ItemType.SpinyShell => new Color(0.2f, 0.35f, 0.95f),
            _ => UnityEngine.Color.white,
        };

        public static string DisplayName(this ItemType t) => t switch
        {
            ItemType.GreenShell => "Green Shell",
            ItemType.RedShell => "Red Shell",
            ItemType.SpinyShell => "Blue Shell",
            _ => t.ToString(),
        };
    }
}
