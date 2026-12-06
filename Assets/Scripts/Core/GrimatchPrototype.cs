using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Grimatch
{
    public sealed class GrimatchPrototype : MonoBehaviour
    {
        private const int BoardWidth = 6;
        private const int BoardHeight = 5;

        private static readonly Color GoldColor = new Color(1f, 0.78f, 0.22f, 1f);

        [Header("Gameplay Data")]
        [SerializeField] private TileDefinition[] tileDefinitions;
        [SerializeField] private PhaseTwoSettings phaseTwoSettings;
        [SerializeField] private EnemyManager enemyManager;
        [SerializeField] private ExpeditionManager expeditionManager;
        [SerializeField] private GameFlowController gameFlow;
        [SerializeField] private GameAudio gameAudio;

        [Header("Scene UI")]
        [SerializeField] private TMP_Text playerHealthText;
        [SerializeField] private Image playerHealthFill;
        [SerializeField] private TMP_Text armorText;
        [SerializeField] private TMP_Text goldText;
        [SerializeField] private TMP_Text combatLogText;
        [SerializeField] private RectTransform tileGrid;
        [SerializeField] private GameObject resultOverlay;
        [SerializeField] private TMP_Text resultTitle;
        [SerializeField] private TMP_Text resultDetails;
        [SerializeField] private Button restartButton;
        [SerializeField] private TMP_Text restartButtonLabel;
        [SerializeField] private CombatFeedback combatFeedback;
        [SerializeField] private PlayerPresentation playerPresentation;

        [Header("Player Tuning")]
        [Min(1)] [SerializeField] private int playerMaxHealth = 100;

        [Header("Board Timing")]
        [Min(0f)] [SerializeField] private float swapPause = 0.16f;
        [Min(0f)] [SerializeField] private float clearPause = 0.22f;
        [Min(0f)] [SerializeField] private float fallPause = 0.24f;

        private readonly Dictionary<TileCategory, TileDefinition> definitionsByCategory = new Dictionary<TileCategory, TileDefinition>();
        private readonly List<string> combatLog = new List<string>();

        private BoardModel board;
        private CombatState combat;
        private ComboState combo;
        private TileButton[,] tileViews;
        private TileButton selectedTile;
        private CombatEncounterPlan currentEncounterPlan;
        private bool inputEnabled;

        private bool InCombat => expeditionManager.State != null && expeditionManager.State.Phase == ExpeditionPhase.InCombat;
        private bool BattleIsOver => combat != null && (combat.PlayerIsDead || enemyManager.IsDead);
        private RunBuildManager BuildManager => expeditionManager.BuildManager;

        public bool HasLiveExpedition => expeditionManager.State != null && expeditionManager.State.Phase != ExpeditionPhase.Ended;
        public bool CanPause =>
            HasLiveExpedition &&
            !resultOverlay.activeSelf &&
            !BuildManager.RelicChoiceActive &&
            (inputEnabled || expeditionManager.State.Phase == ExpeditionPhase.ChoosingRoute || expeditionManager.State.Phase == ExpeditionPhase.RoomEvent);

        private readonly struct CreatedSpecial
        {
            public CreatedSpecial(BoardPosition position, SpecialTileType type)
            {
                Position = position;
                Type = type;
            }

            public BoardPosition Position { get; }
            public SpecialTileType Type { get; }
        }

        private void Start()
        {
            if (!LoadDefinitions() || !ValidateSceneReferences() || !BindTileViews())
            {
                enabled = false;
                return;
            }

            expeditionManager.CombatEncounterRequested += HandleCombatEncounterRequested;
            expeditionManager.ExpeditionFailureRequested += HandleExpeditionFailureRequested;
            expeditionManager.ExpeditionEnded += HandleExpeditionEnded;
            expeditionManager.MessageRaised += HandleExpeditionMessage;
            expeditionManager.PlayerDamaged += HandleEnvironmentalDamage;
            expeditionManager.LootCollected += HandleLootCollected;
            gameFlow.Initialize();
        }

        private void Update()
        {
            if (combo == null || combat == null || phaseTwoSettings == null)
            {
                return;
            }

            bool canDecay = inputEnabled && InCombat && !BattleIsOver;
            if (combo.Tick(Time.deltaTime, canDecay, phaseTwoSettings))
            {
                combatFeedback.UpdateComboDecay(combo.Meter, phaseTwoSettings.MaximumComboMeter);
            }
        }

        private void OnDestroy()
        {
            if (expeditionManager != null)
            {
                expeditionManager.CombatEncounterRequested -= HandleCombatEncounterRequested;
                expeditionManager.ExpeditionFailureRequested -= HandleExpeditionFailureRequested;
                expeditionManager.ExpeditionEnded -= HandleExpeditionEnded;
                expeditionManager.MessageRaised -= HandleExpeditionMessage;
                expeditionManager.PlayerDamaged -= HandleEnvironmentalDamage;
                expeditionManager.LootCollected -= HandleLootCollected;
            }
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

            return true;
        }

        private bool ValidateSceneReferences()
        {
            UnityEngine.Object[] requiredReferences =
            {
                phaseTwoSettings,
                enemyManager,
                expeditionManager,
                gameFlow,
                gameAudio,
                playerHealthText,
                playerHealthFill,
                armorText,
                goldText,
                combatLogText,
                tileGrid,
                resultOverlay,
                resultTitle,
                resultDetails,
                restartButton,
                restartButtonLabel,
                combatFeedback,
                playerPresentation
            };

            for (int index = 0; index < requiredReferences.Length; index++)
            {
                if (requiredReferences[index] == null)
                {
                    Debug.LogError("The gameplay scene has an unassigned reference.", this);
                    return false;
                }
            }

            if (!combatFeedback.IsConfigured || !playerPresentation.IsConfigured || !gameFlow.IsConfigured || !gameAudio.IsConfigured)
            {
                Debug.LogError("Phase 8 presentation or audio references are incomplete.", this);
                return false;
            }

            if (!enemyManager.IsConfigured)
            {
                Debug.LogError("EnemyManager requires five unique enemy definitions and complete presentation references.", enemyManager);
                return false;
            }

            if (!expeditionManager.IsConfigured)
            {
                Debug.LogError("ExpeditionManager is missing settings or authored route UI references.", expeditionManager);
                return false;
            }

            int requiredTileCount = BoardWidth * BoardHeight;
            if (tileGrid.childCount != requiredTileCount)
            {
                Debug.LogError($"Tile Grid must contain exactly {requiredTileCount} authored tile objects.", tileGrid);
                return false;
            }

            return true;
        }

        private bool BindTileViews()
        {
            tileViews = new TileButton[BoardWidth, BoardHeight];
            int childIndex = 0;

            for (int visualRow = 0; visualRow < BoardHeight; visualRow++)
            {
                int boardY = BoardHeight - 1 - visualRow;
                for (int x = 0; x < BoardWidth; x++)
                {
                    TileButton view = tileGrid.GetChild(childIndex).GetComponent<TileButton>();
                    if (view == null)
                    {
                        Debug.LogError($"Tile Grid child {childIndex} is missing TileButton.", tileGrid.GetChild(childIndex));
                        return false;
                    }

                    view.Bind(
                        x,
                        boardY,
                        definitionsByCategory[TileCategory.Sword],
                        phaseTwoSettings,
                        OnTileClicked,
                        OnTileDragged);
                    tileViews[x, boardY] = view;
                    childIndex++;
                }
            }

            return true;
        }

        public void BeginNewExpedition()
        {
            StopAllCoroutines();
            expeditionManager.SetResolutionPaused(false);
            inputEnabled = false;
            selectedTile = null;
            board = null;
            combo = new ComboState();
            combo.Reset();
            combatLog.Clear();
            resultOverlay.SetActive(false);
            restartButtonLabel.text = "NEW EXPEDITION";
            combatFeedback.ResetFeedback();
            playerPresentation.ResetPresentation();
            enemyManager.ResetEncounterPresentation();
            ClearBoardViews();
            SetBoardInteractivity(false);

            int seed = Environment.TickCount ^ GetInstanceID();
            expeditionManager.StartExpedition(
                playerMaxHealth,
                phaseTwoSettings.LanternMaximumEnergy,
                phaseTwoSettings.LanternStartingEnergy,
                seed);
            combat = expeditionManager.PlayerState;
            AddLog("Choose a route into the dungeon.");
            UpdateHud();
        }

        public void SetPauseState(bool paused)
        {
            if (expeditionManager.State == null || expeditionManager.State.Phase == ExpeditionPhase.Ended)
            {
                return;
            }

            expeditionManager.SetResolutionPaused(paused);
            if (paused)
            {
                inputEnabled = false;
                ClearSelection();
                SetBoardInteractivity(false);
            }
            else if (InCombat && !BattleIsOver)
            {
                inputEnabled = true;
                SetBoardInteractivity(true);
            }
        }

        public void HideResultOverlay()
        {
            resultOverlay.SetActive(false);
        }

        public void ApplyPresentationPreferences()
        {
            RefreshBoard();
            if (tileViews == null)
            {
                return;
            }

            for (int y = 0; y < BoardHeight; y++)
            {
                for (int x = 0; x < BoardWidth; x++)
                {
                    tileViews[x, y].SetSelected(false);
                }
            }
        }

        private void HandleCombatEncounterRequested(CombatEncounterPlan plan)
        {
            StartCombatEncounter(plan);
        }

        private void HandleExpeditionFailureRequested(ExpeditionEndReason reason)
        {
            StopAllCoroutines();
            inputEnabled = false;
            SetBoardInteractivity(false);
            StartCoroutine(CompleteBossFailure(reason));
        }

        private IEnumerator CompleteBossFailure(ExpeditionEndReason reason)
        {
            if (reason == ExpeditionEndReason.Death)
            {
                yield return playerPresentation.PlayDefeat();
            }

            yield return enemyManager.BossPresentation.PlayDefeat(enemyManager.CurrentDefinition);
            expeditionManager.CompleteFailure(reason);
        }

        private void HandleExpeditionEnded(ExpeditionResult result)
        {
            StopAllCoroutines();
            expeditionManager.SetResolutionPaused(false);
            inputEnabled = false;
            SetBoardInteractivity(false);
            enemyManager.BossPresentation.ResetPresentation();
            if (result.Reason == ExpeditionEndReason.Death)
            {
                StartCoroutine(ShowResultAfterDefeat(result));
                return;
            }

            PresentExpeditionResult(result);
        }

        private IEnumerator ShowResultAfterDefeat(ExpeditionResult result)
        {
            yield return playerPresentation.PlayDefeat();
            PresentExpeditionResult(result);
        }

        private void PresentExpeditionResult(ExpeditionResult result)
        {
            int relicCount = BuildManager.ActiveRun != null ? BuildManager.ActiveRun.RelicCount : 0;
            int relicsDiscovered = BuildManager.CurrentRunNewDiscoveries;
            ShowExpeditionResult(result, relicCount, relicsDiscovered);
            BuildManager.EndRun();
            gameFlow.NotifyExpeditionEnded();
        }

        private void HandleEnvironmentalDamage(int damage)
        {
            if (!combat.PlayerIsDead)
            {
                playerPresentation.PlayHit();
            }

            gameAudio.PlayEnemyAttack();
            combatFeedback.ShowIncomingDamage(
                new EnemyAttackResult(damage, 0, false, string.Empty),
                EnemyAttackKind.Special,
                phaseTwoSettings.NotificationDuration);
            UpdateHud();
        }

        private void HandleLootCollected()
        {
            gameAudio.PlayLoot();
        }

        private void HandleExpeditionMessage(string message)
        {
            AddLog(message);
            UpdateHud();
        }

        private void StartCombatEncounter(CombatEncounterPlan plan)
        {
            StopAllCoroutines();
            currentEncounterPlan = plan;
            expeditionManager.SetResolutionPaused(plan.IsBoss);
            int seed = Environment.TickCount ^ GetInstanceID() ^ plan.Floor;
            board = new BoardModel(BoardWidth, BoardHeight, seed);
            board.GeneratePlayableBoard();
            combat = expeditionManager.PlayerState;
            combat.PrepareForEncounter();
            combo = new ComboState();
            combo.Reset();
            enemyManager.BeginEncounter(plan.EnemyIndex, plan.DifficultyTier, 0, plan.IsBoss);
            selectedTile = null;
            resultOverlay.SetActive(false);
            combatFeedback.ResetFeedback();
            AddLog($"Floor {plan.Floor}: {enemyManager.CurrentDefinition.DisplayName} blocks the path.");
            AddLog(plan.IsBoss ? enemyManager.CurrentEnemy.ActivePhase.StrategyHint : enemyManager.CurrentDefinition.StrategyHint);
            inputEnabled = !plan.IsBoss;
            RefreshBoard();
            UpdateHud();
            SetBoardInteractivity(!plan.IsBoss);
            if (plan.IsBoss)
            {
                gameAudio.PlayBossEncounter();
                StartCoroutine(PlayBossIntroduction());
            }
        }

        private IEnumerator PlayBossIntroduction()
        {
            yield return enemyManager.BossPresentation.PlayIntroduction(enemyManager.CurrentEnemy);
            expeditionManager.SetResolutionPaused(false);
            inputEnabled = true;
            SetBoardInteractivity(true);
        }

        private void OnTileClicked(TileButton tile)
        {
            if (!inputEnabled || !InCombat || BattleIsOver)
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
            if (!inputEnabled || !InCombat || BattleIsOver)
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
            expeditionManager.SetResolutionPaused(true);
            inputEnabled = false;
            SetBoardInteractivity(false);
            gameAudio.PlaySwap();

            yield return tileViews[first.X, first.Y].AnimateSwapWith(tileViews[second.X, second.Y], swapPause);
            board.Swap(first, second);
            RefreshBoard();

            List<MatchGroup> matches = board.FindMatches();
            if (matches.Count == 0)
            {
                yield return tileViews[first.X, first.Y].AnimateSwapWith(tileViews[second.X, second.Y], swapPause);
                board.Swap(first, second);
                RefreshBoard();
                combo.RegisterInvalidSwap(phaseTwoSettings);
                gameAudio.PlayInvalidSwap();
                AddLog("Invalid swap. Combo meter falls; enemy intent does not advance.");
                UpdateHud();
                expeditionManager.SetResolutionPaused(false);
                inputEnabled = true;
                SetBoardInteractivity(true);
                yield break;
            }

            int cascadeStep = 0;
            int moveMatchGroupCount = 0;
            bool specialSafetyLimitReached = false;
            while (matches.Count > 0 && cascadeStep < phaseTwoSettings.MaximumCascadeSteps)
            {
                cascadeStep++;
                moveMatchGroupCount += matches.Count;
                bool isCascade = cascadeStep > 1;
                combo.RegisterMatches(matches.Count, isCascade, phaseTwoSettings);

                if (isCascade)
                {
                    AddLog($"Cascade x{cascadeStep}!");
                    combatFeedback.ShowCascade(cascadeStep, phaseTwoSettings.NotificationDuration);
                    gameAudio.PlayCascade();
                }

                ComboBonusTier bonus = phaseTwoSettings.GetComboBonus(combo.Meter);
                combatFeedback.ShowCombo(combo.MatchCount, bonus, phaseTwoSettings.NotificationDuration);

                HashSet<BoardPosition> matchedPositions = CollectMatchedPositions(matches);
                HashSet<BoardPosition> protectedPositions = new HashSet<BoardPosition>();
                List<CreatedSpecial> createdSpecials = CreateSpecialTiles(
                    matches,
                    cascadeStep,
                    first,
                    second,
                    protectedPositions);

                RefreshBoard();
                ApplyMatches(matches, cascadeStep);

                SpecialResolution specialResolution = board.ResolveSpecials(
                    matchedPositions,
                    protectedPositions,
                    phaseTwoSettings.BombRadius,
                    phaseTwoSettings.MaximumSpecialActivations);

                PresentCreatedSpecials(createdSpecials);
                PresentSpecialActivations(specialResolution);
                if (createdSpecials.Count > 0 || specialResolution.Activations.Count > 0)
                {
                    yield return new WaitForSeconds(phaseTwoSettings.SpecialEffectDuration * 0.55f);
                }

                foreach (BoardPosition position in specialResolution.PositionsToClear)
                {
                    tileViews[position.X, position.Y].PlayDestructionAnimation(clearPause);
                }

                yield return new WaitForSeconds(clearPause);
                board.ClearPositions(specialResolution.PositionsToClear);
                RefreshBoard();

                board.CollapseAndRefill();
                RefreshBoard();
                PlayFallAnimations(specialResolution.PositionsToClear);
                yield return new WaitForSeconds(fallPause);

                if (specialResolution.SafetyLimitReached)
                {
                    specialSafetyLimitReached = true;
                    break;
                }

                matches = board.FindMatches();
            }

            int cursesBeforeReshuffle = board.CountCursedTiles();
            if (specialSafetyLimitReached || matches.Count > 0)
            {
                Debug.LogWarning("Board resolution safety limit reached. Regenerating the board.", this);
                board.GeneratePlayableBoard();
                AddLog("Unstable board reshuffled safely.");
                RefreshBoard();
            }
            else if (board.EnsurePlayableBoard())
            {
                AddLog("No moves remained. Board reshuffled.");
                RefreshBoard();
            }

            if (cursesBeforeReshuffle > 0 && board.CountCursedTiles() == 0)
            {
                AddLog("The reshuffle dispersed every curse.");
            }

            expeditionManager.AwardComboTime(moveMatchGroupCount);
            enemyManager.RefreshPresentation(board.CountCursedTiles());

            if (enemyManager.HasPendingBossTransition)
            {
                yield return ResolveBossPhaseTransition();
                yield break;
            }

            if (!enemyManager.IsDead)
            {
                yield return new WaitForSeconds(0.2f);
                ResolveEnemyTurn();
            }

            UpdateHud();
            if (combat.PlayerIsDead)
            {
                if (currentEncounterPlan.IsBoss)
                {
                    yield return CompleteBossFailure(ExpeditionEndReason.Death);
                    yield break;
                }

                expeditionManager.SetResolutionPaused(false);
                expeditionManager.FailPlayerDeath();
                yield break;
            }

            if (enemyManager.IsDead)
            {
                yield return playerPresentation.PlayVictory();
                if (currentEncounterPlan.IsBoss)
                {
                    gameAudio.PlayVictory();
                    yield return enemyManager.BossPresentation.PlayVictory(enemyManager.CurrentDefinition);
                }

                CompleteCombatRoom();
                yield break;
            }

            expeditionManager.SetResolutionPaused(false);
            inputEnabled = true;
            SetBoardInteractivity(true);
        }

        private IEnumerator ResolveBossPhaseTransition()
        {
            BossPhaseDefinition nextPhase = enemyManager.PendingBossPhase;
            if (nextPhase == null)
            {
                yield break;
            }

            AddLog(nextPhase.TransitionMessage);
            gameAudio.PlayBossPhase();
            yield return enemyManager.BossPresentation.PlayPhaseTransition(nextPhase);
            enemyManager.CommitBossPhaseTransition();
            AddLog(enemyManager.CurrentEnemy.ActivePhase.StrategyHint);
            UpdateHud();
            expeditionManager.SetResolutionPaused(false);
            inputEnabled = true;
            SetBoardInteractivity(true);
        }

        private void ResolveEnemyTurn()
        {
            int activeCurses = board.CountCursedTiles();
            EnemyTurnResult turn = enemyManager.AdvanceAfterPlayerMove(activeCurses);
            if (turn.Executed)
            {
                gameAudio.PlayEnemyAttack();
            }

            if (turn.HasOutcome && (turn.Interrupted || turn.CurseCount > 0 || turn.Damage <= 0))
            {
                AddLog(turn.Message);
            }

            if (turn.Interrupted)
            {
                combatFeedback.ShowPowerfulAttack(new Color(0.35f, 0.88f, 1f, 1f), phaseTwoSettings.SpecialEffectDuration);
            }

            if (turn.Executed && turn.CurseCount > 0)
            {
                List<BoardPosition> cursedPositions = board.ApplyRandomCurses(turn.CurseCount);
                AddLog($"{cursedPositions.Count} tiles are cursed. Clear them before Hex Burst.");
                RefreshBoard();
            }

            if (turn.Executed && turn.Damage > 0)
            {
                EnemyAttackResult attackResult = combat.ResolveEnemyAttack(
                    turn,
                    enemyManager.CurrentDefinition.DisplayName);
                AddLog(attackResult.Message);
                if (attackResult.AbsorbedDamage > 0)
                {
                    gameAudio.PlayBlock();
                }

                if (attackResult.HealthDamage > 0 && !combat.PlayerIsDead)
                {
                    playerPresentation.PlayHit();
                }
                else if (attackResult.HealthDamage == 0 && attackResult.AbsorbedDamage > 0)
                {
                    playerPresentation.PlayBlock();
                }

                combatFeedback.ShowIncomingDamage(
                    attackResult,
                    turn.Attack.AttackKind,
                    phaseTwoSettings.NotificationDuration);
            }

            enemyManager.RefreshPresentation(board.CountCursedTiles());
        }

        private void CompleteCombatRoom()
        {
            expeditionManager.SetResolutionPaused(false);
            inputEnabled = false;
            SetBoardInteractivity(false);
            int reward = enemyManager.ClaimGoldReward();
            if (reward > 0)
            {
                gameAudio.PlayLoot();
            }

            expeditionManager.CompleteCombatEncounter(reward);
            UpdateHud();
        }

        private List<CreatedSpecial> CreateSpecialTiles(
            IReadOnlyList<MatchGroup> matches,
            int cascadeStep,
            BoardPosition first,
            BoardPosition second,
            ISet<BoardPosition> protectedPositions)
        {
            List<CreatedSpecial> createdSpecials = new List<CreatedSpecial>();
            bool isCascade = cascadeStep > 1;

            for (int groupIndex = 0; groupIndex < matches.Count; groupIndex++)
            {
                MatchGroup match = matches[groupIndex];
                bool hasSpecial = phaseTwoSettings.TryGetSpecialForMatch(
                    match.Category,
                    match.Size,
                    isCascade,
                    out SpecialTileType specialType);
                if (!hasSpecial && match.Category == TileCategory.Magic)
                {
                    hasSpecial = BuildManager.TryCreateArcaneSpecial(out specialType);
                }

                if (!hasSpecial)
                {
                    continue;
                }

                BoardPosition? preferredPrimary = cascadeStep == 1 ? second : (BoardPosition?)null;
                BoardPosition? preferredSecondary = cascadeStep == 1 ? first : (BoardPosition?)null;
                if (!board.TryCreateSpecial(
                        match,
                        specialType,
                        preferredPrimary,
                        preferredSecondary,
                        protectedPositions,
                        out BoardPosition createdPosition))
                {
                    continue;
                }

                protectedPositions.Add(createdPosition);
                createdSpecials.Add(new CreatedSpecial(createdPosition, specialType));
            }

            return createdSpecials;
        }

        private void ApplyMatches(IReadOnlyList<MatchGroup> matches, int cascadeStep)
        {
            HashSet<BoardPosition> animatedPositions = new HashSet<BoardPosition>();
            ComboBonusTier bonus = phaseTwoSettings.GetComboBonus(combo.Meter);

            for (int groupIndex = 0; groupIndex < matches.Count; groupIndex++)
            {
                MatchGroup match = matches[groupIndex];
                enemyManager.ObserveMatch(match.Category, match.Size);

                TileDefinition definition = definitionsByCategory[match.Category];
                float valueMultiplier = phaseTwoSettings.GetMatchValueMultiplier(
                    match.Category,
                    combo.Meter,
                    cascadeStep);
                valueMultiplier *= BuildManager.GetMatchMultiplier(match.Category);
                bool canCrit = match.Category == TileCategory.Sword || match.Category == TileCategory.Magic;
                bool critical = canCrit && UnityEngine.Random.value < bonus.CriticalChance;
                MatchEffectResult result = combat.ApplyMatch(
                    definition,
                    match.Size,
                    valueMultiplier,
                    critical,
                    phaseTwoSettings.CriticalDamageMultiplier,
                    enemyManager.ApplyPlayerDamage);

                if (match.Category == TileCategory.Gold && result.AppliedValue > 0)
                {
                    expeditionManager.RecordGoldEarned(result.AppliedValue);
                }

                string relicEffectMessage = BuildManager.ApplyMatchRelicEffects(match.Category, combat, enemyManager);
                if (!string.IsNullOrWhiteSpace(relicEffectMessage))
                {
                    AddLog(relicEffectMessage);
                }

                gameAudio.PlayMatch(match.Category);
                playerPresentation.PlayMatch(match.Category);
                AddLog(result.Message);
                combatFeedback.ShowMatchEffect(result, phaseTwoSettings.NotificationDuration);
                if (match.Size >= 5 || critical)
                {
                    combatFeedback.ShowPowerfulAttack(definition.DisplayColor, phaseTwoSettings.SpecialEffectDuration);
                }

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

        private void PresentCreatedSpecials(IReadOnlyList<CreatedSpecial> createdSpecials)
        {
            for (int index = 0; index < createdSpecials.Count; index++)
            {
                CreatedSpecial created = createdSpecials[index];
                SpecialTilePresentation presentation = phaseTwoSettings.GetSpecialPresentation(created.Type);
                AddLog($"{created.Type} tile forged.");
                combatFeedback.ShowSpecial(created.Type, presentation.Color, phaseTwoSettings.NotificationDuration);
                tileViews[created.Position.X, created.Position.Y].PlaySpecialActivation(
                    presentation.Color,
                    phaseTwoSettings.SpecialEffectDuration);
            }
        }

        private void PresentSpecialActivations(SpecialResolution specialResolution)
        {
            for (int index = 0; index < specialResolution.Activations.Count; index++)
            {
                SpecialActivation activation = specialResolution.Activations[index];
                SpecialTilePresentation presentation = phaseTwoSettings.GetSpecialPresentation(activation.Special.Type);
                AddLog(GetSpecialActivationMessage(activation.Special));
                combatFeedback.ShowSpecial(
                    activation.Special.Type,
                    presentation.Color,
                    phaseTwoSettings.NotificationDuration);
                tileViews[activation.Position.X, activation.Position.Y].PlaySpecialActivation(
                    presentation.Color,
                    phaseTwoSettings.SpecialEffectDuration);
            }

            if (specialResolution.LanternActivations > 0)
            {
                int restoredEnergy = combat.RestoreLanternEnergy(
                    specialResolution.LanternActivations * phaseTwoSettings.LanternRestoreAmount);
                AddLog($"Lantern energy restored by {restoredEnergy}.");
                UpdateHud();
            }
        }

        private static HashSet<BoardPosition> CollectMatchedPositions(IReadOnlyList<MatchGroup> matches)
        {
            HashSet<BoardPosition> positions = new HashSet<BoardPosition>();
            for (int groupIndex = 0; groupIndex < matches.Count; groupIndex++)
            {
                for (int positionIndex = 0; positionIndex < matches[groupIndex].Positions.Count; positionIndex++)
                {
                    positions.Add(matches[groupIndex].Positions[positionIndex]);
                }
            }

            return positions;
        }

        private static string GetSpecialActivationMessage(SpecialTileData special)
        {
            switch (special.Type)
            {
                case SpecialTileType.Bomb:
                    return "Bomb detonates around nearby tiles.";
                case SpecialTileType.Lightning:
                    return special.LightningDirection == LightningDirection.Column
                        ? "Lightning clears the column."
                        : "Lightning clears the row.";
                case SpecialTileType.Lantern:
                    return "Lantern tile rekindles your light.";
                default:
                    return string.Empty;
            }
        }

        private void PlayFallAnimations(HashSet<BoardPosition> clearedPositions)
        {
            for (int x = 0; x < BoardWidth; x++)
            {
                int clearedRows = 0;
                for (int y = 0; y < BoardHeight; y++)
                {
                    if (clearedPositions.Contains(new BoardPosition(x, y)))
                    {
                        clearedRows++;
                    }

                    if (clearedRows > 0)
                    {
                        tileViews[x, y].PlayFallAnimation(fallPause, clearedRows);
                    }
                }
            }
        }

        private void ShowExpeditionResult(ExpeditionResult result, int relicCount, int relicsDiscovered)
        {
            resultOverlay.SetActive(true);
            restartButtonLabel.text = "NEW EXPEDITION";
            resultTitle.text = GetExpeditionResultTitle(result.Reason);
            resultTitle.color = result.WasSuccessful
                ? GoldColor
                : new Color(0.86f, 0.22f, 0.25f, 1f);
            resultDetails.text =
                $"Floors completed: {result.RoomsCompleted}  •  Floors reached: {result.FloorsReached}\n" +
                $"Enemies: {result.EnemiesDefeated}  •  Bosses: {result.BossesDefeated}\n" +
                $"Gold collected: {result.GoldCollected}  •  Remaining: {result.GoldRemaining}\n" +
                $"Permanent resources: 0  •  Relics discovered: {relicsDiscovered}\n" +
                $"Boss reward: {(string.IsNullOrWhiteSpace(result.BossRewardName) ? "None" : result.BossRewardName)}\n" +
                $"Relics carried: {relicCount}  •  Lantern: {result.LanternEnergy}\n" +
                $"Time remaining: {result.TimeRemaining:0}s";
            UpdateHud();
        }

        private static string GetExpeditionResultTitle(ExpeditionEndReason reason)
        {
            switch (reason)
            {
                case ExpeditionEndReason.Extracted:
                    return "EXTRACTED";
                case ExpeditionEndReason.BossCleared:
                    return "DUNGEON CLEARED";
                case ExpeditionEndReason.Timeout:
                    return "TIME EXPIRED";
                default:
                    return "EXPEDITION LOST";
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
                    tileViews[x, y].SetDefinition(
                        definition,
                        board.GetSpecial(x, y),
                        board.GetModifier(x, y),
                        phaseTwoSettings);
                }
            }
        }

        private void ClearBoardViews()
        {
            if (tileViews == null)
            {
                return;
            }

            for (int y = 0; y < BoardHeight; y++)
            {
                for (int x = 0; x < BoardWidth; x++)
                {
                    tileViews[x, y].SetDefinition(null, default, default, phaseTwoSettings);
                }
            }
        }

        private void SetBoardInteractivity(bool interactable)
        {
            if (tileViews != null)
            {
                for (int y = 0; y < BoardHeight; y++)
                {
                    for (int x = 0; x < BoardWidth; x++)
                    {
                        tileViews[x, y].SetInteractable(interactable);
                    }
                }
            }

            if (enemyManager != null)
            {
                enemyManager.SetSelectionInteractable(false);
            }
        }

        private void UpdateHud()
        {
            if (combat == null)
            {
                return;
            }

            playerHealthText.text = $"HEALTH  {combat.PlayerHealth} / {combat.PlayerMaxHealth}";
            armorText.text = $"ARMOR  {combat.PlayerArmor}";
            goldText.text = $"GOLD  {combat.Gold}";
            SetBarFill(playerHealthFill, combat.PlayerHealth, combat.PlayerMaxHealth);
            combatFeedback.UpdateMeters(combo, combat, phaseTwoSettings);
            expeditionManager.RefreshHud();

            if (enemyManager.CurrentEnemy != null && InCombat)
            {
                enemyManager.RefreshPresentation(board != null ? board.CountCursedTiles() : 0);
            }
        }

        private void AddLog(string message)
        {
            if (string.IsNullOrWhiteSpace(message) || combatLogText == null)
            {
                return;
            }

            combatLog.Insert(0, message);
            while (combatLog.Count > 3)
            {
                combatLog.RemoveAt(combatLog.Count - 1);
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

        private static void SetBarFill(Image fill, int current, int maximum)
        {
            fill.fillAmount = maximum > 0 ? Mathf.Clamp01((float)current / maximum) : 0f;
        }
    }
}
