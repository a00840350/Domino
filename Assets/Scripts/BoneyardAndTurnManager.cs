using System.Collections.Generic;
using System.Linq;
using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

public class BoneyardAndTurnManager : MonoBehaviourPunCallbacks, IOnEventCallback
{
    private const byte DEAL_HAND_EVENT = 1;

    [SerializeField] private BoardManager boardManager;
    private IMatchStrategy _strategy = new BilingualTranslationStrategy();

    // Solo el MasterClient conoce el orden real del pozo y el conteo de manos
    private Stack<int> _boneyard = new Stack<int>();
    private Dictionary<int, int> _playerHandCounts = new Dictionary<int, int>();

    // Cada cliente almacena únicamente SU propia mano
    private List<int> _localHand = new List<int>();
    private int _currentTurnActor;

    public IReadOnlyList<int> LocalHand => _localHand;

    #region Inicio y Reparto (Autoritativo en MasterClient)

    public void StartNewMatch()
    {
        if (!PhotonNetwork.IsMasterClient) return;

        boardManager.ResetBoard();
        List<int> deck = TileDatabase.GetAllTileIds();
        Shuffle(deck);

        _boneyard = new Stack<int>(deck);
        _playerHandCounts.Clear();

        Player[] players = PhotonNetwork.PlayerList;
        foreach (Player p in players)
        {
            int[] hand = new int[7];
            for (int i = 0; i < 7; i++)
            {
                hand[i] = _boneyard.Pop();
            }

            _playerHandCounts[p.ActorNumber] = 7;

            // Enviar mano PRIVADA únicamente al jugador destino
            RaiseEventOptions options = new RaiseEventOptions { TargetActors = new[] { p.ActorNumber } };
            PhotonNetwork.RaiseEvent(DEAL_HAND_EVENT, hand, options, SendOptions.SendReliable);
        }

        int firstActor = players[0].ActorNumber;
        photonView.RPC(nameof(RPC_SyncMatchStart), RpcTarget.All, firstActor, _boneyard.Count);
    }

    public void OnEvent(EventData photonEvent)
    {
        if (photonEvent.Code == DEAL_HAND_EVENT)
        {
            int[] receivedHand = (int[])photonEvent.CustomData;
            _localHand = new List<int>(receivedHand);
            // Notificar a la UI local para instanciar las fichas del jugador
        }
    }

    [PunRPC]
    private void RPC_SyncMatchStart(int startingActor, int boneyardCount)
    {
        boardManager.ResetBoard();
        _currentTurnActor = startingActor;
        GameEventBus.RaiseBoneyardChanged(boneyardCount);
        GameEventBus.RaiseTurnChanged(_currentTurnActor);
    }

    #endregion

    #region Robo del Pozo y Paso de Turno

    public void RequestDrawFromBoneyard()
    {
        if (PhotonNetwork.LocalPlayer.ActorNumber != _currentTurnActor) return;
        photonView.RPC(nameof(RPC_RequestDrawMaster), RpcTarget.MasterClient, PhotonNetwork.LocalPlayer.ActorNumber);
    }

    [PunRPC]
    private void RPC_RequestDrawMaster(int requestingActor)
    {
        if (!PhotonNetwork.IsMasterClient) return;

        if (_boneyard.Count > 0)
        {
            int drawnTileId = _boneyard.Pop();
            _playerHandCounts[requestingActor]++;

            // Enviar la ficha robada SOLO al jugador que robó
            Player target = PhotonNetwork.CurrentRoom.GetPlayer(requestingActor);
            photonView.RPC(nameof(RPC_ReceiveDrawnTile), target, drawnTileId);

            // Actualizar contador público del pozo para ambos jugadores
            photonView.RPC(nameof(RPC_UpdateBoneyardCount), RpcTarget.All, _boneyard.Count, requestingActor, _playerHandCounts[requestingActor]);
        }
        else
        {
            // Pozo vacío: el jugador pasa turno y verificamos si la partida se trancó
            AdvanceTurnAndCheckLock(requestingActor);
        }
    }

    [PunRPC]
    private void RPC_ReceiveDrawnTile(int tileId)
    {
        _localHand.Add(tileId);
        // La UI actualiza la mano y comprueba si la nueva ficha ya es jugable
    }

    [PunRPC]
    private void RPC_UpdateBoneyardCount(int remainingBoneyard, int actorWhoDrew, int newHandCount)
    {
        _playerHandCounts[actorWhoDrew] = newHandCount;
        GameEventBus.RaiseBoneyardChanged(remainingBoneyard);
    }

    #endregion

    #region Validación de Fin de Partida y Juego Trancado

    public bool HasAnyValidMove(List<int> handIds)
    {
        if (boardManager.IsEmpty) return handIds.Count > 0;

        foreach (int id in handIds)
        {
            DominoTile tile = TileDatabase.GetTileById(id);
            if (_strategy.ValidateConnection(boardManager.LeftOpenEnd, tile.endA).isValid ||
                _strategy.ValidateConnection(boardManager.LeftOpenEnd, tile.endB).isValid ||
                _strategy.ValidateConnection(boardManager.RightOpenEnd, tile.endA).isValid ||
                _strategy.ValidateConnection(boardManager.RightOpenEnd, tile.endB).isValid)
            {
                return true;
            }
        }
        return false;
    }

    private void AdvanceTurnAndCheckLock(int currentActor)
    {
        Player[] players = PhotonNetwork.PlayerList;
        int nextActor = players.First(p => p.ActorNumber != currentActor).ActorNumber;

        // Pedir a ambos clientes que reporten si tienen jugadas posibles cuando el pozo está en 0
        photonView.RPC(nameof(RPC_EvaluateBoardLock), RpcTarget.All, nextActor);
    }

    [PunRPC]
    private void RPC_EvaluateBoardLock(int nextActor)
    {
        bool canLocalPlay = HasAnyValidMove(_localHand);
        int localPoints = CalculateHandPenaltyPoints(_localHand);

        // Cada jugador envía su estado booleano (sin revelar sus fichas) al MasterClient
        photonView.RPC(nameof(RPC_ReportLockStatus), RpcTarget.MasterClient,
            PhotonNetwork.LocalPlayer.ActorNumber, canLocalPlay, localPoints, nextActor);
    }

    private Dictionary<int, (bool canPlay, int points)> _lockReports = new Dictionary<int, (bool, int)>();

    [PunRPC]
    private void RPC_ReportLockStatus(int actorNumber, bool canPlay, int points, int nextActor)
    {
        if (!PhotonNetwork.IsMasterClient) return;

        _lockReports[actorNumber] = (canPlay, points);

        if (_lockReports.Count < PhotonNetwork.PlayerList.Length) return;

        bool anyoneCanPlay = _lockReports.Values.Any(r => r.canPlay);

        if (!anyoneCanPlay)
        {
            // JUEGO TRANCADO: Gana quien tenga menos puntos de penalización en mano
            var winner = _lockReports.OrderBy(kv => kv.Value.points).First();
            photonView.RPC(nameof(RPC_EndMatch), RpcTarget.All, winner.Key,
                $"Juego trancado. Ganador con menor penalización ({winner.Value.points} pts).");
        }
        else
        {
            photonView.RPC(nameof(RPC_SetTurn), RpcTarget.All, nextActor);
        }

        _lockReports.Clear();
    }

    [PunRPC]
    private void RPC_SetTurn(int nextActor)
    {
        _currentTurnActor = nextActor;
        GameEventBus.RaiseTurnChanged(nextActor);
    }

    [PunRPC]
    private void RPC_EndMatch(int winnerActor, string reason)
    {
        GameEventBus.RaiseGameEnded(winnerActor, reason);
    }

    private int CalculateHandPenaltyPoints(List<int> handIds)
    {
        int total = 0;
        foreach (int id in handIds)
        {
            DominoTile t = TileDatabase.GetTileById(id);
            // Cada ficha vale 1 punto; comodines valen 3 puntos de penalización
            total += (t.endA.conceptId == 0 || t.endB.conceptId == 0) ? 3 : 1;
        }
        return total;
    }

    private void Shuffle<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int rnd = Random.Range(0, i + 1);
            (list[i], list[rnd]) = (list[rnd], list[i]);
        }
    }
}
    #endregion