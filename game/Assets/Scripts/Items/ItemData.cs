using UnityEngine;

namespace SubterraneanSpire.Items
{
    // A run upgrade. Every field is added to the player when picked, so items stack
    // (two Double Shots = triple shot). Leave a field at 0 when the item doesn't touch it.
    [CreateAssetMenu(menuName = "Spire/Item", fileName = "Item")]
    public class ItemData : ScriptableObject
    {
        public string displayName;
        [TextArea] public string description;

        [Header("Shooting")]
        public float damage;
        public float fireRate;         // shots per second
        public float range;            // tiles
        public int extraProjectiles;
        public int pierce;             // enemies a shot passes through

        [Header("Body")]
        public float moveSpeed;        // tiles per second
        public float maxHealth;        // also fills the new heart
        public float heal;
        public float shield;
    }
}
