using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Photon.Pun;
using Photon.Realtime;

public class MenuUIController : MonoBehaviourPunCallbacks
{
    [Header("Escena del juego")]
    [SerializeField] private string gameSceneName = "GameScene";

    [Header("Paneles")]
    [SerializeField] private GameObject mainPanel;
    [SerializeField] private GameObject lobbyPanel;
    [SerializeField] private GameObject instructionsPanel;

    [Header("Main Menu UI")]
    [SerializeField] private TMP_InputField playerNameInput;
    [SerializeField] private TMP_InputField roomNameInput;
    [SerializeField] private TMP_InputField roomKeyInput;
    [SerializeField] private Button createRoomBtn;
    [SerializeField] private Button joinRoomBtn;

    [Header("Lobby UI")]
    [SerializeField] private TextMeshProUGUI roomTitleText;
    [SerializeField] private TextMeshProUGUI roomKeyText;
    [SerializeField] private TextMeshProUGUI playerListText;
    [SerializeField] private Button startGameBtn;

    private void Start()
    {
        ShowOnlyPanel(mainPanel);
        SetMenuButtonsInteractable(PhotonNetwork.IsConnectedAndReady);

        if (NetworkManager.Instance != null)
        {
            NetworkManager.Instance.OnRoomError += HandleRoomError;
        }
    }

    private void OnDestroy()
    {
        if (NetworkManager.Instance != null)
        {
            NetworkManager.Instance.OnRoomError -= HandleRoomError;
        }
    }

    // --- Botones del Menú Principal ---

    public void OnClickCreateRoom()
    {
        string roomName = roomNameInput.text.Trim();
        if (string.IsNullOrEmpty(roomName)) return;

        AssignPlayerNickname();
        SetMenuButtonsInteractable(false);
        NetworkManager.Instance.CreateRoom(roomName);
    }

    public void OnClickJoinRoom()
    {
        string roomName = roomNameInput.text.Trim();
        string roomKey = roomKeyInput.text.Trim();

        if (string.IsNullOrEmpty(roomName) || roomKey.Length != 5) return;

        AssignPlayerNickname();
        SetMenuButtonsInteractable(false);
        NetworkManager.Instance.JoinRoom(roomName, roomKey);
    }

    public void OnClickOpenInstructions() => ShowOnlyPanel(instructionsPanel);
    public void OnClickBackToMain() => ShowOnlyPanel(mainPanel);

    // --- Botones del Lobby ---

    public void OnClickStartGame()
    {
        if (PhotonNetwork.IsMasterClient && PhotonNetwork.CurrentRoom.PlayerCount == 2)
        {
            startGameBtn.interactable = false;
            NetworkManager.Instance.StartGame(gameSceneName);
        }
    }

    public void OnClickLeaveLobby()
    {
        NetworkManager.Instance.LeaveRoom();
    }

    // --- Callbacks de Photon ---

    public override void OnConnectedToMaster()
    {
        SetMenuButtonsInteractable(true);
    }

    public override void OnJoinedRoom()
    {
        ShowOnlyPanel(lobbyPanel);
        RefreshLobbyUI();
    }

    public override void OnLeftRoom()
    {
        ShowOnlyPanel(mainPanel);
        SetMenuButtonsInteractable(PhotonNetwork.IsConnectedAndReady);
    }

    public override void OnPlayerEnteredRoom(Player newPlayer) => RefreshLobbyUI();
    public override void OnPlayerLeftRoom(Player otherPlayer) => RefreshLobbyUI();
    public override void OnMasterClientSwitched(Player newMasterClient) => RefreshLobbyUI();

    // --- Métodos auxiliares ---

    private void AssignPlayerNickname()
    {
        string nick = playerNameInput.text.Trim();
        PhotonNetwork.NickName = string.IsNullOrEmpty(nick)
            ? $"Jugador_{Random.Range(100, 999)}"
            : nick;
    }

    private void RefreshLobbyUI()
    {
        if (PhotonNetwork.CurrentRoom == null) return;

        string roomName = NetworkManager.Instance.GetCurrentRoomDisplayName();
        string roomKey = NetworkManager.Instance.GetCurrentRoomKey();

        roomTitleText.text = $"{roomName} ({PhotonNetwork.CurrentRoom.PlayerCount}/2)";
        roomKeyText.text = $"Clave de la Sala: {roomKey}";

        playerListText.text = "";
        foreach (Player p in PhotonNetwork.PlayerList)
        {
            string hostTag = p.IsMasterClient ? " [Host]" : "";
            string localTag = p.IsLocal ? " (Tú)" : "";
            playerListText.text += $"• {p.NickName}{hostTag}{localTag}\n";
        }

        // Solo el Host ve el botón Iniciar, y se habilita al estar los 2 jugadores
        startGameBtn.gameObject.SetActive(PhotonNetwork.IsMasterClient);
        startGameBtn.interactable = PhotonNetwork.IsMasterClient && PhotonNetwork.CurrentRoom.PlayerCount == 2;
    }

    private void ShowOnlyPanel(GameObject activePanel)
    {
        mainPanel.SetActive(activePanel == mainPanel);
        lobbyPanel.SetActive(activePanel == lobbyPanel);
        if (instructionsPanel != null) instructionsPanel.SetActive(activePanel == instructionsPanel);
    }

    private void SetMenuButtonsInteractable(bool state)
    {
        createRoomBtn.interactable = state;
        joinRoomBtn.interactable = state;
    }

    private void HandleRoomError(string error)
    {
        SetMenuButtonsInteractable(PhotonNetwork.IsConnectedAndReady);
    }

    public void QuitGame()
    {
        Application.Quit();
    
    #if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
    #endif
    }
}