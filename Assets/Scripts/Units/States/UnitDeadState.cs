using SpartaDefense.Core;

namespace SpartaDefense.Units.States
{
    /// <summary>
    /// Terminal state entered when the unit's health reaches zero. It only plays the death
    /// animation; unregistering, freeing the grid cell and despawning are handled by
    /// <see cref="Unit"/> itself so this state stays free of side effects.
    /// </summary>
    public sealed class UnitDeadState : IState
    {
        private readonly Unit _unit;
        private readonly StateMachine _stateMachine;

        public UnitDeadState(Unit unit, StateMachine stateMachine)
        {
            _unit = unit;
            _stateMachine = stateMachine;
        }

        public void Enter()
        {
            _unit.CurrentTarget = null;
            _unit.PlayDeath();
        }

        public void UpdateState()
        {
        }

        public void Exit()
        {
        }
    }
}
