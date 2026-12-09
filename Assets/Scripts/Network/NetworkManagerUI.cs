using System.Threading.Tasks;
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
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;

public class NetworkManagerUI : MonoBehaviour
{
    public GameObject mainPanel;
    public GameObject lobbyListPanel;
    public Transform lobbyListContainer;
    public GameObject lobbyItemPrefab;
    public TextMeshProUGUI statusText;
    
    public Button hostButton;
    public Button findGamesButton;
    public Button backButton;

    private async void Start()
    {
      mainPanel.SetActive(true);
      lobbyListPanel.SetActive(false);
      statusText.text = "Инициализация сервисов..";

      await UnityServices.InitializeAsync();

      string profileName = "Player" + Random.Range(1000, 9999);
      AuthenticationService.Instance.SwitchProfile(profileName);
      Debug.Log($"Используется профиль: {profileName}");

      if (!AuthenticationService.Instance.IsSignedIn)
      {
        await AuthenticationService.Instance.SignInAnonymouslyAsync();
        Debug.Log("Выполнен анонимный вход.");
      }

      statusText.text = "Готов к подключению";

      hostButton.onClick.AddListener(StartHost);
      findGamesButton.onClick.AddListener(OpenLobbyList);
      backButton.onClick.AddListener(() => {
        lobbyListPanel.SetActive(false);
        mainPanel.SetActive(true);
      });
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

        try
        {
            Allocation allocation = await RelayService.Instance.CreateAllocationAsync(1);
            string joinCode = await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);

            UnityTransport transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
            
            RelayServerData relayData = AllocationUtils.ToRelayServerData(allocation, "udp");

            transport.SetRelayServerData(relayData);

            CreateLobbyOptions options = new CreateLobbyOptions
            {
                IsPrivate = false,
                Data = new System.Collections.Generic.Dictionary<string, DataObject>
                {
                    { "RelayJoinCode", new DataObject(DataObject.VisibilityOptions.Public, joinCode) }
                }
            };
            
            Lobby createdLobby = await LobbyService.Instance.CreateLobbyAsync("Моя игра", 2, options);

            NetworkManager.Singleton.StartHost();
            
            NetworkManager.Singleton.SceneManager.LoadScene("GameScene", LoadSceneMode.Single);
        }
        catch (System.Exception e)
        {
            statusText.text = "Ошибка: " + e.Message;
            hostButton.interactable = true;
        }
    }

    public async void OpenLobbyList()
    {
        mainPanel.SetActive(false);
        lobbyListPanel.SetActive(true);
        statusText.text = "Поиск игр..";
        
        foreach (Transform child in lobbyListContainer) Destroy(child.gameObject);

        try
        {
            QueryLobbiesOptions options = new QueryLobbiesOptions
            {
                Count = 10,
                Filters = new System.Collections.Generic.List<QueryFilter>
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
                txt.text = $"{lobby.Name} ({lobby.Players.Count}/{lobby.MaxPlayers})";
                
                string lobbyId = lobby.Id;
                string relayCode = lobby.Data["RelayJoinCode"].Value;

                lobbyGO.GetComponent<Button>().onClick.AddListener(() => JoinLobby(lobbyId, relayCode));
            }
        }
        catch (System.Exception e)
        {
            statusText.text = "Ошибка поиска: " + e.Message;
        }
    }

    public async void JoinLobby(string lobbyId, string relayCode)
    {
        statusText.text = "Подключение к игре..";
        
        try
        {
            await LobbyService.Instance.JoinLobbyByIdAsync(lobbyId);
            JoinAllocation joinAllocation = await RelayService.Instance.JoinAllocationAsync(relayCode);

            UnityTransport transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
            NetworkManager.Singleton.NetworkConfig.NetworkTransport = transport;
            
            RelayServerData relayData = AllocationUtils.ToRelayServerData(joinAllocation, "udp");
            transport.SetRelayServerData(relayData);

            NetworkManager.Singleton.StartClient();
        }
        catch (System.Exception e)
        {
            statusText.text = "Ошибка подключения: " + e.Message;
        }
    }
}
