using SpartaDefense.Core;
using UnityEngine;

namespace ScriptableObjects
{
        [CreateAssetMenu(fileName = "EnemyData", menuName = "Sparta Defense/Enemy Data")]
        public sealed class EnemyData : ScriptableObject
        {
            [SerializeField] private string displayName;
            [SerializeField] private string id;
            [SerializeField] private GameObject prefab;
            [SerializeField, Min(1f)] private float maxHealth;
            [SerializeField, Min(0f)] private float speed;
            [SerializeField, Min(0f)] private float attackDamage;
            [SerializeField, Min(0.1f)] private float attackSpeed;
            [Tooltip("Contact range: how close an enemy must be to a unit in front before it stops and attacks.")]
            [SerializeField, Min(0f)] private float attackRange = 0.7f;
            [SerializeField] private CoinType rewardType = CoinType.Bronze;
            [SerializeField] private bool isBoss;
            [SerializeField, Range(0f, 1f)] private float moralePenaltyOnBossDeath;

            public string DisplayName => displayName;
            public string ID => id;
            public GameObject Prefab => prefab;
            public float MaxHealth => maxHealth;
            public float Speed => speed;
            public float AttackDamage => attackDamage;
            public float AttackSpeed => attackSpeed;
            public float AttackRange => attackRange;
            public CoinType RewardType => rewardType;
            public bool IsBoss => isBoss;
            public float MoralePenaltyOnBossDeath => moralePenaltyOnBossDeath;
        } 
}