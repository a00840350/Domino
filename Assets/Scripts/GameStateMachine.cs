public interface IGameState
{
    void Enter();
    void Exit();
}

public class GameStateMachine
{
    private IGameState _currentState;

    public void ChangeState(IGameState newState)
    {
        _currentState?.Exit();
        _currentState = newState;
        _currentState?.Enter();
    }
}

public class PlayerTurnState : IGameState
{
    private readonly int _activeActorNumber;
    public PlayerTurnState(int actorNumber) => _activeActorNumber = actorNumber;

    public void Enter()
    {
        GameEventBus.RaiseTurnChanged(_activeActorNumber);
    }

    public void Exit() { }
}

public class GameOverState : IGameState
{
    private readonly int _winnerId;
    private readonly string _reason;

    public GameOverState(int winnerId, string reason)
    {
        _winnerId = winnerId;
        _reason = reason;
    }

    public void Enter()
    {
        GameEventBus.RaiseGameEnded(_winnerId, _reason);
    }

    public void Exit() { }
}