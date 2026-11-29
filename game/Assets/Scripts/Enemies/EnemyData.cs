using UnityEngine;

namespace SubterraneanSpire.Enemies
{
    // One spawnable enemy kind. Elite variants are separate assets that reuse the same prefab
    // with higher stats, a tint and a later minFloor. Behaviour timings live on the prefab.
    [CreateAssetMenu(menuName = "Spire/Enemy", fileName = "Enemy")]
    public class EnemyData : ScriptableObject
    {
        public Enemy prefab;
        public float maxHealth = 3f;
        public float moveSpeed = 2f;       // tiles per second
        public float contactDamage = 1f;
        public float attackSpeed = 1f;     // divides attack cooldowns
        public int minFloor = 1;           // first floor this enemy can spawn on
        public float weight = 1f;          // relative spawn chance among the kinds allowed on a floor
        public Color tint = Color.white;
        public float scale = 1f;
        public int points = 100;           // per kill, before the combo multiplier
    }
}
