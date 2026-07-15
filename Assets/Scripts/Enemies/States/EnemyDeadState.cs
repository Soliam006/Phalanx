using SpartaDefense.Core;

namespace SpartaDefense.Enemies.States
{
    /// <summary>
    /// Terminal state entered when the enemy's health reaches zero. It only plays the death
    /// animation; unregistering, raising the death event and despawning are handled by
    /// <see cref="Enemy"/> itself so this state stays free of side effects.
    /// </summary>
    public sealed class EnemyDeadState : IState
    {
        private readonly Enemy _enemy;
        private readonly StateMachine _stateMachine;

        public EnemyDeadState(Enemy enemy, StateMachine stateMachine)
        {
            _enemy = enemy;
            _stateMachine = stateMachine;
        }

        public void Enter()
        {
            _enemy.CurrentTarget = null;
            _enemy.PlayDeath();
        }

        public void UpdateState()
        {
        }

        public void Exit()
        {
        }
    }
}
