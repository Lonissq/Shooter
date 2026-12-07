using UnityEngine;
using Unity.Netcode;

public class NetworkUI : MonoBehaviour
{
    public GameObject menuPanel; 

    public void StartHost()
    {
        NetworkManager.Singleton.StartHost();
        HideMenu();
    }

    public void StartClient()
    {
        NetworkManager.Singleton.StartClient();
        HideMenu();
    }

    private void HideMenu()
    {
        if (menuPanel != null)
        {
            menuPanel.SetActive(false);
        }
    }
}
