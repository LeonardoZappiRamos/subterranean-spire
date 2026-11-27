using System.Collections.Generic;
using System.Linq;
using SubterraneanSpire.Combat;
using SubterraneanSpire.Enemies;
using UnityEngine;

namespace SubterraneanSpire.Rooms
{
    // Procedural spawns: how many and how strong comes from FloorScaling, which kinds from
    // EnemyData (minFloor, weight), where from the room's open cells away from the player.
    public class WaveSpawner : MonoBehaviour
    {
        [SerializeField] EnemyData[] enemies;
        [SerializeField] FloorScaling scaling;
        [SerializeField] float minDistanceFromPlayer = 4f;  // tiles

        public List<HealthSystem> Spawn(int floor, List<Vector2> openCells, Vector2 player, Transform parent)
        {
            var pool = enemies.Where(e => e.minFloor <= floor).ToList();
            var spots = openCells.Where(c => Vector2.Distance(c, player) >= minDistanceFromPlayer).ToList();
            var spawned = new List<HealthSystem>();

            for (var i = 0; i < scaling.EnemyCount(floor) && spots.Count > 0; i++)
            {
                var index = Random.Range(0, spots.Count);
                var data = PickWeighted(pool);
                var enemy = Instantiate(data.prefab, spots[index], Quaternion.identity, parent);
                spots.RemoveAt(index);
                enemy.Setup(data, scaling.HealthMultiplier(floor), scaling.SpeedMultiplier(floor));
                spawned.Add(enemy.GetComponent<HealthSystem>());
            }
            return spawned;
        }

        static EnemyData PickWeighted(List<EnemyData> pool)
        {
            var roll = Random.value * pool.Sum(e => e.weight);
            foreach (var data in pool)
                if ((roll -= data.weight) <= 0f) return data;
            return pool[pool.Count - 1];
        }
    }
}
