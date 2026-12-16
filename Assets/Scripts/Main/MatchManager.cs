using System.Collections.Generic;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

public struct PlayerStatEntry : INetworkSerializable, System.IEquatable<PlayerStatEntry>
{
    public ulong ClientId;
    public int Kills;
    public int Deaths;

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref ClientId);
        serializer.SerializeValue(ref Kills);
        serializer.SerializeValue(ref Deaths);
    }

    public bool Equals(PlayerStatEntry other)
    {
        return ClientId == other.ClientId;
    }
}

public class MatchManager : NetworkBehaviour
{
    public static MatchManager Instance { get; private set; }

    [SerializeField] private float matchDuration = 180f;

    public NetworkVariable<float> timeRemaining = new NetworkVariable<float>(180f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    public NetworkVariable<bool> isMatchEnded = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    public NetworkList<PlayerStatEntry> statsList = new NetworkList<PlayerStatEntry>();

    public GameObject endMatchPanel;
    public TextMeshProUGUI statsText;
    public Button backToMenuButton;

    private void Awake()
    {
        Instance = this;
    }

    public override void OnNetworkSpawn()
    {
        isMatchEnded.OnValueChanged += OnMatchEndedChanged;

        if (IsServer)
        {
            timeRemaining.Value = matchDuration;
            isMatchEnded.Value = false;

            NetworkManager.Singleton.OnClientConnectedCallback += AddPlayerStat;

            foreach (ulong clientId in NetworkManager.Singleton.ConnectedClientsIds)
            {
                AddPlayerStat(clientId);
            }
        }

        if (backToMenuButton != null)
        {
            backToMenuButton.onClick.AddListener(OnBackToMenuClicked);
        }

        if (endMatchPanel != null)
        {
            endMatchPanel.SetActive(false);
        }
    }

    public override void OnNetworkDespawn()
    {
        isMatchEnded.OnValueChanged -= OnMatchEndedChanged;

        if (IsServer && NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.OnClientConnectedCallback -= AddPlayerStat;
        }

        if (backToMenuButton != null)
        {
            backToMenuButton.onClick.RemoveListener(OnBackToMenuClicked);
        }
    }

    private void Update()
    {
        if (!IsServer || isMatchEnded.Value) return;

        timeRemaining.Value -= Time.deltaTime;

        if (timeRemaining.Value <= 0f)
        {
            timeRemaining.Value = 0f;
            EndMatch();
        }
    }

    private void AddPlayerStat(ulong clientId)
    {
        if (!IsServer) return;

        foreach (PlayerStatEntry entry in statsList)
        {
            if (entry.ClientId == clientId) return;
        }

        statsList.Add(new PlayerStatEntry
        {
            ClientId = clientId,
            Kills = 0,
            Deaths = 0
        });
    }

    public void RegisterKill(ulong killerId, ulong victimId)
    {
        if (!IsServer || isMatchEnded.Value) return;

        for (int i = 0; i < statsList.Count; i++)
        {
            PlayerStatEntry entry = statsList[i];
            bool changed = false;

            if (entry.ClientId == killerId)
            {
                entry.Kills++;
                changed = true;
            }

            if (entry.ClientId == victimId)
            {
                entry.Deaths++;
                changed = true;
            }

            if (changed)
            {
                statsList[i] = entry;
            }
        }
    }

    private void EndMatch()
    {
        isMatchEnded.Value = true;
    }

    private void OnMatchEndedChanged(bool oldVal, bool newVal)
    {
        if (newVal)
        {
            if (endMatchPanel != null)
            {
                endMatchPanel.SetActive(true);
            }

            if (statsText != null)
            {
                statsText.text = BuildStatsString();
            }
        }
    }

    private string BuildStatsString()
    {
        if (statsList.Count == 0)
        {
            return "Match end";
        }

        PlayerStatEntry winner = statsList[0];

        foreach (PlayerStatEntry entry in statsList)
        {
            if (entry.Kills > winner.Kills)
            {
                winner = entry;
            }
        }

        string result = "<b>Winner: player " + winner.ClientId + " (" + winner.Kills + " kills)</b>\n\n";
        result += "Math stats:\n";

        foreach (PlayerStatEntry entry in statsList)
        {
            result += "Player " + entry.ClientId + ": kills — " + entry.Kills + ", deaths — " + entry.Deaths + "\n";
        }

        return result;
    }

    private void OnBackToMenuClicked()
    {
        PauseMenuUI pauseMenu = FindAnyObjectByType<PauseMenuUI>();

        if (pauseMenu != null)
        {
            pauseMenu.ExitToMainMenu();
        }
    }
}
