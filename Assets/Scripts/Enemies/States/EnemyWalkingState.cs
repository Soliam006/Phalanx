using SpartaDefense.Core;
using UnityEngine;

namespace SpartaDefense.Enemies.States
{
    /// <summary>
    /// Default advancing state. The enemy walks left each frame. If it reaches the player
    /// base it notifies the enemy (which raises the event and despawns). Otherwise it looks
    /// for the closest unit in front; when one is within attack range it switches to Attack,
    /// keeping range and movement logic isolated from the Attack state.
    /// </summary>
    public sealed class EnemyWalkingState : IState
    {
        private readonly Enemy _enemy;
        private readonly StateMachine _stateMachine;

        public EnemyWalkingState(Enemy enemy, StateMachine stateMachine)
        {
            _enemy = enemy;
            _stateMachine = stateMachine;
        }

        public void Enter()
        {
            _enemy.CurrentTarget = null;
            _enemy.PlayWalk();
        }

        public void UpdateState()
        {
            // Reached the player base: hand off to the enemy to notify and despawn.
            if (_enemy.HasReachedBase())
            {
                _enemy.NotifyReachedBase();
                return;
            }

            // Look for the soldier directly in front of us.
            ITargetable target = _enemy.FindTargetUnit();

            if (target != null && _enemy.IsInAttackRange(target))
            {
                // Unit is close enough to hit; commit and start attacking.
                _enemy.CurrentTarget = target;
                _stateMachine.ChangeState(_enemy.AttackState);
                return;
            }

            // Nothing to hit yet: keep advancing left.
            _enemy.MoveLeft(Time.deltaTime);
        }

        public void Exit()
        {
        }
    }
}
