using SpartaDefense.Core;
using UnityEngine;

namespace SpartaDefense.Enemies.States
{
    /// <summary>
    /// Engagement state. While the current target unit stays alive and in range, the enemy
    /// attacks once every <see cref="Enemy.AttackInterval"/> seconds. If the unit dies,
    /// leaves range or becomes null, the enemy resumes advancing in the Walking state.
    /// </summary>
    public sealed class EnemyAttackState : IState
    {
        private readonly Enemy _enemy;
        private readonly StateMachine _stateMachine;
        private float _nextAttackTime;

        public EnemyAttackState(Enemy enemy, StateMachine stateMachine)
        {
            _enemy = enemy;
            _stateMachine = stateMachine;
        }

        public void Enter()
        {
            _enemy.PlayAttack();

            // Fire the first attack immediately on entering range.
            _nextAttackTime = Time.time;
        }

        public void UpdateState()
        {
            ITargetable target = _enemy.CurrentTarget;

            // Lost the target: resume the advance and reacquire while walking.
            if (target == null || !target.IsAlive || !_enemy.IsInAttackRange(target))
            {
                _stateMachine.ChangeState(_enemy.WalkingState);
                return;
            }

            if (Time.time >= _nextAttackTime)
            {
                _enemy.PerformAttack(target);
                _nextAttackTime = Time.time + _enemy.AttackInterval;
            }
        }

        public void Exit()
        {
        }
    }
}
