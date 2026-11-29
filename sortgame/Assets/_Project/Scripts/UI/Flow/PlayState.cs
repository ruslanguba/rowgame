using System;
using System.Collections.Generic;
using Hourglass.Core.Session;
using UnityEngine;

namespace Hourglass.UI.Flow
{
    /// <summary>
    /// The state of the attempt in progress that more than one flow reads: the session, which mode it is in, the
    /// counters analytics logs, and the flags that gate board input. A counter only one flow needs lives in that
    /// flow and is reset on <see cref="AttemptStarted"/>.
    /// </summary>
    internal sealed class PlayState
    {
        private readonly Dictionary<int, int> _attempts = new Dictionary<int, int>();

        public GameSession Session { get; private set; }

        /// <summary>The campaign level index, or -1 in a side mode.</summary>
        public int Level { get; private set; } = -1;

        /// <summary>Index into the Density lab catalog while a lab level runs (spec 08), otherwise -1.</summary>
        public int Lab { get; private set; } = -1;

        public bool Daily { get; private set; }
        public float LevelStartTime { get; private set; }

        public int BoostersUsed { get; set; }
        public int Continues { get; set; }

        /// <summary>The HUD coin counter waits for the flying reward coins instead of jumping.</summary>
        public bool CoinRollPending { get; set; }

        public bool AdShowing { get; set; }
        public bool Purchasing { get; set; }

        /// <summary>The screen was resized mid-animation; the board is rebuilt when the turn finishes.</summary>
        public bool RebuildPending { get; set; }

        public bool InSideMode => Lab >= 0 || Daily;

        /// <summary>The 1-based level for analytics, 0 outside a campaign level.</summary>
        public int LevelForLog => Session != null && Level >= 0 ? Level + 1 : 0;

        public bool AcceptsInput => Session != null && !Session.IsOver && !AdShowing && !Purchasing;

        /// <summary>Raised by <see cref="Begin"/>, after the new session is in place.</summary>
        public event Action AttemptStarted;

        /// <summary>Starts an attempt; the counters of the previous one are cleared.</summary>
        public void Begin(GameSession session, int level, int lab, bool daily)
        {
            Session = session;
            Level = level;
            Lab = lab;
            Daily = daily;
            BoostersUsed = 0;
            Continues = 0;
            LevelStartTime = Time.realtimeSinceStartup;
            AttemptStarted?.Invoke();
        }

        /// <summary>Leaves the attempt. The campaign level index stays: the win popup and Retry still refer to it.</summary>
        public void End()
        {
            Session = null;
            Lab = -1;
            Daily = false;
            RebuildPending = false;
            CoinRollPending = false; // never leave the counter frozen if the player moves on before coins land
        }

        /// <summary>Counts attempts per campaign level within this run of the game; returns the new count.</summary>
        public int NextAttempt(int level)
        {
            _attempts.TryGetValue(level, out int attempt);
            _attempts[level] = ++attempt;
            return attempt;
        }
    }
}
