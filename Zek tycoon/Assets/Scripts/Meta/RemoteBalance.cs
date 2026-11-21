using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// Баланс без оновлення гри. При запуску гра завантажує balance.json (GameBalance → Remote Balance Url),
/// зберігає його на пристрої і накладає числа поверх GameBalance. Наступний запуск без інтернету бере збережену копію.
///
/// Формат файлу (усі частини необов'язкові):
/// {
///   "version": 2,
///   "balance":   { "woodPrice": 4, "levelXpGrowth": 1.2, "prisons": [ ... ] },   // будь-які числові поля GameBalance
///   "zekLevels": [ { "upgradeCost": 0, "moveSpeed": 2.5, "woodCapacity": 2, "chopDuration": 2 }, ... ],
///   "promoCodes": [ { "codeHash": "...", "gems": 50 } ]                          // додаються до промокодів зі ShopConfig
/// }
/// Файл зручно зробити кнопкою Export у вікні Tools → Zek Tycoon → Balance Simulator.
/// Посилання на об'єкти (ресурси в'язниць, охоронці, риси, таблиця рівнів зека) з файлу не змінюються.
/// </summary>
public static class RemoteBalance
{
    private const string CacheFile = "remote_balance.json";
    private const int TimeoutSeconds = 8;

    /// <summary>Версія балансу, що діє зараз (0 — вбудований у гру).</summary>
    public static int ActiveVersion { get; private set; }

    /// <summary>Промокоди, що прийшли з файлу балансу.</summary>
    public static PromoCodeDef[] PromoCodes { get; private set; } = Array.Empty<PromoCodeDef>();

    public static event Action Applied;

    private static string CachePath => Path.Combine(Application.persistentDataPath, CacheFile);

    [Serializable]
    private class Header
    {
#pragma warning disable 0649
        public int version;
        public ZekLevelsData.ZekLevelStats[] zekLevels;
        public PromoCodeDef[] promoCodes;
#pragma warning restore 0649
    }

    /// <summary>Накласти збережену з минулого разу копію (викликає GameBalance.Default при першому зверненні).</summary>
    public static void ApplyCached(GameBalance target)
    {
        try
        {
            if (!File.Exists(CachePath)) return;
            Apply(target, File.ReadAllText(CachePath));
        }
        catch (Exception)
        {
        }
    }

    /// <summary>Завантажити свіжий файл і застосувати (MetaRunner при запуску).</summary>
    public static IEnumerator Fetch()
    {
        string url = GameBalance.Default.remoteBalanceUrl;
        if (string.IsNullOrWhiteSpace(url)) yield break;

        // Параметр часу обходить кеш GitHub Pages / телефона
        string fullUrl = url + (url.Contains("?") ? "&" : "?") + "t=" + DateTime.UtcNow.Ticks;
        using (UnityWebRequest request = UnityWebRequest.Get(fullUrl))
        {
            request.timeout = TimeoutSeconds;
            yield return request.SendWebRequest();
            if (request.result != UnityWebRequest.Result.Success) yield break;

            string json = request.downloadHandler.text;
            if (!IsValid(json, out int version) || version == ActiveVersion) yield break;

            if (Apply(GameBalance.Default, json))
            {
                try { File.WriteAllText(CachePath, json); }
                catch (Exception) { }
            }
        }
    }

    private static bool IsValid(string json, out int version)
    {
        version = 0;
        if (string.IsNullOrWhiteSpace(json) || !json.TrimStart().StartsWith("{")) return false;
        try
        {
            Header header = JsonUtility.FromJson<Header>(json);
            version = header != null ? header.version : 0;
            return version > 0;
        }
        catch (Exception)
        {
            return false;
        }
    }

    /// <summary>Накладає файл балансу на GameBalance. Повертає false, якщо файл зіпсований.</summary>
    public static bool Apply(GameBalance target, string json)
    {
        if (target == null || !IsValid(json, out int version)) return false;

        try
        {
            Header header = JsonUtility.FromJson<Header>(json);

            string balanceJson = ExtractObject(json, "balance");
            if (!string.IsNullOrEmpty(balanceJson)) OverwriteKeepingReferences(target, balanceJson);

            if (header.zekLevels != null && header.zekLevels.Length > 0) ApplyZekLevels(target, header.zekLevels);

            PromoCodes = header.promoCodes ?? Array.Empty<PromoCodeDef>();
            ActiveVersion = version;
            Applied?.Invoke();
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    // Посилання на ассети (ресурси, охоронці, риси, таблиця зеків) у JSON не передати — зберігаємо й повертаємо їх
    private static void OverwriteKeepingReferences(GameBalance target, string balanceJson)
    {
        ZekLevelsData zekLevels = target.zekLevels;
        ZekTraitSO[] traits = target.zekTraits;
        GuardDataSO[] starters = target.starterGuards;
        GuardDataSO[] cards = target.guardCards;
        string remoteUrl = target.remoteBalanceUrl;
        var resources = new Dictionary<string, PrisonResourceSO>();
        if (target.prisons != null)
            foreach (PrisonBalance prison in target.prisons)
                if (prison != null && !string.IsNullOrEmpty(prison.sceneName)) resources[prison.sceneName] = prison.resource;

        JsonUtility.FromJsonOverwrite(balanceJson, target);

        target.zekLevels = zekLevels;
        target.zekTraits = traits;
        target.starterGuards = starters;
        target.guardCards = cards;
        target.remoteBalanceUrl = remoteUrl; // файл не може перенаправити гру на інший сервер
        if (target.prisons != null)
            foreach (PrisonBalance prison in target.prisons)
                if (prison != null && prison.sceneName != null && resources.TryGetValue(prison.sceneName, out PrisonResourceSO resource))
                    prison.resource = resource;
    }

    private static void ApplyZekLevels(GameBalance target, ZekLevelsData.ZekLevelStats[] remote)
    {
        ZekLevelsData original = target.zekLevels;
        if (original == null) return;

        // Копія таблиці: файл проєкту не змінюється; іконки рівнів беремо з оригіналу
        ZekLevelsData copy = UnityEngine.Object.Instantiate(original);
        copy.name = original.name;
        var levels = new ZekLevelsData.ZekLevelStats[remote.Length];
        for (int i = 0; i < remote.Length; i++)
        {
            levels[i] = remote[i] ?? new ZekLevelsData.ZekLevelStats();
            if (original.levels != null && i < original.levels.Length && original.levels[i] != null)
            {
                levels[i].icon = original.levels[i].icon;
                if (string.IsNullOrEmpty(levels[i].levelName)) levels[i].levelName = original.levels[i].levelName;
            }
        }
        copy.levels = levels;
        target.zekLevels = copy;
    }

    /// <summary>Вирізає з JSON об'єкт за ключем (наприклад, "balance": { ... }) з урахуванням вкладених дужок і рядків.</summary>
    public static string ExtractObject(string json, string key)
    {
        int keyIndex = json.IndexOf("\"" + key + "\"", StringComparison.Ordinal);
        if (keyIndex < 0) return null;
        int start = json.IndexOf('{', keyIndex);
        if (start < 0) return null;

        int depth = 0;
        bool inString = false;
        for (int i = start; i < json.Length; i++)
        {
            char c = json[i];
            if (inString)
            {
                if (c == '\\') i++;
                else if (c == '"') inString = false;
                continue;
            }
            if (c == '"') inString = true;
            else if (c == '{') depth++;
            else if (c == '}' && --depth == 0) return json.Substring(start, i - start + 1);
        }
        return null;
    }
}
