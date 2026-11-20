/// <summary>
/// Різновид збірки. Збірка для itch.io (символ ZEK_ITCHIO, вмикається в меню Tools → Zek Tycoon → Itch.io Build)
/// не має магазину за справжні гроші, реклами й Google Play: на itch.io вони не працюють.
/// </summary>
public static class BuildFlavor
{
    public static bool IsItch
    {
        get
        {
#if ZEK_ITCHIO
            return true;
#else
            return false;
#endif
        }
    }

    /// <summary>Магазин за справжні гроші (Google Play Billing).</summary>
    public static bool ShopEnabled => !IsItch;

    /// <summary>Реклама за винагороду (LevelPlay).</summary>
    public static bool AdsEnabled => !IsItch;

    /// <summary>Вхід через Google Play Games.</summary>
    public static bool GooglePlayEnabled => !IsItch;
}
