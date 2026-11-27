using System;
using UnityEngine;

namespace Hourglass.UI.Screens
{
    /// <summary>What the Home tab shows: the current sand-art bottle and the side buttons.</summary>
    public sealed class HubHome
    {
        public int Chapter { get; set; }
        public int ChapterCount { get; set; }
        public Color[] Layers { get; set; } = Array.Empty<Color>();
        public int Filled { get; set; }
        public bool ChestReady { get; set; }
        public int NextLevel { get; set; }
        public bool DailyBadge { get; set; }
        public int JarCoins { get; set; }
        public float JarFill { get; set; }
        public bool JarBadge { get; set; }
        public string OfferTimer { get; set; }
    }
}
