public interface ICommand
{
    bool CanExecute(out string feedback);
    void Execute();
    void Undo();
}

public class PlaceTileCommand : ICommand
{
    private readonly BoardManager _board;
    private readonly IMatchStrategy _strategy;
    private readonly DominoTile _tile;
    private readonly bool _placeOnLeftEnd;
    private readonly bool _useEndA;

    public PlaceTileCommand(BoardManager board, IMatchStrategy strategy, DominoTile tile, bool placeOnLeftEnd, bool useEndA)
    {
        _board = board;
        _strategy = strategy;
        _tile = tile;
        _placeOnLeftEnd = placeOnLeftEnd;
        _useEndA = useEndA;
    }

    public bool CanExecute(out string feedback)
    {
        if (_board.IsEmpty)
        {
            feedback = "Primera ficha colocada.";
            return true;
        }

        TileEnd targetBoardEnd = _placeOnLeftEnd ? _board.LeftOpenEnd : _board.RightOpenEnd;
        TileEnd chosenTileEnd = _useEndA ? _tile.endA : _tile.endB;

        ValidationResult result = _strategy.ValidateConnection(targetBoardEnd, chosenTileEnd);
        feedback = result.feedbackMessage;
        return result.isValid;
    }

    public void Execute()
    {
        _board.AddTile(_tile, _placeOnLeftEnd, _useEndA);
        GameEventBus.RaiseTilePlayed(_tile, _placeOnLeftEnd);
    }

    public void Undo()
    {
        _board.RemoveLastTile(_placeOnLeftEnd);
    }
}