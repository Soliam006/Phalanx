using System;
using SpartaDefense.Core;
using SpartaDefense.Grid;
using SpartaDefense.Units.States;
using UnityEngine;

namespace SpartaDefense.Units
{
    /// <summary>
    /// Core defending unit placed on the battlefield grid. It is a thin coordinator:
    /// health lives in <see cref="HealthComponent"/>, per-frame behaviour lives in the
    /// state machine, and the actual attack lives in a composed <see cref="IAttackBehaviour"/>.
    /// The unit never moves between cells and always faces right; enemies face left.
    /// It implements <see cref="ITargetable"/> so combat systems target it without casting.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(HealthComponent))]
    public sealed class Unit : MonoBehaviour, ITargetable
    {
        [Header("Composition")]
        [SerializeField] private HealthComponent health;
        [Tooltip("Drives Idle/Attack/Death animations. All animator calls are null-guarded so a missing animator never breaks gameplay.")]
        [SerializeField] private Animator animator;
        [Tooltip("Seconds the unit lingers after dying so its Death animation can play before it despawns.")]
        [SerializeField, Min(0f)] private float deathDespawnDelay = 0.7f;

        // --- Injected data / dependencies (set in Setup) ---
        private UnitData _data;
        private GridManager _grid;
        private int _lane;
        private int _column;

        // --- Runtime composition ---
        private StateMachine _stateMachine;
        private IAttackBehaviour _attack;
        private bool _isDead;

        /// <summary>Raised once when this unit dies, before it is despawned.</summary>
        public event Action<Unit> OnUnitDied;

        // --- Data / placement accessors ---
        public UnitData Data => _data;
        public int Lane => _lane;
        public int Column => _column;
        public Animator Animator => animator;

        /// <summary>Enemy this unit is currently engaging; owned by the state machine.</summary>
        public ITargetable CurrentTarget { get; set; }

        /// <summary>Composed attack module. Null until the Combat system adds one to the prefab.</summary>
        public IAttackBehaviour AttackBehaviour => _attack;

        /// <summary>State machine driving this unit's behaviour.</summary>
        public StateMachine StateMachine => _stateMachine;

        /// <summary>Seconds between attacks, sourced from the unit data.</summary>
        public float AttackInterval => _data != null ? _data.AttackInterval : 1f;

        // --- Cached state instances (avoids per-transition allocations) ---
        public UnitIdleState IdleState { get; private set; }
        public UnitSearchingState SearchingState { get; private set; }
        public UnitAttackState AttackState { get; private set; }
        public UnitDeadState DeadState { get; private set; }

        // --- ITargetable ---
        public bool IsAlive => health != null && health.IsAlive;
        public Vector2 Position => transform.position;
        public void TakeDamage(float amount) => health.TakeDamage(amount);

        private void Reset()
        {
            // Convenience wiring when the component is added in the editor.
            health = GetComponent<HealthComponent>();
            animator = GetComponent<Animator>();
        }

        private void Awake()
        {
            if (health == null)
            {
                health = GetComponent<HealthComponent>();
            }

            // Safety net: resolve the animator automatically if it was not wired in the prefab.
            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>();
            }
        }

        /// <summary>
        /// Configures the unit from its data and grid placement. Called by the placement
        /// system right after instantiation. Builds health, resolves the attack behaviour,
        /// registers with the lane registry and boots the state machine into Idle.
        /// </summary>
        public void Setup(UnitData data, GridManager grid, int lane, int column)
        {
            _data = data;
            _grid = grid;
            _lane = lane;
            _column = column;

            // Units always face right; force a positive X scale defensively.
            Vector3 scale = transform.localScale;
            scale.x = Mathf.Abs(scale.x);
            transform.localScale = scale;

            // Health is data-driven.
            health.Initialize(_data.MaxHealth);
            health.OnDeath += HandleDeath;

            // Attack behaviour is composed on the prefab (may be absent until Combat exists).
            _attack = GetComponent<IAttackBehaviour>();
            _attack?.Initialize(this);

            // Enter the lane registry so enemies and other units can target us.
            LaneRegistry.RegisterUnit(_lane, this);

            // Build states once and start idle.
            _stateMachine = new StateMachine();
            IdleState = new UnitIdleState(this, _stateMachine);
            SearchingState = new UnitSearchingState(this, _stateMachine);
            AttackState = new UnitAttackState(this, _stateMachine);
            DeadState = new UnitDeadState(this, _stateMachine);
            _stateMachine.Initialize(IdleState);
        }

        private void Update()
        {
            _stateMachine?.Update();
        }

        /// <summary>Closest living enemy in this lane at or to the right of the unit (may be null / out of range).</summary>
        public ITargetable FindClosestEnemy()
        {
            return LaneRegistry.GetClosestEnemyToRight(_lane, transform.position.x);
        }

        /// <summary>True when the target is alive and inside this unit's attack range.</summary>
        public bool IsInAttackRange(ITargetable target)
        {
            if (target == null || !target.IsAlive || _data == null)
            {
                return false;
            }

            float distance = Mathf.Abs(target.Position.x - transform.position.x);
            return distance <= _data.AttackRange;
        }

        /// <summary>Plays one attack: triggers the animation and, if present, deals the attack via the behaviour.</summary>
        public void PerformAttack(ITargetable target)
        {
            PlayAttack();
            _attack?.Attack(target);
        }

        // --- Animator helpers (all null-guarded; animations arrive in a later system) ---
        public void PlayIdle() => TriggerAnimation("Idle");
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

            LaneRegistry.UnregisterUnit(_lane, this);
            _grid?.RemoveSpartan(_lane, _column);

            OnUnitDied?.Invoke(this);

            // Stop interacting with the world while the Death animation plays.
            Collider2D deathCollider = GetComponent<Collider2D>();
            if (deathCollider != null)
            {
                deathCollider.enabled = false;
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

            // Safety net if the unit is destroyed without a death event (e.g. level teardown).
            if (!_isDead)
            {
                LaneRegistry.UnregisterUnit(_lane, this);
            }
        }
    }
}
