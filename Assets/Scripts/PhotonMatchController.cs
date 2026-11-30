using Photon.Pun;
using UnityEngine;

public class PhotonMatchController : MonoBehaviourPunCallbacks
{
    [SerializeField] private BoardManager boardManager;
    private IMatchStrategy _strategy = new BilingualTranslationStrategy();
    private GameStateMachine _stateMachine = new GameStateMachine();

    // Llamado por la UI cuando el jugador local intenta soltar una ficha
    public void TryPlayTileLocal(int tileId, bool placeOnLeft, bool useEndA)
    {
        if (!IsMyTurn()) return;

        DominoTile tile = TileDatabase.GetTileById(tileId);
        ICommand cmd = new PlaceTileCommand(boardManager, _strategy, tile, placeOnLeft, useEndA);

        if (cmd.CanExecute(out string feedback))
        {
            GameEventBus.RaiseMoveValidated(new ValidationResult { isValid = true, feedbackMessage = feedback });
            // Enviamos solo los datos mínimos por red a todos los clientes
            photonView.RPC(nameof(RPC_ExecuteMove), RpcTarget.All, tileId, placeOnLeft, useEndA, PhotonNetwork.LocalPlayer.ActorNumber);
        }
        else
        {
            // Feedback educativo local sin gastar tráfico de red
            GameEventBus.RaiseMoveValidated(new ValidationResult { isValid = false, feedbackMessage = feedback });
        }
    }

    [PunRPC]
    private void RPC_ExecuteMove(int tileId, bool placeOnLeft, bool useEndA, int playerActorNumber)
    {
        DominoTile tile = TileDatabase.GetTileById(tileId);
        ICommand cmd = new PlaceTileCommand(boardManager, _strategy, tile, placeOnLeft, useEndA);
        cmd.Execute();

        // Cambiar turno al siguiente jugador
        int nextActor = GetNextActorNumber(playerActorNumber);
        _stateMachine.ChangeState(new PlayerTurnState(nextActor));
    }

    private bool IsMyTurn() => /* Comparar con el actor activo en _stateMachine */ true;
    private int GetNextActorNumber(int current) => /* Obtener el ActorNumber del oponente */ 0;
}