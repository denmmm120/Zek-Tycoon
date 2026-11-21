using System;
using System.Threading.Tasks;
using UnityEngine;
#if ZEK_UGS_AUTH
using Unity.Services.Authentication;
#endif
#if ZEK_GPGS && UNITY_ANDROID
using GooglePlayGames;
using GooglePlayGames.BasicApi;
#endif

/// <summary>
/// Хмарне збереження через акаунт Google Play.
///  - Кнопка в налаштуваннях прив'язує поточного гравця (анонімного) до Google Play Games.
///  - Якщо цей Google-акаунт уже має прогрес (наприклад, гру перевстановили), гра входить у нього
///    і забирає збереження з хмари.
///  - Під час запуску на новому пристрої / після перевстановлення гравець входить тихо, без кнопки.
/// Потрібні пакет Authentication і плагін Google Play Games for Unity (символ ZEK_GPGS ставиться сам).
/// </summary>
public static class GooglePlayLogin
{
    private const string LinkedKey = "GooglePlayLinked";

    public static event Action Changed;

    /// <summary>Після скидання прогресу новий акаунт ще не прив'язаний до Google Play.</summary>
    public static void ResetLocal()
    {
        PlayerPrefs.DeleteKey(LinkedKey);
        Changed?.Invoke();
    }

    public static bool IsBusy { get; private set; }

    /// <summary>Чи можна взагалі увійти через Google Play (плагін встановлено, гра запущена на Android).</summary>
    public static bool IsAvailable
    {
        get
        {
#if ZEK_GPGS && ZEK_UGS_AUTH && UNITY_ANDROID && !UNITY_EDITOR
            return true;
#else
            return false;
#endif
        }
    }

    /// <summary>Чи прив'язаний поточний гравець до Google Play.</summary>
    public static bool IsLinked
    {
        get
        {
#if ZEK_UGS_AUTH
            try
            {
                if (UgsServices.IsSignedIn && AuthenticationService.Instance.PlayerInfo != null &&
                    !string.IsNullOrEmpty(AuthenticationService.Instance.PlayerInfo.GetGooglePlayGamesId()))
                    return true;
            }
            catch (Exception)
            {
            }
#endif
            return PlayerPrefs.GetInt(LinkedKey, 0) == 1;
        }
    }

    public static string PlayerName
    {
        get
        {
#if ZEK_GPGS && UNITY_ANDROID && !UNITY_EDITOR
            try { return PlayGamesPlatform.Instance.GetUserDisplayName(); }
            catch (Exception) { return null; }
#else
            return null;
#endif
        }
    }

    /// <summary>
    /// Тихий вхід під час запуску: повертає код для Unity Authentication або null,
    /// якщо гравець ще не входив у Google Play Games у цій грі.
    /// </summary>
    public static async Task<string> TrySilentAuthCode()
    {
#if ZEK_GPGS && UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            if (!await Authenticate(false)) return null;
            return await RequestCode(false);
        }
        catch (Exception)
        {
            return null;
        }
#else
        await Task.CompletedTask;
        return null;
#endif
    }

    /// <summary>Кнопка «Підключити Google Play». done(успіх, ключ тексту для повідомлення).</summary>
    public static async void Connect(Action<bool, string> done)
    {
        if (IsBusy) return;
        IsBusy = true;
        Changed?.Invoke();

        bool ok = false;
        string messageKey = "toast_gp_failed";
        try
        {
#if ZEK_GPGS && ZEK_UGS_AUTH && UNITY_ANDROID && !UNITY_EDITOR
            await UgsServices.InitializeAsync();

            if (!await Authenticate(true))
            {
                messageKey = "toast_gp_cancelled";
            }
            else
            {
                string code = await RequestCode(false);
                if (!string.IsNullOrEmpty(code))
                {
                    bool restored = await LinkOrSignIn(code);
                    PlayerPrefs.SetInt(LinkedKey, 1);
                    PlayerPrefs.Save();
                    ok = true;
                    messageKey = restored ? "toast_gp_restored" : "toast_gp_linked";
                    GameAnalytics.Event("google_play_linked", ("restored", restored));
                }
            }
#else
            await Task.CompletedTask;
            messageKey = "toast_gp_unavailable";
#endif
        }
        catch (Exception)
        {
            ok = false;
        }
        finally
        {
            IsBusy = false;
            Changed?.Invoke();
        }

        done?.Invoke(ok, messageKey);
    }

#if ZEK_GPGS && ZEK_UGS_AUTH && UNITY_ANDROID && !UNITY_EDITOR
    // true — гравця перенесено в уже наявний Google-акаунт (прогрес береться з хмари)
    private static async Task<bool> LinkOrSignIn(string code)
    {
        IAuthenticationService auth = AuthenticationService.Instance;

        if (!auth.IsSignedIn)
        {
            await auth.SignInWithGooglePlayGamesAsync(code);
            UgsServices.MarkSignedIn();
            CloudSave.ReloadFromCloud();
            return true;
        }

        try
        {
            await auth.LinkWithGooglePlayGamesAsync(code);
            CloudSave.Push(true);
            return false;
        }
        catch (AuthenticationException e) when (e.ErrorCode == AuthenticationErrorCodes.AccountAlreadyLinked)
        {
            // Цей Google-акаунт уже має свого гравця: переходимо в нього і забираємо його збереження
            auth.SignOut(true);
            string fresh = await RequestCode(true);
            await auth.SignInWithGooglePlayGamesAsync(fresh);
            UgsServices.MarkSignedIn();
            CloudSave.ReloadFromCloud();
            return true;
        }
    }
#endif

#if ZEK_GPGS && UNITY_ANDROID && !UNITY_EDITOR
    private static bool activated;

    private static Task<bool> Authenticate(bool manual)
    {
        if (!activated)
        {
            PlayGamesPlatform.Activate();
            activated = true;
        }

        if (PlayGamesPlatform.Instance.IsAuthenticated()) return Task.FromResult(true);

        var source = new TaskCompletionSource<bool>();
        Action<SignInStatus> callback = status => source.TrySetResult(status == SignInStatus.Success);
        if (manual) PlayGamesPlatform.Instance.ManuallyAuthenticate(callback);
        else PlayGamesPlatform.Instance.Authenticate(callback);
        return source.Task;
    }

    private static Task<string> RequestCode(bool forceRefresh)
    {
        var source = new TaskCompletionSource<string>();
        PlayGamesPlatform.Instance.RequestServerSideAccess(forceRefresh, code => source.TrySetResult(code));
        return source.Task;
    }
#endif
}
