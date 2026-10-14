using System;
using UnityEngine;

public class OfflineEarningsManager : MonoBehaviour
{
    private const string LAST_EXIT_KEY = "LastExitTime";

    [Header("Settings")]
    [SerializeField] private float maxOfflineHours = 2f;
    [SerializeField] private float offlineEarningsMultiplier = 0.5f;

    private void Start()
    {
        Invoke(nameof(CalculateOfflineEarnings), 0.2f);
    }

    private void CalculateOfflineEarnings()
    {
        if (!PlayerPrefs.HasKey(LAST_EXIT_KEY)) return;

        string savedTimeString = PlayerPrefs.GetString(LAST_EXIT_KEY);
        if (DateTime.TryParse(savedTimeString, out DateTime lastExitTime))
        {
            TimeSpan timePassed = DateTime.UtcNow - lastExitTime;
            double totalSecondsPassed = timePassed.TotalSeconds;

            double maxSeconds = maxOfflineHours * 3600;
            if (totalSecondsPassed > maxSeconds)
            {
                totalSecondsPassed = maxSeconds;
            }

            if (totalSecondsPassed >= 10)
            {
                if (EconomyManager.Instance != null && EconomyManager.Instance.TotalIncomePerSecond > 0)
                {
                    double earnedMoney = totalSecondsPassed * EconomyManager.Instance.TotalIncomePerSecond * offlineEarningsMultiplier;

                    if (earnedMoney > 0)
                    {
                        EconomyManager.Instance.AddMoney(earnedMoney);
                        /*
                        if (OfflineEarningsUI.Instance != null)
                        {
                            OfflineEarningsUI.Instance.Show(earnedMoney, timePassed);
                        }
                        */
                        Debug.Log($"[OfflineEarnings] Player was null for {timePassed.TotalMinutes:F1} min. Money: {earnedMoney}");
                    }
                }
            }
        }
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus) SaveExitTime();
    }

    private void OnApplicationQuit()
    {
        SaveExitTime();
    }

    private void SaveExitTime()
    {
        PlayerPrefs.SetString(LAST_EXIT_KEY, DateTime.UtcNow.ToString("o"));
        PlayerPrefs.Save();
    }
}