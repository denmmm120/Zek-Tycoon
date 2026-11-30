using System;
using System.Collections.Generic;
using UnityEngine;
#if ZEK_UGS_CLOUDSAVE
using Unity.Services.CloudSave;
#endif

public static class CloudSave
{
    private const string Key = "save";
    private const float PushInterval = 60f;

#pragma warning disable 0414
    private static bool loaded;
    private static bool pushing;
    private static float lastPushTime = -PushInterval;
#pragma warning restore 0414

    public static bool IsAvailable
    {
        get
        {
#if ZEK_UGS_CLOUDSAVE && ZEK_UGS_AUTH
            return UgsServices.IsSignedIn;
#else
            return false;
#endif
        }
    }

    public static async void LoadAtStartup()
    {
#if ZEK_UGS_CLOUDSAVE && ZEK_UGS_AUTH
        if (loaded) return;
        if (!await UgsServices.InitializeAsync() || !UgsServices.IsSignedIn) return;

        try
        {
            var result = await CloudSaveService.Instance.Data.Player.LoadAsync(new HashSet<string> { Key });
            loaded = true;

            if (result != null && result.TryGetValue(Key, out var item))
            {
                string json = item.Value.GetAs<string>();
                SaveData cloud = string.IsNullOrEmpty(json) ? null : JsonUtility.FromJson<SaveData>(json);
                SaveSystem system = SaveSystem.Instance;
                if (cloud != null && system != null && IsCloudBetter(cloud, system.Data))
                {
                    system.ApplyCloudSave(cloud);
                    return;
                }
            }
            Push(true);
        }
        catch (Exception)
        {
        }
#else
        await System.Threading.Tasks.Task.CompletedTask;
#endif
    }

    public static void ReloadFromCloud()
    {
        loaded = false;
        LoadAtStartup();
    }

    private static bool IsCloudBetter(SaveData cloud, SaveData local)
    {
        double cloudEarned = Earned(cloud);
        double localEarned = Earned(local);
        if (Math.Abs(cloudEarned - localEarned) > 0.5) return cloudEarned > localEarned;
        return cloud.saveStamp > local.saveStamp;
    }

    private static double Earned(SaveData data)
    {
        if (data == null || data.stats == null) return 0;
        string id = StatId.MoneyEarned.ToString();
        foreach (var entry in data.stats)
            if (entry != null && entry.id == id) return entry.value;
        return 0;
    }

    public static async void Push(bool force = false)
    {
#if ZEK_UGS_CLOUDSAVE && ZEK_UGS_AUTH
        if (!loaded || pushing || !IsAvailable || SaveSystem.Instance == null) return;
        if (!force && Time.unscaledTime - lastPushTime < PushInterval) return;

        pushing = true;
        lastPushTime = Time.unscaledTime;
        try
        {
            string json = JsonUtility.ToJson(SaveSystem.Instance.Data);
            await CloudSaveService.Instance.Data.Player.SaveAsync(new Dictionary<string, object> { { Key, json } });
        }
        catch (Exception)
        {
        }
        finally
        {
            pushing = false;
        }
#else
        await System.Threading.Tasks.Task.CompletedTask;
#endif
    }
}
