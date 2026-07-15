using SpartaDefense.Core;
using UnityEngine;

namespace SpartaDefense.Units
{
    /// <summary>
    /// Immutable, data-driven definition of a defending unit (Archer, Swordsman, Squire...).
    /// One asset per unit type. Behaviour is composed at runtime from this data plus the
    /// attack module attached to the unit prefab, so new units require no new code.
    /// </summary>
    [CreateAssetMenu(fileName = "UnitData", menuName = "Sparta Defense/Unit Data")]
    public sealed class UnitData : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string id;
        [SerializeField] private string displayName;
        [TextArea] [SerializeField] private string description;
        [SerializeField] private Sprite icon;
        [SerializeField] private GameObject prefab;

        [Header("Economy")]
        [Tooltip("Money cost to place this unit.")]
        [SerializeField, Min(0)] private int cost = 50;
        [Tooltip("Seconds the card is on cooldown after placing this unit.")]
        [SerializeField, Min(0f)] private float rechargeTime = 5f;

        [Header("Classification")]
        [SerializeField] private UnitType unitType = UnitType.Swordsman;
        [SerializeField] private UnitAttackMode attackMode = UnitAttackMode.Melee;
        [Tooltip("Projectile fired when attackMode is Projectile / LinePiercing.")]
        [SerializeField] private ProjectileType projectileType = ProjectileType.Arrow;

        [Header("Combat")]
        [SerializeField, Min(1f)] private float maxHealth = 100f;
        [SerializeField, Min(0f)] private float attackDamage = 10f;
        [Tooltip("Seconds between attacks (lower is faster).")]
        [SerializeField, Min(0.05f)] private float attackInterval = 2f;
        [Tooltip("Maximum world distance at which the unit can engage an enemy in its lane.")]
        [SerializeField, Min(0f)] private float attackRange = 1.5f;

        // --- Identity ---
        public string ID => id;
        public string DisplayName => displayName;
        public string Description => description;
        public Sprite Icon => icon;
        public GameObject Prefab => prefab;

        // --- Economy ---
        public int Cost => cost;
        public float RechargeTime => rechargeTime;

        // --- Classification ---
        public UnitType UnitType => unitType;
        public UnitAttackMode AttackMode => attackMode;
        public ProjectileType ProjectileType => projectileType;

        // --- Combat ---
        public float MaxHealth => maxHealth;
        public float AttackDamage => attackDamage;
        public float AttackInterval => attackInterval;
        public float AttackRange => attackRange;
    }
}