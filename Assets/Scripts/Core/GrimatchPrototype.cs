using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace Grimatch
{
    public sealed class GrimatchPrototype : MonoBehaviour
    {
        private const int BoardWidth = 6;
        private const int BoardHeight = 5;
        private const int MaximumCascadeSteps = 64;

        private static readonly Color BackgroundColor = new Color(0.035f, 0.045f, 0.075f, 1f);
        private static readonly Color PanelColor = new Color(0.09f, 0.105f, 0.15f, 0.96f);
        private static readonly Color PanelAccentColor = new Color(0.18f, 0.15f, 0.24f, 1f);
        private static readonly Color GoldColor = new Color(1f, 0.78f, 0.22f, 1f);
        private static readonly Color TextColor = new Color(0.91f, 0.91f, 0.88f, 1f);
        private static readonly Color MutedTextColor = new Color(0.68f, 0.7f, 0.75f, 1f);
        private static readonly Color HealthColor = new Color(0.72f, 0.13f, 0.18f, 1f);
        private static readonly Color PlayerHealthColor = new Color(0.2f, 0.65f, 0.38f, 1f);

        [Header("Phase 1 Data")]
        [SerializeField] private TileDefinition[] tileDefinitions;
        [SerializeField] private TileButton tilePrefab;

        [Header("Combat Tuning")]
        [Min(1)] [SerializeField] private int playerMaxHealth = 100;
        [Min(1)] [SerializeField] private int enemyMaxHealth = 110;
        [Min(0)] [SerializeField] private int enemyAttackDamage = 12;

        [Header("Board Timing")]
        [Min(0f)] [SerializeField] private float swapPause = 0.16f;
        [Min(0f)] [SerializeField] private float clearPause = 0.22f;
        [Min(0f)] [SerializeField] private float fallPause = 0.24f;

        private readonly Dictionary<TileCategory, TileDefinition> definitionsByCategory = new Dictionary<TileCategory, TileDefinition>();
        private readonly List<string> combatLog = new List<string>();

        private BoardModel board;
        private CombatState combat;
        private TileButton[,] tileViews;
        private TileButton selectedTile;
        private bool inputEnabled;
        private bool portraitLayout;

        private Font interfaceFont;
        private Text enemyHealthText;
        private Text playerHealthText;
        private Text armorText;
        private Text goldText;
        private Text combatLogText;
        private Image enemyHealthFill;
        private Image playerHealthFill;
        private GameObject resultOverlay;
        private Text resultTitle;
        private Text resultDetails;

        private void Start()
        {
            if (!LoadDefinitions())
            {
                enabled = false;
                return;
            }

            BuildInterface();
            StartEncounter();
        }

        private bool LoadDefinitions()
        {
            definitionsByCategory.Clear();
            if (tileDefinitions != null)
            {
                for (int index = 0; index < tileDefinitions.Length; index++)
                {
                    TileDefinition definition = tileDefinitions[index];
                    if (definition != null)
                    {
                        definitionsByCategory[definition.Category] = definition;
                    }
                }
            }

            Array categories = Enum.GetValues(typeof(TileCategory));
            for (int index = 0; index < categories.Length; index++)
            {
                TileCategory category = (TileCategory)categories.GetValue(index);
                if (!definitionsByCategory.ContainsKey(category))
                {
                    Debug.LogError($"Missing TileDefinition for {category}.", this);
                    return false;
                }
            }

            if (tilePrefab == null)
            {
                Debug.LogError("The Phase 1 prototype needs a TileButton prefab.", this);
                return false;
            }

            return true;
        }

        private void BuildInterface()
        {
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null)
            {
                Debug.LogError("GrimatchPrototype must be placed below a Canvas.", this);
                enabled = false;
                return;
            }

            portraitLayout = Screen.height > Screen.width;
            Vector2 referenceResolution = portraitLayout ? new Vector2(1080f, 1920f) : new Vector2(1920f, 1080f);

            CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler != null)
            {
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = referenceResolution;
                scaler.matchWidthOrHeight = 0.5f;
            }

            interfaceFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            GameObject background = CreatePanel("Dungeon Backdrop", transform, Vector2.zero, referenceResolution, BackgroundColor);
            Stretch(background.GetComponent<RectTransform>());
            background.GetComponent<Image>().raycastTarget = false;

            float titleY = portraitLayout ? 875f : 490f;
            float subtitleY = portraitLayout ? 830f : 448f;
            Text title = CreateText("Title", transform, "GRIMATCH", new Vector2(0f, titleY), new Vector2(800f, 70f), 42, GoldColor, TextAnchor.MiddleCenter, FontStyle.Bold);
            title.raycastTarget = false;
            CreateText("Subtitle", transform, "THE LAST LANTERN  /  COMBAT PROTOTYPE", new Vector2(0f, subtitleY), new Vector2(900f, 35f), 17, MutedTextColor, TextAnchor.MiddleCenter, FontStyle.Normal);

            BuildEnemyPanel();
            BuildPlayerPanel();
            BuildBoardPanel();
            BuildResultOverlay();
        }

        private void BuildEnemyPanel()
        {
            Vector2 panelPosition = portraitLayout ? new Vector2(0f, 665f) : new Vector2(240f, 335f);
            Vector2 panelSize = portraitLayout ? new Vector2(980f, 220f) : new Vector2(1240f, 155f);
            float healthX = portraitLayout ? 165f : 220f;
            float healthWidth = portraitLayout ? 540f : 600f;
            float labelX = portraitLayout ? -310f : -420f;
            float nameWidth = portraitLayout ? 300f : 360f;
            float intentWidth = portraitLayout ? 400f : 430f;

            GameObject panel = CreatePanel("Enemy Panel", transform, panelPosition, panelSize, PanelColor);
            AddOutline(panel, new Color(0.38f, 0.14f, 0.2f, 1f), new Vector2(3f, -3f));

            CreateText("Enemy Type", panel.transform, "DUNGEON THREAT", new Vector2(labelX, 48f), new Vector2(300f, 35f), 15, MutedTextColor, TextAnchor.MiddleLeft, FontStyle.Bold);
            CreateText("Enemy Name", panel.transform, "GLOOMLING", new Vector2(labelX, 8f), new Vector2(nameWidth, 60f), 34, TextColor, TextAnchor.MiddleLeft, FontStyle.Bold);
            CreateText("Intent", panel.transform, "Attacks after each valid move", new Vector2(labelX, -40f), new Vector2(intentWidth, 35f), 16, new Color(0.9f, 0.42f, 0.45f, 1f), TextAnchor.MiddleLeft, FontStyle.Normal);

            CreateHealthBar(panel.transform, "Enemy Health", new Vector2(healthX, 0f), new Vector2(healthWidth, 54f), HealthColor, out enemyHealthFill, out enemyHealthText);
        }

        private void BuildPlayerPanel()
        {
            Vector2 panelPosition = portraitLayout ? new Vector2(0f, -605f) : new Vector2(-610f, -105f);
            Vector2 panelSize = portraitLayout ? new Vector2(900f, 560f) : new Vector2(470f, 675f);
            float keeperTitleY = portraitLayout ? 232f : 294f;
            float healthY = portraitLayout ? 165f : 224f;
            float contentWidth = portraitLayout ? 760f : 390f;
            float statsY = portraitLayout ? 98f : 155f;
            float statsOffset = portraitLayout ? 180f : 94f;
            float logTitleY = portraitLayout ? 43f : 95f;
            float logY = portraitLayout ? -72f : -48f;
            Vector2 logSize = portraitLayout ? new Vector2(760f, 180f) : new Vector2(390f, 245f);
            float instructionsY = portraitLayout ? -225f : -270f;
            Vector2 instructionsSize = portraitLayout ? new Vector2(760f, 70f) : new Vector2(390f, 90f);

            GameObject panel = CreatePanel("Lantern Keeper Panel", transform, panelPosition, panelSize, PanelColor);
            AddOutline(panel, new Color(0.2f, 0.26f, 0.38f, 1f), new Vector2(3f, -3f));

            CreateText("Keeper Title", panel.transform, "LANTERN KEEPER", new Vector2(0f, keeperTitleY), new Vector2(contentWidth, 54f), 29, TextColor, TextAnchor.MiddleCenter, FontStyle.Bold);
            CreateHealthBar(panel.transform, "Player Health", new Vector2(0f, healthY), new Vector2(contentWidth, 48f), PlayerHealthColor, out playerHealthFill, out playerHealthText);

            GameObject statsPanel = CreatePanel("Stats", panel.transform, new Vector2(0f, statsY), new Vector2(contentWidth, 65f), PanelAccentColor);
            armorText = CreateText("Armor", statsPanel.transform, "ARMOR  0", new Vector2(-statsOffset, 0f), new Vector2(260f, 45f), 19, new Color(0.55f, 0.78f, 1f, 1f), TextAnchor.MiddleCenter, FontStyle.Bold);
            goldText = CreateText("Gold", statsPanel.transform, "GOLD  0", new Vector2(statsOffset, 0f), new Vector2(260f, 45f), 19, GoldColor, TextAnchor.MiddleCenter, FontStyle.Bold);

            CreateText("Combat Log Title", panel.transform, "COMBAT LOG", new Vector2(0f, logTitleY), new Vector2(contentWidth, 35f), 17, MutedTextColor, TextAnchor.MiddleLeft, FontStyle.Bold);
            combatLogText = CreateText("Combat Log", panel.transform, string.Empty, new Vector2(0f, logY), logSize, 17, TextColor, TextAnchor.UpperLeft, FontStyle.Normal);
            combatLogText.horizontalOverflow = HorizontalWrapMode.Wrap;
            combatLogText.verticalOverflow = VerticalWrapMode.Truncate;

            GameObject instructionsPanel = CreatePanel("Instructions", panel.transform, new Vector2(0f, instructionsY), instructionsSize, new Color(0.06f, 0.07f, 0.105f, 1f));
            Text instructions = CreateText("Instructions Text", instructionsPanel.transform, "TAP TWO TILES OR DRAG TO SWAP\nMATCH 3 OR MORE TO ACT", Vector2.zero, instructionsSize - new Vector2(30f, 20f), 16, MutedTextColor, TextAnchor.MiddleCenter, FontStyle.Bold);
            instructions.lineSpacing = 1.2f;
        }

        private void BuildBoardPanel()
        {
            Vector2 titlePosition = portraitLayout ? new Vector2(0f, 455f) : new Vector2(255f, 204f);
            Vector2 boardPosition = portraitLayout ? new Vector2(0f, 135f) : new Vector2(255f, -112f);
            CreateText("Board Title", transform, "MATCHING BOARD", titlePosition, new Vector2(680f, 45f), 20, MutedTextColor, TextAnchor.MiddleCenter, FontStyle.Bold);

            GameObject boardPanel = CreatePanel("Board Panel", transform, boardPosition, new Vector2(680f, 572f), new Color(0.055f, 0.06f, 0.09f, 1f));
            AddOutline(boardPanel, new Color(0.25f, 0.22f, 0.34f, 1f), new Vector2(4f, -4f));

            GameObject gridObject = new GameObject("Tile Grid", typeof(RectTransform), typeof(GridLayoutGroup));
            gridObject.layer = LayerMask.NameToLayer("UI");
            gridObject.transform.SetParent(boardPanel.transform, false);
            RectTransform gridRect = gridObject.GetComponent<RectTransform>();
            Stretch(gridRect);

            GridLayoutGroup grid = gridObject.GetComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(100f, 100f);
            grid.spacing = new Vector2(8f, 8f);
            grid.padding = new RectOffset(20, 20, 20, 20);
            grid.childAlignment = TextAnchor.UpperLeft;
            grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
            grid.startAxis = GridLayoutGroup.Axis.Horizontal;
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = BoardWidth;

            tileViews = new TileButton[BoardWidth, BoardHeight];
            for (int visualRow = 0; visualRow < BoardHeight; visualRow++)
            {
                int boardY = BoardHeight - 1 - visualRow;
                for (int x = 0; x < BoardWidth; x++)
                {
                    TileButton view = Instantiate(tilePrefab, gridObject.transform);
                    view.name = $"Tile ({x}, {boardY})";
                    view.Bind(x, boardY, definitionsByCategory[TileCategory.Sword], OnTileClicked, OnTileDragged);
                    tileViews[x, boardY] = view;
                }
            }
        }

        private void BuildResultOverlay()
        {
            resultOverlay = CreatePanel("Battle Result Overlay", transform, Vector2.zero, new Vector2(1920f, 1080f), new Color(0.015f, 0.02f, 0.035f, 0.9f));
            Stretch(resultOverlay.GetComponent<RectTransform>());

            GameObject card = CreatePanel("Result Card", resultOverlay.transform, Vector2.zero, new Vector2(680f, 410f), PanelColor);
            AddOutline(card, GoldColor, new Vector2(5f, -5f));
            resultTitle = CreateText("Result Title", card.transform, "VICTORY", new Vector2(0f, 115f), new Vector2(560f, 85f), 48, GoldColor, TextAnchor.MiddleCenter, FontStyle.Bold);
            resultDetails = CreateText("Result Details", card.transform, string.Empty, new Vector2(0f, 28f), new Vector2(560f, 80f), 21, TextColor, TextAnchor.MiddleCenter, FontStyle.Normal);
            CreateButton("Restart Button", card.transform, "FIGHT AGAIN", new Vector2(0f, -105f), new Vector2(280f, 72f), RestartEncounter);
            resultOverlay.SetActive(false);
        }

        private void StartEncounter()
        {
            StopAllCoroutines();
            int seed = Environment.TickCount ^ GetInstanceID();
            board = new BoardModel(BoardWidth, BoardHeight, seed);
            board.GeneratePlayableBoard();
            combat = new CombatState(playerMaxHealth, enemyMaxHealth, enemyAttackDamage);
            selectedTile = null;
            combatLog.Clear();
            resultOverlay.SetActive(false);
            AddLog("The Gloomling approaches.");
            AddLog("Tap or drag to make a match.");
            inputEnabled = true;
            RefreshBoard();
            UpdateHud();
            SetBoardInteractivity(true);
        }

        private void RestartEncounter()
        {
            StartEncounter();
        }

        private void OnTileClicked(TileButton tile)
        {
            if (!inputEnabled || combat.BattleIsOver)
            {
                return;
            }

            if (selectedTile == null)
            {
                SelectTile(tile);
                return;
            }

            if (selectedTile == tile)
            {
                ClearSelection();
                return;
            }

            if (!board.AreAdjacent(selectedTile.Position, tile.Position))
            {
                SelectTile(tile);
                return;
            }

            BoardPosition first = selectedTile.Position;
            BoardPosition second = tile.Position;
            ClearSelection();
            StartCoroutine(ResolveSwap(first, second));
        }

        private void OnTileDragged(TileButton tile, Vector2Int direction)
        {
            if (!inputEnabled || combat.BattleIsOver)
            {
                return;
            }

            int targetX = tile.X + direction.x;
            int targetY = tile.Y + direction.y;
            if (targetX < 0 || targetX >= BoardWidth || targetY < 0 || targetY >= BoardHeight)
            {
                return;
            }

            ClearSelection();
            StartCoroutine(ResolveSwap(tile.Position, new BoardPosition(targetX, targetY)));
        }

        private IEnumerator ResolveSwap(BoardPosition first, BoardPosition second)
        {
            inputEnabled = false;
            SetBoardInteractivity(false);
            board.Swap(first, second);
            RefreshBoard();
            yield return new WaitForSeconds(swapPause);

            List<MatchGroup> matches = board.FindMatches();
            if (matches.Count == 0)
            {
                board.Swap(first, second);
                RefreshBoard();
                AddLog("Invalid swap. Tiles return.");
                yield return new WaitForSeconds(swapPause);
                inputEnabled = true;
                SetBoardInteractivity(true);
                yield break;
            }

            int cascadeStep = 0;
            while (matches.Count > 0 && cascadeStep < MaximumCascadeSteps)
            {
                cascadeStep++;
                ApplyMatches(matches, cascadeStep);
                yield return new WaitForSeconds(clearPause);

                board.ClearMatches(matches);
                RefreshBoard();
                yield return new WaitForSeconds(clearPause * 0.5f);

                board.CollapseAndRefill();
                RefreshBoard();
                yield return new WaitForSeconds(fallPause);
                matches = board.FindMatches();
            }

            if (matches.Count > 0)
            {
                Debug.LogWarning("Cascade safety limit reached. Regenerating the board.", this);
                board.GeneratePlayableBoard();
                AddLog("Unstable board reshuffled.");
                RefreshBoard();
            }
            else if (board.EnsurePlayableBoard())
            {
                AddLog("No moves remained. Board reshuffled.");
                RefreshBoard();
            }

            if (!combat.EnemyIsDead)
            {
                yield return new WaitForSeconds(0.2f);
                AddLog(combat.ResolveEnemyAttack());
                UpdateHud();
            }

            if (combat.BattleIsOver)
            {
                ShowBattleResult();
                yield break;
            }

            inputEnabled = true;
            SetBoardInteractivity(true);
        }

        private void ApplyMatches(IReadOnlyList<MatchGroup> matches, int cascadeStep)
        {
            HashSet<BoardPosition> animatedPositions = new HashSet<BoardPosition>();

            if (cascadeStep > 1)
            {
                AddLog($"Cascade x{cascadeStep}!");
            }

            for (int groupIndex = 0; groupIndex < matches.Count; groupIndex++)
            {
                MatchGroup match = matches[groupIndex];
                TileDefinition definition = definitionsByCategory[match.Category];
                AddLog(combat.ApplyMatch(definition, match.Size));

                for (int positionIndex = 0; positionIndex < match.Positions.Count; positionIndex++)
                {
                    BoardPosition position = match.Positions[positionIndex];
                    if (animatedPositions.Add(position))
                    {
                        tileViews[position.X, position.Y].PlayMatchAnimation();
                    }
                }
            }

            UpdateHud();
        }

        private void ShowBattleResult()
        {
            inputEnabled = false;
            SetBoardInteractivity(false);
            resultOverlay.SetActive(true);

            if (combat.EnemyIsDead)
            {
                resultTitle.text = "VICTORY";
                resultTitle.color = GoldColor;
                resultDetails.text = $"The Gloomling is defeated.\nGold collected: {combat.Gold}";
            }
            else
            {
                resultTitle.text = "DEFEAT";
                resultTitle.color = new Color(0.86f, 0.22f, 0.25f, 1f);
                resultDetails.text = $"The darkness claims the Lantern Keeper.\nGold collected: {combat.Gold}";
            }
        }

        private void SelectTile(TileButton tile)
        {
            if (selectedTile != null)
            {
                selectedTile.SetSelected(false);
            }

            selectedTile = tile;
            selectedTile.SetSelected(true);
        }

        private void ClearSelection()
        {
            if (selectedTile != null)
            {
                selectedTile.SetSelected(false);
                selectedTile = null;
            }
        }

        private void RefreshBoard()
        {
            if (board == null || tileViews == null)
            {
                return;
            }

            for (int y = 0; y < BoardHeight; y++)
            {
                for (int x = 0; x < BoardWidth; x++)
                {
                    TileCategory? category = board.GetCell(x, y);
                    TileDefinition definition = category.HasValue ? definitionsByCategory[category.Value] : null;
                    tileViews[x, y].SetDefinition(definition);
                }
            }
        }

        private void SetBoardInteractivity(bool interactable)
        {
            if (tileViews == null)
            {
                return;
            }

            for (int y = 0; y < BoardHeight; y++)
            {
                for (int x = 0; x < BoardWidth; x++)
                {
                    tileViews[x, y].SetInteractable(interactable);
                }
            }
        }

        private void UpdateHud()
        {
            if (combat == null)
            {
                return;
            }

            enemyHealthText.text = $"GLOOMLING  {combat.EnemyHealth} / {combat.EnemyMaxHealth}";
            playerHealthText.text = $"HEALTH  {combat.PlayerHealth} / {combat.PlayerMaxHealth}";
            armorText.text = $"ARMOR  {combat.PlayerArmor}";
            goldText.text = $"GOLD  {combat.Gold}";
            SetBarFill(enemyHealthFill, combat.EnemyHealth, combat.EnemyMaxHealth);
            SetBarFill(playerHealthFill, combat.PlayerHealth, combat.PlayerMaxHealth);
        }

        private void AddLog(string message)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                return;
            }

            combatLog.Insert(0, message);
            while (combatLog.Count > 8)
            {
                combatLog.RemoveAt(combatLog.Count - 1);
            }

            if (combatLogText == null)
            {
                return;
            }

            StringBuilder builder = new StringBuilder();
            for (int index = 0; index < combatLog.Count; index++)
            {
                if (index > 0)
                {
                    builder.AppendLine();
                }

                builder.Append("• ");
                builder.Append(combatLog[index]);
            }

            combatLogText.text = builder.ToString();
        }

        private void CreateHealthBar(Transform parent, string name, Vector2 position, Vector2 size, Color fillColor, out Image fill, out Text label)
        {
            GameObject background = CreatePanel(name, parent, position, size, new Color(0.025f, 0.03f, 0.045f, 1f));
            AddOutline(background, new Color(0.3f, 0.31f, 0.36f, 1f), new Vector2(2f, -2f));

            GameObject fillObject = CreatePanel("Fill", background.transform, Vector2.zero, Vector2.zero, fillColor);
            RectTransform fillRect = fillObject.GetComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = new Vector2(5f, 5f);
            fillRect.offsetMax = new Vector2(-5f, -5f);
            fillRect.pivot = new Vector2(0f, 0.5f);
            fillObject.GetComponent<Image>().raycastTarget = false;
            fill = fillObject.GetComponent<Image>();

            label = CreateText("Label", background.transform, string.Empty, Vector2.zero, size, 18, TextColor, TextAnchor.MiddleCenter, FontStyle.Bold);
            label.raycastTarget = false;
        }

        private static void SetBarFill(Image fill, int current, int maximum)
        {
            RectTransform rect = fill.rectTransform;
            Vector2 anchorMax = rect.anchorMax;
            anchorMax.x = maximum > 0 ? Mathf.Clamp01((float)current / maximum) : 0f;
            rect.anchorMax = anchorMax;
        }

        private GameObject CreatePanel(string name, Transform parent, Vector2 position, Vector2 size, Color color)
        {
            GameObject panel = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            panel.layer = LayerMask.NameToLayer("UI");
            panel.transform.SetParent(parent, false);
            RectTransform rect = panel.GetComponent<RectTransform>();
            SetRect(rect, position, size);
            Image image = panel.GetComponent<Image>();
            image.color = color;
            return panel;
        }

        private Text CreateText(string name, Transform parent, string content, Vector2 position, Vector2 size, int fontSize, Color color, TextAnchor alignment, FontStyle style)
        {
            GameObject textObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            textObject.layer = LayerMask.NameToLayer("UI");
            textObject.transform.SetParent(parent, false);
            SetRect(textObject.GetComponent<RectTransform>(), position, size);

            Text text = textObject.GetComponent<Text>();
            text.font = interfaceFont;
            text.text = content;
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.color = color;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        private void CreateButton(string name, Transform parent, string label, Vector2 position, Vector2 size, UnityEngine.Events.UnityAction onClick)
        {
            GameObject buttonObject = CreatePanel(name, parent, position, size, new Color(0.64f, 0.38f, 0.1f, 1f));
            Button button = buttonObject.AddComponent<Button>();
            button.targetGraphic = buttonObject.GetComponent<Image>();
            button.onClick.AddListener(onClick);
            AddOutline(buttonObject, GoldColor, new Vector2(3f, -3f));

            Text buttonLabel = CreateText("Label", buttonObject.transform, label, Vector2.zero, size, 21, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            buttonLabel.raycastTarget = false;
        }

        private static void AddOutline(GameObject target, Color color, Vector2 distance)
        {
            Outline outline = target.AddComponent<Outline>();
            outline.effectColor = color;
            outline.effectDistance = distance;
            outline.useGraphicAlpha = true;
        }

        private static void SetRect(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            rect.localScale = Vector3.one;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.localScale = Vector3.one;
        }
    }
}
