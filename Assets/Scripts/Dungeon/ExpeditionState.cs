using System;
using UnityEngine;

namespace Grimatch
{
    public enum DungeonRoomType
    {
        Combat,
        Elite,
        Treasure,
        Rest,
        Merchant,
        Boss
    }

    public enum ExpeditionPhase
    {
        Idle,
        ChoosingRoute,
        InCombat,
        RoomEvent,
        Ended
    }

    public enum ExpeditionEndReason
    {
        Death,
        Timeout,
        Extracted,
        BossCleared
    }

    public readonly struct DungeonRoomChoice
    {
        public DungeonRoomChoice(
            DungeonRoomType roomType,
            string title,
            string description,
            string reward,
            string danger)
        {
            RoomType = roomType;
            Title = title;
            Description = description;
            Reward = reward;
            Danger = danger;
        }

        public DungeonRoomType RoomType { get; }
        public string Title { get; }
        public string Description { get; }
        public string Reward { get; }
        public string Danger { get; }
    }

    public readonly struct CombatEncounterPlan
    {
        public CombatEncounterPlan(
            DungeonRoomType roomType,
            int floor,
            int enemyIndex,
            int difficultyTier)
        {
            RoomType = roomType;
            Floor = floor;
            EnemyIndex = enemyIndex;
            DifficultyTier = difficultyTier;
        }

        public DungeonRoomType RoomType { get; }
        public int Floor { get; }
        public int EnemyIndex { get; }
        public int DifficultyTier { get; }
        public bool IsElite => RoomType == DungeonRoomType.Elite;
        public bool IsBoss => RoomType == DungeonRoomType.Boss;
    }

    public readonly struct ExpeditionResult
    {
        public ExpeditionResult(
            ExpeditionEndReason reason,
            int floorsReached,
            int roomsCompleted,
            int enemiesDefeated,
            int goldCollected,
            int goldRemaining,
            float timeRemaining,
            int lanternEnergy)
        {
            Reason = reason;
            FloorsReached = floorsReached;
            RoomsCompleted = roomsCompleted;
            EnemiesDefeated = enemiesDefeated;
            GoldCollected = goldCollected;
            GoldRemaining = goldRemaining;
            TimeRemaining = timeRemaining;
            LanternEnergy = lanternEnergy;
        }

        public ExpeditionEndReason Reason { get; }
        public int FloorsReached { get; }
        public int RoomsCompleted { get; }
        public int EnemiesDefeated { get; }
        public int GoldCollected { get; }
        public int GoldRemaining { get; }
        public float TimeRemaining { get; }
        public int LanternEnergy { get; }
        public bool WasSuccessful => Reason == ExpeditionEndReason.Extracted || Reason == ExpeditionEndReason.BossCleared;
    }

    /// <summary>
    /// Mutable state for one expedition. CombatState is the authoritative player resource state.
    /// </summary>
    public sealed class ExpeditionState
    {
        private readonly ExpeditionSettings settings;

        public ExpeditionState(ExpeditionSettings settings, CombatState playerState)
        {
            this.settings = settings != null ? settings : throw new ArgumentNullException(nameof(settings));
            PlayerState = playerState != null ? playerState : throw new ArgumentNullException(nameof(playerState));
            TimeRemaining = settings.StartingTime;
            Phase = ExpeditionPhase.ChoosingRoute;
        }

        public CombatState PlayerState { get; }
        public ExpeditionPhase Phase { get; set; }
        public DungeonRoomChoice CurrentRoom { get; private set; }
        public int CurrentFloor { get; private set; }
        public int RoomsCompleted { get; private set; }
        public int EnemiesDefeated { get; private set; }
        public int GoldEarned { get; private set; }
        public float TimeRemaining { get; private set; }
        public bool HasCurrentRoom { get; private set; }

        public void BeginRoom(DungeonRoomChoice room)
        {
            if (Phase != ExpeditionPhase.ChoosingRoute)
            {
                throw new InvalidOperationException("A room can only begin from route selection.");
            }

            CurrentFloor++;
            CurrentRoom = room;
            HasCurrentRoom = true;
        }

        public void CompleteRoom(bool enemyDefeated)
        {
            if (!HasCurrentRoom)
            {
                return;
            }

            RoomsCompleted++;
            if (enemyDefeated)
            {
                EnemiesDefeated++;
            }

            HasCurrentRoom = false;
        }

        public void RecordGoldEarned(int amount)
        {
            GoldEarned += Mathf.Max(0, amount);
        }

        public float AddTime(float seconds, float multiplier = 1f)
        {
            float before = TimeRemaining;
            TimeRemaining = Mathf.Min(settings.MaximumTime, TimeRemaining + Mathf.Max(0f, seconds) * Mathf.Max(0f, multiplier));
            return TimeRemaining - before;
        }

        public void TickTime(float deltaTime)
        {
            TimeRemaining = Mathf.Max(0f, TimeRemaining - Mathf.Max(0f, deltaTime));
        }

        public ExpeditionResult CreateResult(ExpeditionEndReason reason)
        {
            return new ExpeditionResult(
                reason,
                CurrentFloor,
                RoomsCompleted,
                EnemiesDefeated,
                GoldEarned,
                PlayerState.Gold,
                TimeRemaining,
                PlayerState.LanternEnergy);
        }
    }
}
