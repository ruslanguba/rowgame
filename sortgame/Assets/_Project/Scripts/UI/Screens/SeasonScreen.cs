using System;
using System.Collections.Generic;
using Hourglass.Gameplay.Config;
using Hourglass.Gameplay.Visual;
using Hourglass.Meta.Daily;
using Hourglass.UI.Kit;
using PrimeTween;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Hourglass.UI.Screens
{
    /// <summary>
    /// The Sand Season track (spec 10), opened over the hub: the time left, the points bar, the Golden Season button
    /// and a scrolling list of tiers with the free reward on the left, the tier token on a filling line in the middle
    /// and the golden reward on the right. Rewards are claimed by a tap; the flow does the granting.
    /// </summary>
    public sealed class SeasonScreen
    {
        private const float RowHeight = 190f;
        private const float CellWidth = 330f;
        private const float CellHeight = 160f;
        private const float CellX = 300f;          // distance of a reward cell's centre from the track
        private const float TokenSize = 112f;
        private const float LineWidth = 18f;
        private const float TrackTop = 70f;        // first row's centre below the top of the list
        private const float TextLeft = 132f;       // a reward's text starts right of its picture
        private const float TextWidth = 176f;

        private readonly UiKit _kit;
        private readonly CanvasGroup _group;
        private readonly RectTransform _content;
        private readonly ScrollRect _scroll;
        private readonly TextMeshProUGUI _time;
        private readonly TextMeshProUGUI _tierLabel;
        private readonly Image _barFill;
        private readonly Button _golden;
        private readonly TextMeshProUGUI _goldenLabel;
        private readonly TextMeshProUGUI _goldenOwned;
        private readonly RectTransform _lineFill;
        private readonly List<Row> _rows = new List<Row>();
        private SeasonPass _pass;

        public event Action BackClicked;
        public event Action GoldenClicked;

        /// <summary>A reward cell was tapped: tier (0-based) and whether it is the golden row.</summary>
        public event Action<int, bool> RewardClicked;

        public SeasonScreen(UiKit kit, Transform canvas)
        {
            _kit = kit;
            RectTransform root = UiKit.Stretch(UiKit.Rect("Season", canvas));
            _group = UiKit.Group(root);
            kit.Fill(root, UiStyle.ShadeWarm, "Shade");

            TextMeshProUGUI title = kit.Text(root, "Sand Season", UiStyle.Title, UiStyle.Paper);
            title.fontStyle = FontStyles.Bold;
            kit.Outline(title);
            UiKit.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -120f), new Vector2(700f, 100f));

            Button back = kit.Button(root, "", UiStyle.Paper, new Vector2(110f, 100f), () => BackClicked?.Invoke(), IconKind.Close,
                textColor: kit.Art(ArtIds.FrameTile) != null ? UiStyle.Paper : (Color?)null);
            UiKit.Place(back.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(110f, -120f), new Vector2(110f, 100f));

            _time = kit.Text(root, "", UiStyle.Small, UiStyle.Gold);
            UiKit.Place(_time.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -195f), new Vector2(600f, 50f));

            // The points bar: tier reached and the points towards the next one.
            Image track = kit.Panel(root, UiStyle.PanelWarm, 24, "PointsBar");
            kit.TryFrame(track, ArtIds.BarTrack, 60f);
            UiKit.Place(track.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -275f), new Vector2(640f, 60f));
            _barFill = kit.Panel(track.transform, UiStyle.Gold, 20, "Fill");
            kit.TryFrame(_barFill, ArtIds.BarFill, 48f);
            RectTransform fill = _barFill.rectTransform;
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = new Vector2(0f, 1f);
            fill.pivot = new Vector2(0f, 0.5f);
            fill.offsetMin = new Vector2(6f, 6f);
            fill.offsetMax = new Vector2(6f, -6f);
            _tierLabel = kit.Text(track.transform, "", UiStyle.Small, UiStyle.Paper);
            _tierLabel.fontStyle = FontStyles.Bold;
            kit.Outline(_tierLabel);
            UiKit.Stretch(_tierLabel.rectTransform);

            _golden = kit.Button(root, "Golden Season", UiStyle.Accent, new Vector2(640f, 110f), () => GoldenClicked?.Invoke(), IconKind.Star,
                UiStyle.Body, art: ArtIds.Star);
            UiKit.Place(_golden.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0f, -380f), new Vector2(640f, 110f));
            _goldenLabel = UiKit.LabelOf(_golden);
            _goldenLabel.fontStyle = FontStyles.Bold;
            _goldenOwned = kit.Text(root, "Golden Season is active", UiStyle.Body, UiStyle.Gold);
            _goldenOwned.fontStyle = FontStyles.Bold;
            kit.Outline(_goldenOwned);
            UiKit.Place(_goldenOwned.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -380f), new Vector2(700f, 80f));

            ColumnHeader(root, "Free", -CellX);
            ColumnHeader(root, "Golden", CellX);

            RectTransform viewport = UiKit.Rect("Viewport", root);
            viewport.anchorMin = Vector2.zero;
            viewport.anchorMax = Vector2.one;
            viewport.offsetMin = new Vector2(20f, 40f);
            viewport.offsetMax = new Vector2(-20f, -520f);
            viewport.gameObject.AddComponent<RectMask2D>().softness = new Vector2Int(0, 40);
            Image hit = viewport.gameObject.AddComponent<Image>();
            hit.color = new Color(0f, 0f, 0f, 0f);
            _content = UiKit.Rect("Content", viewport);
            _content.anchorMin = new Vector2(0f, 1f);
            _content.anchorMax = new Vector2(1f, 1f);
            _content.pivot = new Vector2(0.5f, 1f);
            _content.sizeDelta = new Vector2(0f, TrackTop * 2f + (SeasonPass.TierCount - 1) * RowHeight + CellHeight);
            _scroll = viewport.gameObject.AddComponent<ScrollRect>();
            _scroll.content = _content;
            _scroll.horizontal = false;
            _scroll.viewport = viewport;
            _scroll.movementType = ScrollRect.MovementType.Clamped;
            _scroll.scrollSensitivity = 40f;

            // The line the tokens sit on, and its gold fill up to the tier reached.
            float lineLength = (SeasonPass.TierCount - 1) * RowHeight;
            Image line = kit.Panel(_content, new Color(0.1f, 0.05f, 0.02f, 0.6f), 9, "Line");
            line.raycastTarget = false;
            RectTransform lineRect = line.rectTransform;
            lineRect.anchorMin = new Vector2(0.5f, 1f);
            lineRect.anchorMax = new Vector2(0.5f, 1f);
            lineRect.pivot = new Vector2(0.5f, 1f);
            lineRect.anchoredPosition = new Vector2(0f, -TrackTop - CellHeight * 0.5f);
            lineRect.sizeDelta = new Vector2(LineWidth, lineLength);
            Image lineFill = kit.Panel(lineRect, UiStyle.Gold, 9, "Fill");
            lineFill.raycastTarget = false;
            _lineFill = lineFill.rectTransform;
            _lineFill.anchorMin = new Vector2(0f, 1f);
            _lineFill.anchorMax = new Vector2(1f, 1f);
            _lineFill.pivot = new Vector2(0.5f, 1f);
            _lineFill.anchoredPosition = Vector2.zero;
            _lineFill.sizeDelta = new Vector2(0f, 0f);

            for (int i = 0; i < SeasonPass.TierCount; i++)
            {
                _rows.Add(CreateRow(i));
            }

            UiKit.Show(_group, false, 0f);
        }

        public bool IsVisible => _group.gameObject.activeSelf && _group.blocksRaycasts;

        public void Show(bool visible)
        {
            UiKit.Show(_group, visible);
            if (!visible)
            {
                foreach (Row row in _rows)
                {
                    StopPulse(row.Free);
                    StopPulse(row.Golden);
                    Tween.StopAll(onTarget: row.Token.transform);
                    row.Token.transform.localScale = Vector3.one;
                }
            }
        }

        /// <param name="scroll">Scroll to the tier being filled (on open, not after a claim).</param>
        public void Refresh(SeasonPass pass, string goldenPrice, bool scroll)
        {
            _pass = pass;
            int tier = pass.Tier;
            _tierLabel.text = pass.IsComplete ? $"Tier {tier} · complete" : $"Tier {tier} · {pass.PointsInTier} / {SeasonPass.PointsPerTier}";
            SetBar(pass.IsComplete ? 1f : pass.PointsInTier / (float)SeasonPass.PointsPerTier);
            TickTime();

            bool golden = pass.HasGolden;
            _golden.gameObject.SetActive(!golden);
            _goldenOwned.gameObject.SetActive(golden);
            _goldenLabel.text = $"Golden Season  {goldenPrice}";

            float reached = Mathf.Clamp(tier - 1 + (pass.IsComplete ? 0f : pass.PointsInTier / (float)SeasonPass.PointsPerTier), 0f, SeasonPass.TierCount - 1);
            _lineFill.sizeDelta = new Vector2(0f, reached * RowHeight);

            for (int i = 0; i < _rows.Count; i++)
            {
                Row row = _rows[i];
                bool isReached = i < tier;
                bool isNext = i == tier && !pass.IsComplete; // the tier being filled reads as the goal, not as locked
                row.Token.color = Color.white;
                _kit.TryArt(row.Token, isReached || isNext ? ArtIds.Node : ArtIds.NodeLocked);
                row.Number.gameObject.SetActive(isReached || isNext || _kit.Art(ArtIds.NodeLocked) == null);
                Tween.StopAll(onTarget: row.Token.transform);
                row.Token.transform.localScale = Vector3.one;
                if (isNext)
                {
                    Tween.Scale(row.Token.transform, Vector3.one * 1.1f, 0.6f, Ease.InOutSine, cycles: -1, cycleMode: CycleMode.Yoyo);
                }

                ShowCell(row.Free, isReached || isNext, pass.IsClaimed(i, false), true, pass.CanClaim(i, false));
                ShowCell(row.Golden, isReached || isNext, pass.IsClaimed(i, true), golden, pass.CanClaim(i, true));
            }

            if (scroll)
            {
                ScrollTo(Mathf.Min(tier, SeasonPass.TierCount - 1));
            }
        }

        /// <summary>Called twice a second while open: the season clock.</summary>
        public void TickTime()
        {
            if (_pass != null)
            {
                _time.text = $"Ends in {UiKit.FormatDays(_pass.Remaining)}";
            }
        }

        /// <summary>A short bounce on a claimed cell.</summary>
        public void Bump(int tier, bool golden)
        {
            Transform cell = (golden ? _rows[tier].Golden : _rows[tier].Free).Back.transform;
            Tween.StopAll(onTarget: cell);
            cell.localScale = Vector3.one;
            Tween.PunchScale(cell, Vector3.one * 0.12f, 0.3f, frequency: 5);
        }

        private void SetBar(float share)
        {
            float width = ((RectTransform)_barFill.transform.parent).rect.width;
            if (width <= 0f)
            {
                width = 640f;
            }

            _barFill.rectTransform.offsetMax = new Vector2(6f + Mathf.Max(0f, (width - 12f) * Mathf.Clamp01(share)), -6f);
            _barFill.gameObject.SetActive(share > 0f);
        }

        private void ScrollTo(int tier)
        {
            float viewport = ((RectTransform)_scroll.viewport).rect.height;
            float scrollable = Mathf.Max(1f, _content.sizeDelta.y - viewport);
            float centre = TrackTop + CellHeight * 0.5f + tier * RowHeight - viewport * 0.4f;
            _scroll.verticalNormalizedPosition = Mathf.Clamp01(1f - centre / scrollable);
        }

        private void ColumnHeader(RectTransform root, string text, float x)
        {
            TextMeshProUGUI label = _kit.Text(root, text, UiStyle.Body, x < 0f ? UiStyle.Paper : UiStyle.Gold);
            label.fontStyle = FontStyles.Bold;
            _kit.Outline(label);
            UiKit.Place(label.rectTransform, new Vector2(0.5f, 1f), new Vector2(x, -480f), new Vector2(CellWidth, 60f));
        }

        private Row CreateRow(int tier)
        {
            RectTransform root = UiKit.Rect("Tier" + (tier + 1), _content);
            root.anchorMin = new Vector2(0.5f, 1f);
            root.anchorMax = new Vector2(0.5f, 1f);
            root.pivot = new Vector2(0.5f, 0.5f);
            root.anchoredPosition = new Vector2(0f, -TrackTop - CellHeight * 0.5f - tier * RowHeight);
            root.sizeDelta = new Vector2(CellX * 2f + CellWidth, CellHeight);

            Image token = UiKit.Rect("Token", root).gameObject.AddComponent<Image>();
            token.sprite = _kit.Sprites.Circle(128);
            token.raycastTarget = false;
            token.preserveAspect = true;
            UiKit.Place(token.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(TokenSize, TokenSize));
            TextMeshProUGUI number = _kit.Text(token.transform, (tier + 1).ToString(), UiStyle.Body, UiStyle.Paper);
            number.fontStyle = FontStyles.Bold;
            _kit.Outline(number);
            UiKit.Stretch(number.rectTransform);

            Cell free = CreateCell(root, tier, false, SeasonPass.FreeReward(tier));
            Cell golden = CreateCell(root, tier, true, SeasonPass.GoldenReward(tier));
            return new Row(token, number, free, golden);
        }

        private Cell CreateCell(RectTransform row, int tier, bool golden, Reward reward)
        {
            Image glow = UiKit.Rect("Glow", row).gameObject.AddComponent<Image>();
            glow.sprite = _kit.Sprites.SoftCircle(128);
            glow.color = new Color(1f, 0.85f, 0.35f, 0.8f);
            glow.raycastTarget = false;
            UiKit.Place(glow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(golden ? CellX : -CellX, 0f), new Vector2(CellWidth + 90f, CellHeight + 90f));

            Image back = _kit.Panel(row, golden ? new Color(1f, 0.86f, 0.5f) : UiStyle.Paper, 28, golden ? "Golden" : "Free");
            if (_kit.TryFrame(back, ArtIds.DayTile, CellHeight) && golden)
            {
                back.color = new Color(1f, 0.85f, 0.45f); // the golden row: the same parchment, gilded
            }
            UiKit.Place(back.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(golden ? CellX : -CellX, 0f), new Vector2(CellWidth, CellHeight));
            var button = back.gameObject.AddComponent<Button>();
            button.targetGraphic = back;
            button.transition = Selectable.Transition.None; // the cell shows its own states (glow, check, padlock, dim)
            button.onClick.AddListener(() => RewardClicked?.Invoke(tier, golden));

            Image icon = _kit.Icon(back.transform, IconKind.Coin, UiStyle.Gold, 110f);
            _kit.TryArt(icon, RewardArt(reward, tier));
            UiKit.Place(icon.rectTransform, new Vector2(0f, 0.5f), new Vector2(72f, 4f), new Vector2(104f, 104f));
            (string main, string extra) = RewardText(reward, tier);
            TextMeshProUGUI amount = _kit.Text(back.transform, main, UiStyle.Body, UiStyle.InkWarm, TextAlignmentOptions.Left);
            amount.fontStyle = FontStyles.Bold;
            amount.textWrappingMode = TextWrappingModes.NoWrap;
            amount.enableAutoSizing = true;
            amount.fontSizeMax = UiStyle.Body * 0.9f;
            amount.fontSizeMin = UiStyle.Tiny;
            // The text column runs from just right of the picture to the cell's right rim (clear of the padlock corner).
            UiKit.Place(amount.rectTransform, new Vector2(0f, 0.5f), new Vector2(TextLeft + TextWidth * 0.5f, string.IsNullOrEmpty(extra) ? 0f : 18f),
                new Vector2(TextWidth, 56f));
            if (!string.IsNullOrEmpty(extra))
            {
                TextMeshProUGUI more = _kit.Text(back.transform, extra, UiStyle.Small * 0.8f, UiStyle.InkSoft, TextAlignmentOptions.Left);
                more.textWrappingMode = TextWrappingModes.NoWrap;
                more.enableAutoSizing = true;
                more.fontSizeMax = more.fontSize;
                more.fontSizeMin = UiStyle.Tiny - 6f;
                UiKit.Place(more.rectTransform, new Vector2(0f, 0.5f), new Vector2(TextLeft + TextWidth * 0.5f, -26f), new Vector2(TextWidth, 40f));
            }

            Image check = _kit.Icon(back.transform, IconKind.Check, UiStyle.Secondary, 64f);
            UiKit.Place(check.rectTransform, new Vector2(1f, 1f), new Vector2(-20f, -20f), new Vector2(64f, 64f));
            Image padlock = _kit.Icon(back.transform, IconKind.Lock, UiStyle.Paper, 60f);
            if (_kit.TryArt(padlock, ArtIds.NodeLocked))
            {
                padlock.rectTransform.sizeDelta = new Vector2(72f, 72f);
            }
            UiKit.Place(padlock.rectTransform, new Vector2(1f, 1f), new Vector2(-24f, -24f), padlock.rectTransform.sizeDelta);

            var group = back.gameObject.AddComponent<CanvasGroup>();
            return new Cell(back, button, glow, check, padlock, group);
        }

        private void ShowCell(Cell cell, bool reached, bool claimed, bool owned, bool claimable)
        {
            cell.Check.gameObject.SetActive(claimed);
            cell.Lock.gameObject.SetActive(!owned);
            cell.Button.interactable = claimable;
            cell.Group.alpha = claimed ? 0.6f : !owned ? 0.65f : reached ? 1f : 0.55f;
            cell.Glow.gameObject.SetActive(claimable);
            StopPulse(cell);
            if (claimable)
            {
                Tween.Scale(cell.Back.transform, Vector3.one * 1.05f, 0.55f, Ease.InOutSine, cycles: -1, cycleMode: CycleMode.Yoyo);
            }
        }

        private static void StopPulse(Cell cell)
        {
            Tween.StopAll(onTarget: cell.Back.transform);
            cell.Back.transform.localScale = Vector3.one;
        }

        /// <summary>The picture of a reward: the chest at the end, a booster when there is one, else coins.</summary>
        private static string RewardArt(Reward reward, int tier)
        {
            if (tier == SeasonPass.TierCount - 1)
            {
                return ArtIds.ChestReward;
            }

            if (reward.Undo > 0) return ArtIds.BoosterUndo;
            if (reward.Hint > 0) return ArtIds.BoosterHint;
            if (reward.ExtraGlass > 0) return ArtIds.BoosterGlass;
            return reward.Coins >= 200 ? ArtIds.CoinsPile : ArtIds.Coin;
        }

        private static (string main, string extra) RewardText(Reward reward, int tier)
        {
            if (tier == SeasonPass.TierCount - 1)
            {
                return ("Chest", $"{reward.Coins} + boosters");
            }

            int boosters = reward.Undo + reward.Hint + reward.ExtraGlass;
            if (boosters > 0)
            {
                string name = reward.Undo > 0 ? "Undo" : reward.Hint > 0 ? "Hint" : "Glass";
                return ($"{name} x{boosters}", reward.Coins > 0 ? $"+{reward.Coins} coins" : null);
            }

            return ($"{reward.Coins}", "coins");
        }

        private sealed class Row
        {
            public Image Token { get; }
            public TextMeshProUGUI Number { get; }
            public Cell Free { get; }
            public Cell Golden { get; }

            public Row(Image token, TextMeshProUGUI number, Cell free, Cell golden)
            {
                Token = token;
                Number = number;
                Free = free;
                Golden = golden;
            }
        }

        private sealed class Cell
        {
            public Image Back { get; }
            public Button Button { get; }
            public Image Glow { get; }
            public Image Check { get; }
            public Image Lock { get; }
            public CanvasGroup Group { get; }

            public Cell(Image back, Button button, Image glow, Image check, Image padlock, CanvasGroup group)
            {
                Back = back;
                Button = button;
                Glow = glow;
                Check = check;
                Lock = padlock;
                Group = group;
            }
        }
    }
}
