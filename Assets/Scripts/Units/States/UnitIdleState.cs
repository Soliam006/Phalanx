using SpartaDefense.Core;

namespace SpartaDefense.Units.States
{
    /// <summary>
    /// Resting state. The unit stands and plays its idle animation until a living enemy
    /// appears anywhere ahead in its lane, at which point it hands off to Searching to
    /// evaluate range and pick a concrete target.
    /// </summary>
    public sealed class UnitIdleState : IState
    {
        private readonly Unit _unit;
        private readonly StateMachine _stateMachine;

        public UnitIdleState(Unit unit, StateMachine stateMachine)
        {
            _unit = unit;
            _stateMachine = stateMachine;
        }

        public void Enter()
        {
            _unit.CurrentTarget = null;
            _unit.PlayIdle();
        }

        public void UpdateState()
        {
            // As soon as any enemy exists to the right, switch to searching.
            if (_unit.FindClosestEnemy() != null)
            {
                _stateMachine.ChangeState(_unit.SearchingState);
            }
        }

        public void Exit()
        {
        }
    }
}
