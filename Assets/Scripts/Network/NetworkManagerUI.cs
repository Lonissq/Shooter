using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using TMPro;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Networking.Transport.Relay;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Lobbies;
using Unity.Services.Lobbies.Models;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class NetworkManagerUI : MonoBehaviour
{
    public static NetworkManagerUI Instance { get; private set; }

    [Header("UI Elements")]
    public GameObject mainPanel;
    public GameObject lobbyListPanel;
    public Transform lobbyListContainer;
    public GameObject lobbyItemPrefab;
    public TextMeshProUGUI statusText;

    public Button hostButton;
    public Button findGamesButton;
    public Button exitButton;
    public Button backButton;

    private string currentLobbyId = "";
    private string currentPlayerId = "";

    private readonly Dictionary<ulong, string> clientToPlayerId = new Dictionary<ulong, string>();
    private bool isJoining = false;
    private bool isShuttingDown = false;
    private Coroutine heartbeatCoroutine;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private async void Start()
    {
        mainPanel.SetActive(true);
        lobbyListPanel.SetActive(false);
        statusText.text = "Инициализация сервисов..";

        await UnityServices.InitializeAsync();

        if (!profileInitialized)
        {
            string profileName = "Player_" + Guid.NewGuid().ToString().Substring(0, 8);
            AuthenticationService.Instance.SwitchProfile(profileName);
            profileInitialized = true;
        }

        if (!AuthenticationService.Instance.IsSignedIn)
        {
            await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }

        currentPlayerId = AuthenticationService.Instance.PlayerId;
        statusText.text = "Готов к подключению";

        hostButton.onClick.AddListener(StartHost);
        findGamesButton.onClick.AddListener(OpenLobbyList);
        backButton.onClick.AddListener(OnBackButtonClicked);

        if (exitButton != null)
        {
            exitButton.onClick.AddListener(ExitGame);
        }
    }

    private static bool profileInitialized = false;

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void OnBackButtonClicked()
    {
        lobbyListPanel.SetActive(false);
        mainPanel.SetActive(true);
    }

    public void ExitGame()
    {
        Application.Quit();
    }

    public void RegisterClientPlayerId(ulong clientId, string playerId)
    {
        if (!string.IsNullOrEmpty(playerId))
        {
            clientToPlayerId[clientId] = playerId;
        }
    }

    public async void StartHost()
    {
        if (NetworkManager.Singleton == null)
        {
            statusText.text = "Ошибка: NetworkManager не найден";
            return;
        }

        statusText.text = "Создание сервера..";
        hostButton.interactable = false;
        isShuttingDown = false;

        try
        {
            Allocation allocation = await RelayService.Instance.CreateAllocationAsync(3);
            string joinCode = await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);

            UnityTransport transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
            RelayServerData relayData = AllocationUtils.ToRelayServerData(allocation, "udp");
            transport.SetRelayServerData(relayData);

            CreateLobbyOptions options = new CreateLobbyOptions
            {
                IsPrivate = false,
                Data = new Dictionary<string, DataObject>
                {
                    { "RelayJoinCode", new DataObject(DataObject.VisibilityOptions.Public, joinCode) }
                }
            };

            Lobby lobby = await LobbyService.Instance.CreateLobbyAsync("Моя игра", 4, options);
            currentLobbyId = lobby.Id;

            clientToPlayerId.Clear();
            clientToPlayerId[NetworkManager.Singleton.LocalClientId] = currentPlayerId;

            NetworkManager.Singleton.OnClientDisconnectCallback += OnClientDisconnect;

            if (heartbeatCoroutine != null)
            {
                StopCoroutine(heartbeatCoroutine);
            }
            heartbeatCoroutine = StartCoroutine(LobbyHeartbeatCoroutine());

            NetworkManager.Singleton.StartHost();
            NetworkManager.Singleton.SceneManager.LoadScene("GameScene", LoadSceneMode.Single);
        }
        catch (Exception e)
        {
            statusText.text = "Ошибка: " + e.Message;
            hostButton.interactable = true;
        }
    }

    private IEnumerator LobbyHeartbeatCoroutine()
    {
        WaitForSeconds wait = new WaitForSeconds(15f);

        while (!isShuttingDown && !string.IsNullOrEmpty(currentLobbyId))
        {
            yield return wait;

            if (!isShuttingDown && !string.IsNullOrEmpty(currentLobbyId) && NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer)
            {
                Task heartbeatTask = LobbyService.Instance.SendHeartbeatPingAsync(currentLobbyId);
                _ = heartbeatTask;
            }
        }
    }

    public async void OpenLobbyList()
    {
        if (isJoining) return;

        mainPanel.SetActive(false);
        lobbyListPanel.SetActive(true);
        statusText.text = "Поиск игр..";

        foreach (Transform child in lobbyListContainer)
        {
            Destroy(child.gameObject);
        }

        try
        {
            QueryLobbiesOptions options = new QueryLobbiesOptions
            {
                Count = 10,
                Filters = new List<QueryFilter>
                {
                    new QueryFilter(QueryFilter.FieldOptions.AvailableSlots, "0", QueryFilter.OpOptions.GT)
                }
            };

            QueryResponse response = await LobbyService.Instance.QueryLobbiesAsync(options);
            statusText.text = response.Results.Count > 0 ? "Доступные игры:" : "Игр не найдено";

            foreach (Lobby lobby in response.Results)
            {
                GameObject lobbyGO = Instantiate(lobbyItemPrefab, lobbyListContainer);
                TextMeshProUGUI txt = lobbyGO.GetComponentInChildren<TextMeshProUGUI>();

                if (txt != null)
                {
                    txt.text = lobby.Name + " (" + lobby.Players.Count + "/" + lobby.MaxPlayers + ")";
                }

                string lobbyId = lobby.Id;
                string relayCode = lobby.Data["RelayJoinCode"].Value;
                Button itemButton = lobbyGO.GetComponent<Button>();

                if (itemButton != null)
                {
                    itemButton.onClick.AddListener(() =>
                    {
                        itemButton.interactable = false;
                        JoinLobby(lobbyId, relayCode);
                    });
                }
            }
        }
        catch (Exception e)
        {
            statusText.text = "Ошибка поиска: " + e.Message;
        }
    }

    public async void JoinLobby(string lobbyId, string relayCode)
    {
        if (isJoining) return;
        isJoining = true;
        isShuttingDown = false;

        statusText.text = "Подключение к игре..";

        try
        {
            Lobby joinedLobby = await LobbyService.Instance.JoinLobbyByIdAsync(lobbyId);
            currentLobbyId = joinedLobby.Id;

            JoinAllocation joinAllocation = await RelayService.Instance.JoinAllocationAsync(relayCode);

            UnityTransport transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
            NetworkManager.Singleton.NetworkConfig.NetworkTransport = transport;

            RelayServerData relayData = AllocationUtils.ToRelayServerData(joinAllocation, "udp");
            transport.SetRelayServerData(relayData);

            NetworkManager.Singleton.StartClient();
        }
        catch (Exception e)
        {
            statusText.text = "Ошибка подключения: " + e.Message;
        }
        finally
        {
            isJoining = false;
        }
    }

    private void OnClientDisconnect(ulong clientId)
    {
        if (isShuttingDown) return;
        if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer) return;

        if (clientToPlayerId.TryGetValue(clientId, out string playerId))
        {
            clientToPlayerId.Remove(clientId);

            if (!string.IsNullOrEmpty(currentLobbyId) && !string.IsNullOrEmpty(playerId))
            {
                RemovePlayerFromLobbyAsync(currentLobbyId, playerId);
            }
        }
    }

    private async void RemovePlayerFromLobbyAsync(string lobbyId, string playerId)
    {
        try
        {
            await LobbyService.Instance.RemovePlayerAsync(lobbyId, playerId);
        }
        catch (Exception e)
        {
            Debug.LogWarning("Не удалось удалить игрока из лобби: " + e.Message);
        }
    }
    
    public async Task LeaveAndShutdownToMenu()
    {
        if (isShuttingDown) return;
        isShuttingDown = true;

        if (heartbeatCoroutine != null)
        {
            StopCoroutine(heartbeatCoroutine);
            heartbeatCoroutine = null;
        }

        try
        {
            if (NetworkManager.Singleton != null)
            {
                NetworkManager.Singleton.OnClientDisconnectCallback -= OnClientDisconnect;

                try
                {
                    if (NetworkManager.Singleton.IsServer)
                    {
                        if (!string.IsNullOrEmpty(currentLobbyId) && AuthenticationService.Instance.IsSignedIn)
                        {
                            await LobbyService.Instance.DeleteLobbyAsync(currentLobbyId);
                        }
                    }
                    else
                    {
                        if (!string.IsNullOrEmpty(currentLobbyId) && !string.IsNullOrEmpty(currentPlayerId) && AuthenticationService.Instance.IsSignedIn)
                        {
                            await LobbyService.Instance.RemovePlayerAsync(currentLobbyId, currentPlayerId);
                        }
                    }
                }
                catch (Exception e)
                {
                    Debug.LogWarning("Не удалось выйти из лобби: " + e.Message);
                }

                NetworkManager.Singleton.Shutdown();
                Destroy(NetworkManager.Singleton.gameObject);
            }
        }
        finally
        {
            currentLobbyId = "";
            clientToPlayerId.Clear();
            isShuttingDown = false;

            if (Instance == this)
            {
                Instance = null;
            }
        }
    }
}
