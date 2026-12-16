using UnityEngine;
using TMPro;

public class MatchTimerUI : MonoBehaviour
{
    public TextMeshProUGUI timerText;

    private void Update()
    {
        if (timerText == null) return;

        if (MatchManager.Instance == null)
        {
            timerText.text = "00:00";
            return;
        }

        float time = MatchManager.Instance.timeRemaining.Value;
        int minutes = Mathf.FloorToInt(time / 60f);
        int seconds = Mathf.FloorToInt(time % 60f);

        timerText.text = $"{minutes:00}:{seconds:00}";
    }
}
