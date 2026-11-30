using System;

public static class GameEventBus
{
    public static event Action<int> OnTurnChanged; // actorNumber
    public static event Action<DominoTile, bool> OnTilePlayed; // tile, placeAtLeft
    public static event Action<ValidationResult> OnMoveValidated;
    public static event Action<int> OnBoneyardCountChanged;
    public static event Action<int, string> OnGameEnded; // winnerActorNumber, reason

    public static void RaiseTurnChanged(int actorNumber) => OnTurnChanged?.Invoke(actorNumber);
    public static void RaiseTilePlayed(DominoTile tile, bool atLeft) => OnTilePlayed?.Invoke(tile, atLeft);
    public static void RaiseMoveValidated(ValidationResult res) => OnMoveValidated?.Invoke(res);
    public static void RaiseBoneyardChanged(int count) => OnBoneyardCountChanged?.Invoke(count);
    public static void RaiseGameEnded(int winnerId, string reason) => OnGameEnded?.Invoke(winnerId, reason);
}