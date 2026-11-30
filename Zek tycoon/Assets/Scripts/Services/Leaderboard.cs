using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
#if ZEK_UGS_AUTH
using Unity.Services.Authentication;
#endif
#if ZEK_UGS_LEADERBOARDS
using Unity.Services.Leaderboards;
using Unity.Services.Leaderboards.Models;
#endif

public static class Leaderboard
{
    public const string LeaderboardId = "income_per_second";
    public const int TopCount = 50;
    public const int MaxNameLength = 20;

    private const float SubmitInterval = 15f;
    private const string NameChosenKey = "LeaderboardNameChosen";

    public struct Row
    {
        public int rank;
        public string name;
        public double score;
        public bool isMe;
        public int level;
    }

    [Serializable]
    private class Metadata
    {
#pragma warning disable 0649
        public int level;
#pragma warning restore 0649
    }

#if ZEK_UGS_LEADERBOARDS && ZEK_UGS_AUTH
    private static AddPlayerScoreOptions ScoreOptions() => new AddPlayerScoreOptions
    {
        Metadata = new Dictionary<string, object> { { "level", PlayerLevel.Level } }
    };
#endif

    public static event Action Changed;

    public static List<Row> Top { get; private set; } = new List<Row>();
    public static Row? Me { get; private set; }
    public static bool IsLoading { get; private set; }
    public static bool LoadFailed { get; private set; }

#pragma warning disable 0414, 0649
    private static float lastSubmitTime = -SubmitInterval;
    private static double lastSubmittedScore = -1;
    private static bool submitting;
#pragma warning restore 0414, 0649

    public static bool IsSupported
    {
        get
        {
#if ZEK_UGS_LEADERBOARDS && ZEK_UGS_AUTH
            return true;
#else
            return false;
#endif
        }
    }

    public static bool IsAvailable => IsSupported && UgsServices.IsSignedIn;

    public static bool HasChosenName => PlayerPrefs.GetInt(NameChosenKey, 0) == 1;

    public static double CurrentScore => Math.Floor(IncomeRate.TotalPerSecond);

    private static double SubmitScore =>
        Math.Floor(Math.Max(0, CurrentScore)) + Math.Min(PlayerLevel.Level, 999) / 1000.0;

    public static string PlayerName
    {
        get
        {
#if ZEK_UGS_AUTH
            try { return CleanName(AuthenticationService.Instance.PlayerName); }
            catch (Exception) { return null; }
#else
            return null;
#endif
        }
    }

    public static string CleanName(string name)
    {
        if (string.IsNullOrEmpty(name)) return name;
        int hash = name.LastIndexOf('#');
        return hash > 0 ? name.Substring(0, hash) : name;
    }

    public static string SanitizeName(string input)
    {
        if (string.IsNullOrWhiteSpace(input)) return null;
        var builder = new StringBuilder();
        foreach (char c in input.Trim())
        {
            if (char.IsLetterOrDigit(c) || c == '_' || c == '-' || c == '.') builder.Append(c);
            else if (char.IsWhiteSpace(c) && builder.Length > 0 && builder[builder.Length - 1] != '_') builder.Append('_');
            if (builder.Length >= MaxNameLength) break;
        }
        string result = builder.ToString().Trim('_');
        return result.Length >= 3 ? result : null;
    }

    public static void ResetLocal()
    {
        Top = new List<Row>();
        Me = null;
        lastSubmittedScore = -1;
        lastSubmitTime = -SubmitInterval;
        PlayerPrefs.DeleteKey(NameChosenKey);
        Changed?.Invoke();
    }

    public static void MarkDirty()
    {
        lastSubmittedScore = -1;
        lastSubmitTime = -SubmitInterval;
    }

    public static void Tick()
    {
        if (!IsAvailable || submitting) return;
        if (Time.unscaledTime - lastSubmitTime < SubmitInterval) return;
        Submit();
    }

    public static async void Submit()
    {
#if ZEK_UGS_LEADERBOARDS && ZEK_UGS_AUTH
        if (!IsAvailable || submitting) return;
        double score = SubmitScore;
        lastSubmitTime = Time.unscaledTime;
        if (score <= 0 || Math.Abs(score - lastSubmittedScore) < 0.0005) return;

        submitting = true;
        try
        {
            await LeaderboardsService.Instance.AddPlayerScoreAsync(LeaderboardId, score, ScoreOptions());
            lastSubmittedScore = score;
        }
        catch (Exception)
        {
        }
        finally
        {
            submitting = false;
        }
#else
        await Task.CompletedTask;
#endif
    }

    public enum NameResult { Ok, Invalid, Taken, Failed }

    private const int NameCheckPageSize = 1000;
    private const int NameCheckMaxPages = 20;

    public static async Task<NameResult> SetPlayerName(string input)
    {
        string name = SanitizeName(input);
        if (name == null || !NameFilter.IsAllowed(name)) return NameResult.Invalid;
#if ZEK_UGS_AUTH
        if (!await UgsServices.InitializeAsync() || !UgsServices.IsSignedIn) return NameResult.Failed;

        bool? taken = await IsNameTaken(name);
        if (taken == null) return NameResult.Failed;
        if (taken == true) return NameResult.Taken;

        try
        {
            await AuthenticationService.Instance.UpdatePlayerNameAsync(name);
        }
        catch (Exception)
        {
            return NameResult.Failed;
        }

        PlayerPrefs.SetInt(NameChosenKey, 1);
        PlayerPrefs.Save();
        lastSubmittedScore = -1;
        Submit();
        Changed?.Invoke();
        return NameResult.Ok;
#else
        await Task.CompletedTask;
        return NameResult.Failed;
#endif
    }

    private static async Task<bool?> IsNameTaken(string name)
    {
#if ZEK_UGS_LEADERBOARDS && ZEK_UGS_AUTH
        try
        {
            string myId = AuthenticationService.Instance.PlayerId;
            for (int pageIndex = 0; pageIndex < NameCheckMaxPages; pageIndex++)
            {
                LeaderboardScoresPage page = await LeaderboardsService.Instance.GetScoresAsync(LeaderboardId,
                    new GetScoresOptions { Offset = pageIndex * NameCheckPageSize, Limit = NameCheckPageSize });
                if (page?.Results == null || page.Results.Count == 0) break;

                foreach (LeaderboardEntry entry in page.Results)
                {
                    if (entry.PlayerId == myId) continue;
                    if (string.Equals(CleanName(entry.PlayerName), name, StringComparison.OrdinalIgnoreCase))
                        return true;
                }

                if (page.Results.Count < NameCheckPageSize) break;
            }
            return false;
        }
        catch (Exception)
        {
            return null;
        }
#else
        await Task.CompletedTask;
        return false;
#endif
    }

    public static async void Refresh()
    {
#if ZEK_UGS_LEADERBOARDS && ZEK_UGS_AUTH
        if (IsLoading) return;
        IsLoading = true;
        LoadFailed = false;
        Changed?.Invoke();

        try
        {
            if (!await UgsServices.InitializeAsync() || !UgsServices.IsSignedIn)
            {
                LoadFailed = true;
                return;
            }

            if (string.IsNullOrEmpty(AuthenticationService.Instance.PlayerName))
                await AuthenticationService.Instance.GetPlayerNameAsync();

            lastSubmittedScore = -1;
            double score = SubmitScore;
            if (score > 0)
            {
                try
                {
                    await LeaderboardsService.Instance.AddPlayerScoreAsync(LeaderboardId, score, ScoreOptions());
                    lastSubmittedScore = score;
                    lastSubmitTime = Time.unscaledTime;
                }
                catch (Exception)
                {
                }
            }

            string myId = AuthenticationService.Instance.PlayerId;
            LeaderboardScoresPage page = await LeaderboardsService.Instance.GetScoresAsync(LeaderboardId,
                new GetScoresOptions { Limit = TopCount, IncludeMetadata = true });

            var rows = new List<Row>();
            if (page != null && page.Results != null)
                foreach (LeaderboardEntry entry in page.Results)
                    rows.Add(ToRow(entry, myId));
            Top = rows;

            Me = null;
            try
            {
                LeaderboardEntry mine = await LeaderboardsService.Instance.GetPlayerScoreAsync(LeaderboardId,
                    new GetPlayerScoreOptions { IncludeMetadata = true });
                if (mine != null) Me = ToRow(mine, myId);
            }
            catch (Exception)
            {
            }
        }
        catch (Exception)
        {
            LoadFailed = true;
        }
        finally
        {
            IsLoading = false;
            Changed?.Invoke();
        }
#else
        LoadFailed = true;
        await Task.CompletedTask;
        Changed?.Invoke();
#endif
    }

#if ZEK_UGS_LEADERBOARDS && ZEK_UGS_AUTH
    private static Row ToRow(LeaderboardEntry entry, string myId) => new Row
    {
        rank = entry.Rank + 1,
        name = entry.PlayerId == myId ? CleanName(entry.PlayerName)
            : NameFilter.ForDisplay(CleanName(entry.PlayerName), LocalizationManager.Get("lb_hidden_name")),
        score = Math.Floor(entry.Score),
        isMe = entry.PlayerId == myId,
        level = ParseLevel(entry.Metadata)
    };

    private static int ParseLevel(string json)
    {
        if (string.IsNullOrEmpty(json)) return 0;
        try { return JsonUtility.FromJson<Metadata>(json)?.level ?? 0; }
        catch (Exception) { return 0; }
    }
#endif
}
