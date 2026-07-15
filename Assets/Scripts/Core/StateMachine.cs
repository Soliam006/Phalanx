namespace SpartaDefense.Core
{
    /// <summary>
    /// Interface for any state in the state machine.
    /// </summary>
    public interface IState
    {
        void Enter();
        void UpdateState();
        void Exit();
    }

    /// <summary>
    /// A generic state machine to manage state transitions and updates.
    /// </summary>
    public sealed class StateMachine
    {
        public IState CurrentState { get; private set; }

        public void Initialize(IState initialState)
        {
            CurrentState = initialState;
            CurrentState?.Enter();
        }

        public void ChangeState(IState newState)
        {
            if (newState == null || newState == CurrentState)
            {
                return;
            }

            CurrentState?.Exit();
            CurrentState = newState;
            CurrentState.Enter();
        }

        public void Update()
        {
            CurrentState?.UpdateState();
        }
    }
}
