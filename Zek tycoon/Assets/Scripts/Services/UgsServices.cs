using System;
using System.Threading.Tasks;
using Unity.Services.Core;
#if ZEK_UGS_AUTH
using Unity.Services.Authentication;
#endif

/// <summary>
/// Запуск Unity Gaming Services (спільний для хмарного збереження та аналітики) і вхід гравця.
/// Якщо на пристрої ще немає сесії (новий телефон, перевстановлення), спершу пробуємо тихо увійти
/// через Google Play — тоді гравець отримує свій старий прогрес. Інакше — анонімний вхід.
/// Проєкт має бути прив'язаний до Unity Cloud (Edit → Project Settings → Services).
/// </summary>
public static class UgsServices
{
    private static Task<bool> initTask;

    public static bool IsReady { get; private set; }
    public static bool IsSignedIn { get; private set; }

    public static Task<bool> InitializeAsync()
    {
        if (initTask == null) initTask = InitializeInternal();
        return initTask;
    }

    /// <summary>Після входу через Google Play (кнопка в налаштуваннях).</summary>
    public static void MarkSignedIn()
    {
#if ZEK_UGS_AUTH
        IsSignedIn = AuthenticationService.Instance.IsSignedIn;
#endif
    }

    /// <summary>
    /// Скидання прогресу: видаляємо онлайн-акаунт гравця (разом з ним Unity видаляє його хмарне збереження
    /// й запис у таблиці лідерів), виходимо й заходимо як зовсім новий анонімний гравець з новим ім'ям.
    /// Без інтернету видалити старий акаунт не вийде, але гра однаково починає з новим акаунтом.
    /// </summary>
    public static async Task ResetAccountAsync()
    {
#if ZEK_UGS_AUTH
        try
        {
            if (!await InitializeAsync()) return;
            IAuthenticationService auth = AuthenticationService.Instance;

            if (auth.IsSignedIn)
            {
                try { await auth.DeleteAccountAsync(); }
                catch (Exception) { }
            }

            try { if (auth.IsSignedIn) auth.SignOut(true); }
            catch (Exception) { }
            try { auth.ClearSessionToken(); }
            catch (Exception) { }
            IsSignedIn = false;

            try { await auth.SignInAnonymouslyAsync(); }
            catch (Exception) { }
            IsSignedIn = auth.IsSignedIn;
        }
        catch (Exception)
        {
        }
#else
        await Task.CompletedTask;
#endif
    }

    private static async Task<bool> InitializeInternal()
    {
        try
        {
            if (UnityServices.State == ServicesInitializationState.Uninitialized)
                await UnityServices.InitializeAsync();
            IsReady = UnityServices.State == ServicesInitializationState.Initialized;
        }
        catch (Exception)
        {
            IsReady = false;
            initTask = null;
            return false;
        }

#if ZEK_UGS_AUTH
        try
        {
            IAuthenticationService auth = AuthenticationService.Instance;
            if (!auth.IsSignedIn && !auth.SessionTokenExists)
            {
                string code = await GooglePlayLogin.TrySilentAuthCode();
                if (!string.IsNullOrEmpty(code))
                {
                    try { await auth.SignInWithGooglePlayGamesAsync(code); }
                    catch (Exception) { }
                }
            }

            if (!auth.IsSignedIn) await auth.SignInAnonymouslyAsync();
            IsSignedIn = auth.IsSignedIn;
        }
        catch (Exception)
        {
            IsSignedIn = false;
        }
#endif
        return IsReady;
    }
}
