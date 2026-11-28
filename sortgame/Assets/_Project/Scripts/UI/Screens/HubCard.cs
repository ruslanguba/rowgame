using System;
using System.Collections.Generic;
using Hourglass.Gameplay.Visual;
using Hourglass.UI.Kit;
using UnityEngine;

namespace Hourglass.UI.Screens
{
    /// <summary>
    /// A row of the Shop or Events list: a section header (only <see cref="Section"/> set) or a card with an icon,
    /// texts, an optional progress bar or tile strip and one action button. Built by the flow, drawn by the hub.
    /// </summary>
    public sealed class HubCard
    {
        public string Section { get; set; }
        public string Title { get; set; }
        public string Body { get; set; }

        /// <summary>Re-evaluated twice a second (timers); replaces <see cref="Body"/> when set.</summary>
        public Func<string> LiveBody { get; set; }

        public IconKind Icon { get; set; } = IconKind.Star;

        /// <summary>Illustration name (<see cref="ArtIds"/>); when delivered it replaces the tinted icon disc.</summary>
        public string Art { get; set; }
        public Color Tint { get; set; } = UiStyle.Primary;
        public string ActionLabel { get; set; }
        public IconKind? ActionIcon { get; set; }
        public Color ActionColor { get; set; } = UiStyle.Primary;
        public Action OnAction { get; set; }
        public bool ActionEnabled { get; set; } = true;

        /// <summary>0..1 shows a bar; negative hides it.</summary>
        public float Progress { get; set; } = -1f;

        public string ProgressLabel { get; set; }
        public IReadOnlyList<HubTile> Tiles { get; set; }

        /// <summary>Done for today: the card shows a check mark instead of a dead button and recedes.</summary>
        public bool Completed { get; set; }

        /// <summary>Draws the card with a gold rim: something to claim.</summary>
        public bool Highlight { get; set; }

        public static HubCard Header(string text) => new HubCard { Section = text };
    }
}
