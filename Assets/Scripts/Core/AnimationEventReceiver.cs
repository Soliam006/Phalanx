using System;
using UnityEngine;

namespace SpartaDefense.Core
{
    /// <summary>
    /// Attached to GameObjects with an Animator to receive animation events and route them
    /// to interested components (like MeleeAttackBehaviour or RangedAttackBehaviour) via clean C# events.
    /// This completely decouples Unity animation clips from concrete class implementations.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AnimationEventReceiver : MonoBehaviour
    {
        /// <summary>Triggered when the Animator fires an animation event named 'OnAttackHit'.</summary>
        public event Action OnAttackHit;

        /// <summary>Triggered when the Animator fires an animation event named 'OnShoot'.</summary>
        public event Action OnShoot;

        /// <summary>
        /// Called by Unity's Animation Event system. Must match the event name in the animation clip.
        /// </summary>
        public void ExecuteAttackHit()
        {
            OnAttackHit?.Invoke();
        }

        /// <summary>
        /// Called by Unity's Animation Event system. Must match the event name in the animation clip.
        /// </summary>
        public void ExecuteShoot()
        {
            OnShoot?.Invoke();
        }
    }
}