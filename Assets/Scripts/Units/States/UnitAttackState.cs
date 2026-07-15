using SpartaDefense.Core;
using UnityEngine;

namespace SpartaDefense.Units.States
{
    /// <summary>
    /// Engagement state. While the current target stays alive and in range, the unit
    /// attacks once every <see cref="Unit.AttackInterval"/> seconds. If the target dies,
    /// leaves range or becomes null, control returns to Searching to reacquire.
    /// The concrete attack behaviour may be null (Combat system not built yet), so the
    /// unit still plays the attack animation without dealing damage in that case.
    /// </summary>
    public sealed class UnitAttackState : IState
    {
        private readonly Unit _unit;
        private readonly StateMachine _stateMachine;
        private float _nextAttackTime;

        public UnitAttackState(Unit unit, StateMachine stateMachine)
        {
            _unit = unit;
            _stateMachine = stateMachine;
        }

        public void Enter()
        {
            // Fire the first attack immediately on entering range.
            _nextAttackTime = Time.time;
        }

        public void UpdateState()
        {
            ITargetable target = _unit.CurrentTarget;

            // Lost the target: reacquire in the Searching state.
            if (target == null || !target.IsAlive || !_unit.IsInAttackRange(target))
            {
                _stateMachine.ChangeState(_unit.SearchingState);
                return;
            }

            if (Time.time >= _nextAttackTime)
            {
                // PerformAttack plays the animation and delegates damage to the behaviour (if any).
                _unit.PerformAttack(target);
                _nextAttackTime = Time.time + _unit.AttackInterval;
            }
        }

        public void Exit()
        {
        }
    }
}
