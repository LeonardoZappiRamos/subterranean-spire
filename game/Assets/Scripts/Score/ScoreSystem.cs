using System;
using SubterraneanSpire.Combat;
using SubterraneanSpire.Enemies;
using SubterraneanSpire.Rooms;
using UnityEngine;

namespace SubterraneanSpire.Score
{
    // Points and combo for one run (rules in AGENTS.md > Combo). Kills pay points x combo;
    // clearing a room pays a flat bonus, more when the player wasn't hit in it.
    public class ScoreSystem : MonoBehaviour
    {
        [SerializeField] RoomController rooms;
        [SerializeField] HealthSystem player;

        [Header("Points")]
        [SerializeField] int roomClearPoints = 250;
        [SerializeField] int noHitRoomPoints = 250;

        [Header("Combo")]
        [SerializeField] float perKill = 0.2f;
        [SerializeField] float noHitRoomBonus = 0.5f;
        [SerializeField] float maxCombo = 5f;
        [SerializeField] float decayAmount = 0.2f;
        [SerializeField] float decayInterval = 4f;  // seconds without a kill

        public int Score { get; private set; }
        public float Combo { get; private set; } = 1f;
        public float MaxCombo { get; private set; } = 1f;
        public int Floor { get; private set; }
        public float RunTime { get; private set; }  // scaled time, so the item pause doesn't count

        public event Action Changed;

        bool fighting;     // enemies alive: the combo decays and the run clock ticks
        bool hitThisRoom;
        float sinceKill;

        void Awake()
        {
            // Awake, not Start: RoomController starts floor 1 in its own Start.
            rooms.FloorStarted += OnFloorStarted;
            rooms.RoomCleared += OnRoomCleared;
            player.Damaged += OnPlayerHit;
            Enemy.Killed += OnKill;
        }

        void OnDestroy() => Enemy.Killed -= OnKill;  // static event outlives the scene

        void Update()
        {
            if (player.IsDead) return;
            RunTime += Time.deltaTime;
            if (!fighting) return;

            sinceKill += Time.deltaTime;
            if (sinceKill < decayInterval) return;
            sinceKill -= decayInterval;
            SetCombo(Combo - decayAmount);
        }

        void OnFloorStarted(int floor)
        {
            Floor = floor;
            fighting = true;
            hitThisRoom = false;
            sinceKill = 0f;
            Changed?.Invoke();
        }

        void OnKill(Enemy enemy)
        {
            Score += Mathf.RoundToInt(enemy.Data.points * Combo);
            sinceKill = 0f;
            SetCombo(Combo + perKill);
        }

        void OnRoomCleared()
        {
            fighting = false;
            Score += roomClearPoints;
            if (hitThisRoom)
            {
                Changed?.Invoke();
                return;
            }
            Score += noHitRoomPoints;
            SetCombo(Combo + noHitRoomBonus);
        }

        void OnPlayerHit(float _)
        {
            hitThisRoom = true;
            SetCombo(1f);
        }

        void SetCombo(float value)
        {
            // Round to one decimal so repeated +0.2 steps don't drift (1.0, 1.2, ... 5.0).
            Combo = Mathf.Clamp(Mathf.Round(value * 10f) / 10f, 1f, maxCombo);
            MaxCombo = Mathf.Max(MaxCombo, Combo);
            Changed?.Invoke();
        }
    }
}
