using UnityEngine;

namespace SubterraneanSpire.Rooms
{
    // How each floor gets harder: more enemies, more health, a bit more speed (all linear, capped).
    [CreateAssetMenu(menuName = "Spire/Floor Scaling", fileName = "FloorScaling")]
    public class FloorScaling : ScriptableObject
    {
        public float baseEnemies = 3f;
        public float enemiesPerFloor = 0.5f;
        public int maxEnemies = 12;
        public float healthPerFloor = 0.1f;   // +10% enemy health per floor
        public float speedPerFloor = 0.03f;
        public float maxSpeedMultiplier = 1.5f;

        public int EnemyCount(int floor) => Mathf.Min(maxEnemies, Mathf.FloorToInt(baseEnemies + enemiesPerFloor * (floor - 1)));
        public float HealthMultiplier(int floor) => 1f + healthPerFloor * (floor - 1);
        public float SpeedMultiplier(int floor) => Mathf.Min(maxSpeedMultiplier, 1f + speedPerFloor * (floor - 1));
    }
}
