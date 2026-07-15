using SpartaDefense.Core;

namespace SpartaDefense.Units
{
    /// <summary>
    /// Composition seam that decouples a <see cref="Unit"/> from *how* it attacks.
    /// A unit owns exactly one attack behaviour component (melee, projectile, aura...),
    /// injected via GetComponent at setup time. Concrete implementations live in the
    /// Combat system and are added later; the state machine only talks to this interface.
    /// </summary>
    public interface IAttackBehaviour
    {
        /// <summary>Caches the owning unit and its data so the behaviour can read combat stats.</summary>
        void Initialize(Unit owner);

        /// <summary>True when <paramref name="target"/> is valid and within effective range.</summary>
        bool CanAttack(ITargetable target);

        /// <summary>Performs a single attack against the target (melee hit or projectile spawn).</summary>
        void Attack(ITargetable target);
    }
}
