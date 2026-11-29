using System.Collections.Generic;

namespace Hourglass.Tests.Content
{
    /// <summary>
    /// Code that broke a size limit (02-CODE_RULES §2a) before the limits existed (D25, 2026-11-29), with its size
    /// at that time. The list only shrinks: <see cref="CodeSizeTests"/> fails when a listed item grows, when it is
    /// back within the limit (remove it) and when it shrank (lower the number). Never add an entry.
    /// </summary>
    public static class CodeSizeDebt
    {
        /// <summary>Files over the line limit: path under Assets/_Project → lines.</summary>
        public static readonly Dictionary<string, int> FileLines = new Dictionary<string, int>
        {
            { "Scripts/UI/Screens/HubScreen.cs", 1167 },
            { "Scripts/Gameplay/Board/GlassView.cs", 809 },
            { "Scripts/Gameplay/Board/BoardView.cs", 686 },
            { "Scripts/Meta/Daily/DailyMeta.cs", 555 },
            { "Scripts/UI/Kit/UiKit.cs", 479 },
            { "Scripts/Core/Solver/SandSolver.cs", 465 },
            { "Scripts/Editor/LevelTools.cs", 460 },
            { "Scripts/Gameplay/Board/BoardPresenter.cs", 437 },
            { "Scripts/UI/Screens/SeasonScreen.cs", 418 },
            { "Scripts/Gameplay/Visual/SpriteFactory.cs", 414 },
        };

        /// <summary>Bodies over the line limit: "path::Name" (the n-th same-named body in a file is "Name#n") → lines.</summary>
        public static readonly Dictionary<string, int> MethodLines = new Dictionary<string, int>
        {
            { "Scripts/UI/Screens/HubScreen.cs::BuildCard", 140 },
            { "Scripts/Gameplay/Board/GlassView.cs::LateUpdate", 117 },
            { "Scripts/Gameplay/Visual/SpriteFactory.cs::IconShape", 117 },
            { "Scripts/UI/Screens/HubScreen.cs::HubScreen", 117 },
            { "Scripts/UI/Screens/HudView.cs::HudView", 100 },
            { "Scripts/UI/Screens/SeasonScreen.cs::SeasonScreen", 94 },
            { "Scripts/UI/Screens/HubScreen.cs::StartPour", 83 },
            { "Scripts/Editor/ArtTool.cs::ImportUiArt", 82 },
            { "Scripts/UI/Kit/UiKit.cs::Button", 78 },
            { "Scripts/Core/Levels/LevelGenerator.cs::TryGenerate", 76 },
            { "Scripts/Gameplay/Board/BoardView.cs::PlayPour", 75 },
            { "Scripts/UI/Screens/HubScreen.cs::SideButton", 71 },
            { "Scripts/Core/Solver/SandSolver.cs::Solve", 66 },
            { "Scripts/Gameplay/Board/BoardPresenter.cs::OnTapped", 57 },
            { "Scripts/UI/Screens/HubScreen.cs::SetHome", 55 },
            { "Tests/EditMode/Core/PackedRulesTests.cs::PackedRules_AgreeWithSandBoard_OnRandomLiquidBoards", 55 },
            { "Scripts/Core/Levels/LevelGenerator.cs::BuildCandidate", 54 },
            { "Scripts/UI/Screens/SeasonScreen.cs::CreateCell", 53 },
            { "Scripts/UI/Screens/PopupView.cs::PopupView", 51 },
            { "Scripts/Editor/LevelTools.cs::Next#2", 50 },
            { "Scripts/Editor/LevelTools.cs::Next#3", 45 },
            { "Scripts/Gameplay/Board/BoardView.cs::UpdateRibbon", 49 },
            { "Scripts/Gameplay/Board/GlassView.cs::BuildRenderedShell", 48 },
            { "Scripts/UI/Screens/HubScreen.cs::FillBottle", 48 },
            { "Scripts/UI/Screens/PopupView.cs::Open", 48 },
            { "Scripts/Editor/LevelTools.cs::ValidateAll", 47 },
            { "Scripts/Services/Iap/PurchaseFulfiller.cs::Fulfill", 47 },
            { "Scripts/UI/Screens/HubScreen.cs::BuildStrip", 47 },
            { "Scripts/Editor/SetupTool.cs::CreateConfigAssets", 46 },
            { "Scripts/Gameplay/Board/GlassView.cs::Build", 45 },
            { "Scripts/UI/Screens/MapScreen.cs::CreateNode", 44 },
            { "Scripts/UI/Screens/HubScreen.cs::BuildBackdrop", 43 },
            { "Scripts/UI/Screens/MapScreen.cs::MapScreen", 43 },
            { "Scripts/UI/Screens/HubScreen.cs::BuildBottle", 41 },
        };

        /// <summary>Constructors over the parameter limit: full type name → parameters.</summary>
        public static readonly Dictionary<string, int> ConstructorParameters = new Dictionary<string, int>
        {
            { "Hourglass.EditorTools.LevelCurve+Row", 9 },
        };

        /// <summary>Files that declare a partial type.</summary>
        public static readonly HashSet<string> PartialFiles = new HashSet<string>
        {
        };
    }
}
