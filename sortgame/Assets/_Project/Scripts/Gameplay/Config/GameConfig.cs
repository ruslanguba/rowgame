using System;
using Hourglass.Meta.Economy;
using Hourglass.Services.Audio;
using UnityEngine;

namespace Hourglass.Gameplay.Config
{
    /// <summary>Economy numbers as authored data; mapped to the engine-free <see cref="EconomyRules"/>.</summary>
    [Serializable]
    public sealed class EconomySettings
    {
        [SerializeField, Min(0)] private int _startCoins = 200;
        [SerializeField, Min(0)] private int _levelRewardBase = 10;
        [SerializeField, Min(0)] private int _levelRewardPerStar = 5;
        [SerializeField, Min(0)] private int _undoPrice = 60;
        [SerializeField, Min(0)] private int _extraGlassPrice = 120;
        [SerializeField, Min(0)] private int _hintPrice = 90;
        [SerializeField, Min(0)] private int _startUndo = 3;
        [SerializeField, Min(0)] private int _startExtraGlass = 1;
        [SerializeField, Min(0)] private int _startHint = 2;
        [SerializeField, Min(1)] private int _continueMoves = 5;
        [SerializeField, Min(0)] private int _continuePrice = 150;
        [SerializeField, Min(1)] private int _maxLives = 5;
        [SerializeField, Min(1)] private int _lifeRefillMinutes = 20;
        [SerializeField, Min(0)] private int _refillLivesPrice = 250;

        public EconomyRules ToRules() => new EconomyRules
        {
            StartCoins = _startCoins,
            LevelRewardBase = _levelRewardBase,
            LevelRewardPerStar = _levelRewardPerStar,
            UndoPrice = _undoPrice,
            ExtraGlassPrice = _extraGlassPrice,
            HintPrice = _hintPrice,
            StartUndo = _startUndo,
            StartExtraGlass = _startExtraGlass,
            StartHint = _startHint,
            ContinueMoves = _continueMoves,
            ContinuePrice = _continuePrice,
            MaxLives = _maxLives,
            LifeRefillMinutes = _lifeRefillMinutes,
            RefillLivesPrice = _refillLivesPrice
        };
    }

    /// <summary>Interstitial frequency rules as authored data.</summary>
    [Serializable]
    public sealed class AdSettings
    {
        [SerializeField, Min(0), Tooltip("No interstitials until this many levels are completed.")]
        private int _graceLevels = 5;
        [SerializeField, Min(1)] private int _levelsBetween = 3;
        [SerializeField, Min(0)] private int _minSecondsBetween = 60;

        public int GraceLevels => _graceLevels;
        public int LevelsBetween => _levelsBetween;
        public int MinSecondsBetween => _minSecondsBetween;
    }

    /// <summary>Root configuration asset referenced by the composition root.</summary>
    [CreateAssetMenu(menuName = "Hourglass/Game Config", fileName = "GameConfig")]
    public sealed class GameConfig : ScriptableObject
    {
        [SerializeField] private LevelCatalog _levels;
        [SerializeField, Tooltip("Density spike levels (spec 08), played from the DEV panel only.")]
        private LevelCatalog _labLevels;
        [SerializeField, Tooltip("Level of the Day pool (spec 09); empty = later levels of the main catalog stand in.")]
        private LevelCatalog _dailyLevels;
        [SerializeField] private EconomySettings _economy = new EconomySettings();
        [SerializeField] private AdSettings _ads = new AdSettings();
        [SerializeField, Tooltip("Sand colours by colour id (index 0 = id 1).")]
        private Color[] _sandColors =
        {
            new Color(0.93f, 0.33f, 0.31f), // coral red
            new Color(0.25f, 0.62f, 0.95f), // sky blue
            new Color(0.99f, 0.80f, 0.25f), // sun yellow
            new Color(0.36f, 0.78f, 0.45f), // leaf green
            new Color(0.66f, 0.42f, 0.90f), // violet
            new Color(0.98f, 0.56f, 0.20f), // orange
            new Color(0.95f, 0.50f, 0.78f), // pink
            new Color(0.25f, 0.80f, 0.80f), // teal
            new Color(0.55f, 0.38f, 0.26f), // cocoa
            new Color(0.92f, 0.92f, 0.88f)  // chalk
        };
        [SerializeField, Tooltip("Liquid colours by id: 11-12 oil, 13-14 water (spec 08).")]
        private Color[] _liquidColors =
        {
            new Color(0.98f, 0.72f, 0.18f), // 11 amber oil
            new Color(0.66f, 0.74f, 0.22f), // 12 olive oil
            new Color(0.20f, 0.78f, 0.92f), // 13 aqua water
            new Color(0.48f, 0.42f, 0.98f)  // 14 indigo water
        };
        [SerializeField] private Color _backgroundTop = new Color(0.22f, 0.12f, 0.07f);   // walnut, like the hub
        [SerializeField] private Color _backgroundBottom = new Color(0.72f, 0.40f, 0.22f); // warm amber glow
        [SerializeField, Tooltip("Source font with Latin and Cyrillic glyphs; a dynamic TMP font asset is built from it.")]
        private Font _font;
        [SerializeField, Tooltip("Material for particles (Sprites/Default) so the shader is included in builds.")]
        private Material _particleMaterial;
        [SerializeField, Tooltip("Hourglass/SandContent material: draws the layers inside a glass with volume.")]
        private Material _sandMaterial;
        [SerializeField, Tooltip("Hourglass/SandStream material: the falling sheet of sand between glasses.")]
        private Material _streamMaterial;
        [SerializeField, Tooltip("Authored clips that replace procedural sounds; empty = all procedural.")]
        private SoundBank _sounds;
        [SerializeField, Tooltip("Rendered hourglass layers; empty = procedural art.")]
        private HourglassArt _hourglassArt;
        [SerializeField, Tooltip("Generated UI illustrations (Art/UI); empty = procedural icons everywhere.")]
        private UiArt _uiArt;

        public LevelCatalog Levels => _levels;
        public LevelCatalog LabLevels => _labLevels;
        public LevelCatalog DailyLevels => _dailyLevels;
        public EconomySettings Economy => _economy;
        public AdSettings Ads => _ads;
        public Color BackgroundTop => _backgroundTop;
        public Color BackgroundBottom => _backgroundBottom;
        public Font Font => _font;
        public Material ParticleMaterial => _particleMaterial;
        public Material SandMaterial => _sandMaterial;
        public Material StreamMaterial => _streamMaterial;
        public SoundBank Sounds => _sounds;

        /// <summary>Rendered art when complete, otherwise null (procedural fallback).</summary>
        public HourglassArt HourglassArt => _hourglassArt != null && _hourglassArt.IsComplete ? _hourglassArt : null;
        public UiArt UiArt => _uiArt;

        public int SandColorCount => _sandColors.Length;

        public Color SandColor(int colorId)
        {
            if (colorId <= 0 || _sandColors.Length == 0)
            {
                return Color.clear;
            }

            if (colorId >= Hourglass.Core.Board.Materials.FirstOil && _liquidColors.Length > 0)
            {
                return _liquidColors[(colorId - Hourglass.Core.Board.Materials.FirstOil) % _liquidColors.Length];
            }

            return _sandColors[(colorId - 1) % _sandColors.Length];
        }

#if UNITY_EDITOR
        /// <summary>Editor-only wiring used by the setup tool.</summary>
        public void EditorAssignArt(HourglassArt art) => _hourglassArt = art;

        public void EditorAssignUiArt(UiArt art) => _uiArt = art;

        public void EditorAssignSandMaterial(Material material) => _sandMaterial = material;

        public void EditorAssignStreamMaterial(Material material) => _streamMaterial = material;

        public void EditorAssignSounds(SoundBank sounds) => _sounds = sounds;

        public void EditorAssignLabLevels(LevelCatalog levels) => _labLevels = levels;

        public void EditorAssignDailyLevels(LevelCatalog levels) => _dailyLevels = levels;

        public void EditorAssign(LevelCatalog levels, Font font, Material particleMaterial)
        {
            _levels = levels;
            _font = font;
            _particleMaterial = particleMaterial;
        }
#endif
    }
}
