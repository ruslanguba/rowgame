using System;
using System.Collections.Generic;
using Hourglass.Core.Levels;
using UnityEngine;

namespace Hourglass.Gameplay.Config
{
    /// <summary>One shipped level as authored data. Written by the editor generator, validated by the solver.</summary>
    [Serializable]
    public sealed class LevelEntry
    {
        [SerializeField] private string _id = "L00";
        [SerializeField, Range(2, 6)] private int _capacity = 4;
        [SerializeField, Tooltip("Glasses separated by '|', hex colour units bottom to top, '#' = cannot flip.")]
        private string _layout = "";
        [SerializeField, Min(0)] private int _flips;
        [SerializeField, Min(1)] private int _moveLimit = 20;
        [SerializeField, Min(0)] private int _minMoves;
        [SerializeField] private int _seed;
        [SerializeField, Tooltip("Tutorial hint shown on this level, empty for none.")]
        private string _tutorial = "";
        [SerializeField, Tooltip("A shortest solution from the start (LevelCodec moves). Hints on this path are instant.")]
        private string _solution = "";

        public string Id => _id;
        public int Capacity => _capacity;
        public string Layout => _layout;
        public int Flips => _flips;
        public int MoveLimit => _moveLimit;
        public int MinMoves => _minMoves;
        public int Seed => _seed;
        public string Tutorial => _tutorial;
        public string Solution => _solution;

        public LevelEntry(string id, int capacity, string layout, int flips, int moveLimit, int minMoves, int seed, string tutorial)
        {
            _id = id;
            _capacity = capacity;
            _layout = layout;
            _flips = flips;
            _moveLimit = moveLimit;
            _minMoves = minMoves;
            _seed = seed;
            _tutorial = tutorial;
        }

        public LevelSpec ToSpec() => LevelCodec.Decode(_capacity, _layout, _flips, _moveLimit, _minMoves);

        public List<Hourglass.Core.Board.Move> SolutionMoves() => LevelCodec.DecodeMoves(_solution);

#if UNITY_EDITOR
        public void EditorSetSolution(string solution) => _solution = solution;
#endif
    }

    /// <summary>The ordered list of levels the map shows.</summary>
    [CreateAssetMenu(menuName = "Hourglass/Level Catalog", fileName = "LevelCatalog")]
    public sealed class LevelCatalog : ScriptableObject
    {
        [SerializeField] private List<LevelEntry> _levels = new List<LevelEntry>();

        public IReadOnlyList<LevelEntry> Levels => _levels;
        public int Count => _levels.Count;

        public LevelEntry Get(int index) => _levels[index];

#if UNITY_EDITOR
        /// <summary>Editor-only: replaces the content (used by the generator tool).</summary>
        public void ReplaceAll(IEnumerable<LevelEntry> levels)
        {
            _levels = new List<LevelEntry>(levels);
        }
#endif
    }
}
