using UnityEngine;
using TMPro;

public class CountdownDisplay : MonoBehaviour
{
    public TMP_Text timerText;
    public float timeRemaining = 86400f; // 24 * 60 * 60
    public bool isTimerRunning = true;
    [Min(0f)] public float speedMultiplier = 1f;

    private void OnEnable()
    {
        UpdateDisplay(timeRemaining);
    }

    void Update()
    {
        if (!isTimerRunning) return;

        timeRemaining = Mathf.Max(0f, timeRemaining - Time.deltaTime * Mathf.Max(0f, speedMultiplier));
        if (timeRemaining <= 0f) isTimerRunning = false;
        UpdateDisplay(timeRemaining);
    }

    private void UpdateDisplay(float time)
    {
        if (timerText == null) return;
        int total = Mathf.CeilToInt(Mathf.Max(0f, time));
        timerText.text = string.Format("{0:00}:{1:00}:{2:00}",
            total / 3600, total / 60 % 60, total % 60);
    }
}
