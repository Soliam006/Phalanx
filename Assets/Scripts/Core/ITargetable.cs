using UnityEngine;

namespace SpartaDefense.Core
{
    /// <summary>
    /// Anything that can be located, targeted and damaged inside a lane
    /// (both defending units and invading enemies implement this).
    /// Combat systems query this interface instead of concrete MonoBehaviour
    /// types, which keeps targeting logic decoupled and free of casting.
    /// </summary>
    public interface ITargetable
    {
        /// <summary>True while the target is still a valid combat participant.</summary>
        bool IsAlive { get; }

        /// <summary>World-space position, used for lane distance and direction checks.</summary>
        Vector2 Position { get; }

        /// <summary>Applies incoming damage to the target.</summary>
        void TakeDamage(float amount);
    }
}