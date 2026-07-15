using System;
using ScriptableObjects;
using SpartaDefense.Core;
using SpartaDefense.Coins;
using SpartaDefense.Enemies.States;
using UnityEngine;

namespace SpartaDefense.Enemies
{
    /// <summary>
    /// Invading enemy that spawns on the right edge and advances left along a single lane.
    /// Like <see cref="Units.Unit"/> it is a thin coordinator: health lives in
    /// <see cref="HealthComponent"/> and per-frame behaviour lives in the state machine.
    /// Movement is owned by the Walking state, not by <see cref="Update"/>. Enemies always
    /// face left (the opposite of units) and never change lane. It implements
    /// <see cref="ITargetable"/> so units and combat systems target it without casting.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(HealthComponent))]
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class Enemy : MonoBehaviour, ITargetable
    {
        [Header("Composition")]
        [SerializeField] private HealthComponent health;
        [SerializeField] private Rigidbody2D body;
        [Tooltip("Optional. Animations are a later system, so all animator calls are guarded.")]
        [SerializeField] private Animator animator;
        [Tooltip("Trigger collider so melee/projectiles can detect this enemy later.")]
        [SerializeField] private Collider2D hitbox;

        [Header("Tuning")]
        [Tooltip("World X position considered 'reached the player base'. Sits just left of column 0.")]
        [SerializeField] private float baseXThreshold = -6.5f;
        [Tooltip("Seconds the enemy lingers after dying so its Death animation can play before it despawns.")]
        [SerializeField, Min(0f)] private float deathDespawnDelay = 0.7f;

        // --- Injected data / dependencies (set in Setup) ---
        private EnemyData _data;
        private int _lane;

        // --- Runtime composition ---
        private StateMachine _stateMachine;
        private ITargetable _currentTarget;
        private bool _isDead;

        /// <summary>Raised once when this enemy dies, before it is despawned. Coins/Wave systems subscribe later.</summary>
        public event Action<Enemy> OnEnemyDied;

        /// <summary>Raised once when this enemy reaches the player base (passes the leftmost point). A later GameManager uses it for the lose condition.</summary>
        public event Action<Enemy> OnReachedBase;

        // --- Data / placement accessors ---
        public EnemyData Data => _data;
        public int Lane => _lane;
        public Animator Animator => animator;

        /// <summary>Movement speed in world units per second, sourced from the enemy data.</summary>
        public float Speed => _data != null ? _data.Speed : 0f;

        /// <summary>Seconds between attacks, sourced from the enemy data.</summary>
        public float AttackInterval => _data != null ? _data.AttackSpeed : 1f;

        /// <summary>Contact range at which the enemy stops to attack the unit in front.</summary>
        public float AttackRange => _data != null ? _data.AttackRange : 0.7f;

        /// <summary>Damage dealt to the targeted unit per attack.</summary>
        public float AttackDamage => _data != null ? _data.AttackDamage : 0f;

        /// <summary>Unit this enemy is currently attacking; owned by the state machine.</summary>
        public ITargetable CurrentTarget
        {
            get => _currentTarget;
            set => _currentTarget = value;
        }

        /// <summary>State machine driving this enemy's behaviour.</summary>
        public StateMachine StateMachine => _stateMachine;

        // --- Cached state instances (avoids per-transition allocations) ---
        public EnemyWalkingState WalkingState { get; private set; }
        public EnemyAttackState AttackState { get; private set; }
        public EnemyDeadState DeadState { get; private set; }

        // --- ITargetable ---
        public bool IsAlive => health != null && health.IsAlive;
        public Vector2 Position => transform.position;
        public void TakeDamage(float amount) => health.TakeDamage(amount);

        private void Reset()
        {
            // Convenience wiring when the component is added in the editor.
            health = GetComponent<HealthComponent>();
            body = GetComponent<Rigidbody2D>();
            animator = GetComponent<Animator>();
            hitbox = GetComponent<Collider2D>();
        }

        private void Awake()
        {
            if (health == null)
            {
                health = GetComponent<HealthComponent>();
            }

            if (body == null)
            {
                body = GetComponent<Rigidbody2D>();
            }

            // Safety net: resolve the animator automatically if it was not wired in the prefab.
            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>();
            }
        }

        /// <summary>
        /// Configures the enemy from its data and lane. Called by the spawner right after
        /// instantiation. Builds health, faces left, registers with the lane registry,
        /// configures the Rigidbody2D and boots the state machine into Walking.
        /// </summary>
        public void Setup(EnemyData data, int lane)
        {
            _data = data;
            _lane = lane;

            // Health is data-driven.
            health.Initialize(_data.MaxHealth);
            health.OnDeath += HandleDeath;

            // Kinematic movement: we drive position directly and want no gravity or spin.
            if (body != null)
            {
                body.bodyType = RigidbodyType2D.Kinematic;
                body.gravityScale = 0f;
                body.constraints = RigidbodyConstraints2D.FreezeRotation;
            }

            // Enter the lane registry so units can target us.
            LaneRegistry.RegisterEnemy(_lane, this);

            // Build states once and start walking.
            _stateMachine = new StateMachine();
            WalkingState = new EnemyWalkingState(this, _stateMachine);
            AttackState = new EnemyAttackState(this, _stateMachine);
            DeadState = new EnemyDeadState(this, _stateMachine);
            _stateMachine.Initialize(WalkingState);
        }

        private void Update()
        {
            _stateMachine?.Update();
        }

        /// <summary>Moves the enemy left by <see cref="Speed"/> scaled by <paramref name="deltaTime"/>. Called by the Walking state.</summary>
        public void MoveLeft(float deltaTime)
        {
            transform.position += Vector3.left * (Speed * deltaTime);
        }

        /// <summary>Closest living unit in this lane at or to the left of the enemy (may be null / out of range).</summary>
        public ITargetable FindTargetUnit()
        {
            return LaneRegistry.GetClosestUnitToLeft(_lane, transform.position.x);
        }

        /// <summary>True when the target is alive and inside this enemy's attack range.</summary>
        public bool IsInAttackRange(ITargetable target)
        {
            if (target == null || !target.IsAlive)
            {
                return false;
            }

            float distance = Mathf.Abs(target.Position.x - transform.position.x);
            return distance <= AttackRange;
        }

        /// <summary>Plays one attack: triggers the animation and damages the target unit.</summary>
        public void PerformAttack(ITargetable target)
        {
            PlayAttack();

            if (target != null && target.IsAlive)
            {
                target.TakeDamage(AttackDamage);
            }
        }

        /// <summary>True once the enemy has advanced past the player base threshold.</summary>
        public bool HasReachedBase()
        {
            return transform.position.x <= baseXThreshold;
        }

        /// <summary>
        /// Raised by the Walking state when the base is reached: notifies subscribers and
        /// despawns. Keeping the destroy here (not in the state) mirrors how death is handled.
        /// </summary>
        public void NotifyReachedBase()
        {
            if (_isDead)
            {
                return;
            }

            OnReachedBase?.Invoke(this);

            LaneRegistry.UnregisterEnemy(_lane, this);
            _isDead = true;

            Destroy(gameObject);
        }

        // --- Animator helpers (all null-guarded; animations arrive in a later system) ---
        public void PlayWalk() => TriggerAnimation("Walk");
        public void PlayAttack() => TriggerAnimation("Attack");
        public void PlayDeath() => TriggerAnimation("Death");

        private void TriggerAnimation(string trigger)
        {
            if (animator != null)
            {
                animator.SetTrigger(trigger);
            }
        }

        /// <summary>Handles the health component reporting death: transitions to Dead and despawns.</summary>
        private void HandleDeath()
        {
            if (_isDead)
            {
                return;
            }

            _isDead = true;

            _stateMachine?.ChangeState(DeadState);

            LaneRegistry.UnregisterEnemy(_lane, this);

            // Coin spawning is a later system that subscribes to this event.
            OnEnemyDied?.Invoke(this);

            // Spawn the coin reward when the enemy dies
            if (CoinPoolManager.Instance != null && _data != null)
            {
                CoinPoolManager.Instance.SpawnCoin(_data.RewardType, transform.position);
            }

            // Stop moving and colliding while the Death animation plays.
            if (body != null)
            {
                body.linearVelocity = Vector2.zero;
            }
            if (hitbox != null)
            {
                hitbox.enabled = false;
            }

            // Let the Death animation play, then despawn (pooling is optional later).
            Destroy(gameObject, deathDespawnDelay);
        }

        private void OnDestroy()
        {
            if (health != null)
            {
                health.OnDeath -= HandleDeath;
            }

            // Safety net if the enemy is destroyed without a death/base event (e.g. level teardown).
            if (!_isDead)
            {
                LaneRegistry.UnregisterEnemy(_lane, this);
            }
        }
    }
}
