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

    public static bool ShopEnabled => !IsItch;

    public static bool AdsEnabled => !IsItch;

    public static bool GooglePlayEnabled => !IsItch;
}
