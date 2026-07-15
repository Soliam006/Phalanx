using SpartaDefense.Core;
using UnityEngine;

namespace SpartaDefense.Units.Behaviours
{
    /// <summary>
    /// Composed melee attack behavior for close-quarters units (e.g., Swordsman, Squire).
    /// Implements <see cref="IAttackBehaviour"/> and supports dual-timing:
    /// - Immediate: Deals damage instantly when the attack action starts.
    /// - Animation-driven: Queues the damage and applies it only when the Animator fires 'OnAttackHit'.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MeleeAttackBehaviour : MonoBehaviour, IAttackBehaviour
    {
        [Header("Timing")]
        [Tooltip("If true, damage is only applied when receiving the 'OnAttackHit' event from the AnimationEventReceiver. If false or no receiver is found, damage is immediate.")]
        [SerializeField] private bool useAnimationEvents = false;

        private Unit _owner;
        private AnimationEventReceiver _eventReceiver;
        private ITargetable _queuedTarget;

        public void Initialize(Unit owner)
        {
            _owner = owner;

            // Look for the receiver on the same object or on the animator's object (which might be a child).
            _eventReceiver = GetComponentInChildren<AnimationEventReceiver>();

            if (_eventReceiver != null)
            {
                _eventReceiver.OnAttackHit += HandleAnimationHit;
            }
        }

        public bool CanAttack(ITargetable target)
        {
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
                // Queue the target so we apply damage when the animation hit event fires.
                _queuedTarget = target;
            }
            else
            {
                // Deal damage immediately.
                ApplyMeleeDamage(target);
            }
        }

        private void HandleAnimationHit()
        {
            if (_queuedTarget != null && _queuedTarget.IsAlive && CanAttack(_queuedTarget))
            {
                ApplyMeleeDamage(_queuedTarget);
            }
            _queuedTarget = null;
        }

        private void ApplyMeleeDamage(ITargetable target)
        {
            if (_owner != null && target != null)
            {
                target.TakeDamage(_owner.Data.AttackDamage);
            }
        }

        private void OnDestroy()
        {
            if (_eventReceiver != null)
            {
                _eventReceiver.OnAttackHit -= HandleAnimationHit;
            }
        }
    }
}