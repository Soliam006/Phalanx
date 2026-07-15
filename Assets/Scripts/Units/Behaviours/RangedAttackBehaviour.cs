using SpartaDefense.Core;
using SpartaDefense.Combat;
using UnityEngine;

namespace SpartaDefense.Units.Behaviours
{
    /// <summary>
    /// Composed ranged attack behavior for distance units (e.g., Archer).
    /// Implements <see cref="IAttackBehaviour"/> and supports dual-timing:
    /// - Immediate: Spawns the projectile instantly when the attack action starts.
    /// - Animation-driven: Queues the spawn and fires only when the Animator fires 'OnShoot'.
    /// Spawns projectiles through the pooled <see cref="ProjectilePoolManager"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class RangedAttackBehaviour : MonoBehaviour, IAttackBehaviour
    {
        [Header("Muzzle")]
        [Tooltip("Optional child transform marking the exact spot projectiles spawn from.")]
        [SerializeField] private Transform muzzleTransform;
        [Tooltip("Offset applied to the spawn position if muzzleTransform is not set.")]
        [SerializeField] private Vector3 spawnOffset = new Vector3(0.5f, 0f, 0f);

        [Header("Timing")]
        [Tooltip("If true, projectile is only spawned when receiving the 'OnShoot' event from the AnimationEventReceiver. If false or no receiver is found, spawn is immediate.")]
        [SerializeField] private bool useAnimationEvents = false;

        private Unit _owner;
        private AnimationEventReceiver _eventReceiver;

        private Vector2 SpawnPosition => muzzleTransform != null ? (Vector2)muzzleTransform.position : (Vector2)(transform.position + spawnOffset);

        public void Initialize(Unit owner)
        {
            _owner = owner;

            // Look for the receiver on the same object or on the animator's object (which might be a child).
            _eventReceiver = GetComponentInChildren<AnimationEventReceiver>();

            if (_eventReceiver != null)
            {
                _eventReceiver.OnShoot += HandleAnimationShoot;
            }
        }

        public bool CanAttack(ITargetable target)
        {
            // Ranged units can attack any target in their lane as long as it's within range.
            return _owner != null && _owner.IsInAttackRange(target);
        }

        public void Attack(ITargetable target)
        {
            if (target == null || !target.IsAlive)
            {
                return;
            }

            if (useAnimationEvents && _eventReceiver != null)
            {
                // Just wait for the event; we don't need to queue the target because the projectile
                // always flies straight and hits the first enemy in the lane anyway.
            }
            else
            {
                // Spawn projectile immediately.
                SpawnProjectile();
            }
        }

        private void HandleAnimationShoot()
        {
            if (_owner != null && _owner.IsAlive)
            {
                SpawnProjectile();
            }
        }

        private void SpawnProjectile()
        {
            if (_owner == null || ProjectilePoolManager.Instance == null)
            {
                return;
            }

            ProjectilePoolManager.Instance.SpawnProjectile(
                _owner.Data.ProjectileType,
                SpawnPosition,
                _owner.Lane,
                _owner.Data.AttackDamage
            );
        }

        private void OnDestroy()
        {
            if (_eventReceiver != null)
            {
                _eventReceiver.OnShoot -= HandleAnimationShoot;
            }
        }
    }
}