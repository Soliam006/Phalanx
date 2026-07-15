using SpartaDefense.Core;

namespace SpartaDefense.Units.States
{
    /// <summary>
    /// Transient targeting state. Picks the closest enemy ahead and decides whether to
    /// engage (in range) or fall back to idle (no enemy left). This keeps range logic out
    /// of both Idle and Attack, so each state stays single-purpose.
    /// </summary>
    public sealed class UnitSearchingState : IState
    {
        private readonly Unit _unit;
        private readonly StateMachine _stateMachine;

        public UnitSearchingState(Unit unit, StateMachine stateMachine)
        {
            _unit = unit;
            _stateMachine = stateMachine;
        }

        public void Enter()
        {
            _unit.PlayIdle();
        }

        public void UpdateState()
        {
            ITargetable target = _unit.FindClosestEnemy();

            if (target == null)
            {
                // Lane cleared; go back to resting.
                _stateMachine.ChangeState(_unit.IdleState);
                return;
            }

            if (_unit.IsInAttackRange(target))
            {
                // Enemy is close enough to hit; commit and start attacking.
                _unit.CurrentTarget = target;
                _stateMachine.ChangeState(_unit.AttackState);
            }

            // Otherwise stay searching; the enemy is advancing and will enter range soon.
        }

        public void Exit()
        {
        }
    }
}
