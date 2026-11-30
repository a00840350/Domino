using Photon.Pun;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameUIManager : MonoBehaviour
{
    [Header("Referencias de Lógica")]
    [SerializeField] private PhotonMatchController matchController;
    [SerializeField] private BoneyardAndTurnManager turnManager;

    [Header("Prefabs y Contenedores")]
    [SerializeField] private DominoTileUI tilePrefab;
    [SerializeField] private Transform playerHandContainer;
    [SerializeField] private Transform boardChainContainer;

    [Header("HUD y Controles")]
    [SerializeField] private TMP_Text turnIndicatorText;
    [SerializeField] private TMP_Text boneyardCountText;
    [SerializeField] private TMP_Text feedbackBannerText;
    [SerializeField] private Button drawButton;
    [SerializeField] private Toggle placeOnLeftToggle; // Marcado = Izquierda, Desmarcado = Derecha

    [Header("Pantalla Fin de Partida")]
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private TMP_Text resultTitleText;
    [SerializeField] private TMP_Text resultReasonText;
    [SerializeField] private Button backToLobbyButton;

    private void OnEnable()
    {
        GameEventBus.OnTurnChanged += HandleTurnChanged;
        GameEventBus.OnTilePlayed += HandleTilePlayed;
        GameEventBus.OnMoveValidated += HandleMoveValidated;
        GameEventBus.OnBoneyardCountChanged += HandleBoneyardChanged;
        GameEventBus.OnGameEnded += HandleGameEnded;
    }

    private void OnDisable()
    {
        GameEventBus.OnTurnChanged -= HandleTurnChanged;
        GameEventBus.OnTilePlayed -= HandleTilePlayed;
        GameEventBus.OnMoveValidated -= HandleMoveValidated;
        GameEventBus.OnBoneyardCountChanged -= HandleBoneyardChanged;
        GameEventBus.OnGameEnded -= HandleGameEnded;
    }

    private void Start()
    {
        gameOverPanel.SetActive(false);
        drawButton.onClick.AddListener(() => turnManager.RequestDrawFromBoneyard());
        backToLobbyButton.onClick.AddListener(() =>
        {
            PhotonNetwork.LeaveRoom();
            SceneManager.LoadScene("LobbyScene");
        });

        // El MasterClient inicia el reparto en cuanto carga la escena
        if (PhotonNetwork.IsMasterClient)
        {
            turnManager.StartNewMatch();
        }
    }

    public void RefreshLocalHandUI()
    {
        foreach (Transform child in playerHandContainer) Destroy(child.gameObject);

        foreach (int tileId in turnManager.LocalHand)
        {
            DominoTile data = TileDatabase.GetTileById(tileId);
            DominoTileUI ui = Instantiate(tilePrefab, playerHandContainer);
            ui.Setup(data, true, OnPlayerClickedTileEnd);
        }
    }

    private void OnPlayerClickedTileEnd(int tileId, bool useEndA)
    {
        bool placeOnLeft = placeOnLeftToggle != null && placeOnLeftToggle.isOn;
        matchController.TryPlayTileLocal(tileId, placeOnLeft, useEndA);
    }

    private void HandleTurnChanged(int activeActor)
    {
        bool isMyTurn = PhotonNetwork.LocalPlayer.ActorNumber == activeActor;
        turnIndicatorText.text = isMyTurn ? "TU TURNO" : "TURNO DEL RIVAL";
        drawButton.interactable = isMyTurn;
        RefreshLocalHandUI();
    }

    private void HandleTilePlayed(DominoTile tile, bool atLeft)
    {
        DominoTileUI boardTile = Instantiate(tilePrefab, boardChainContainer);
        boardTile.Setup(tile, false); // No interactuable en el tablero
        if (atLeft) boardTile.transform.SetAsFirstSibling();
    }

    private void HandleMoveValidated(ValidationResult result)
    {
        feedbackBannerText.text = result.feedbackMessage;
        feedbackBannerText.color = result.isValid ? Color.green : new Color(1f, 0.4f, 0.4f);
    }

    private void HandleBoneyardChanged(int count)
    {
        boneyardCountText.text = $"Pozo: {count}";
    }

    private void HandleGameEnded(int winnerActor, string reason)
    {
        gameOverPanel.SetActive(true);
        bool iWon = PhotonNetwork.LocalPlayer.ActorNumber == winnerActor;
        resultTitleText.text = iWon ? "¡VICTORIA!" : "FIN DE LA PARTIDA";
        resultReasonText.text = reason;
    }
}