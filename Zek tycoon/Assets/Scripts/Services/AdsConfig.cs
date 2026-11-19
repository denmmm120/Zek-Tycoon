using UnityEngine;

/// <summary>
/// Налаштування реклами LevelPlay (Ads Mediation). Файл лежить у Assets/Resources/AdsConfig.asset.
/// Ключі застосунку та ID рекламних блоків беруться з кабінету LevelPlay.
/// </summary>
[CreateAssetMenu(fileName = "AdsConfig", menuName = "Tycoon/Ads Config")]
public class AdsConfig : ScriptableObject
{
    private const string RESOURCE = "AdsConfig";

    [Header("Android")]
    public string androidAppKey;
    public string androidRewardedAdUnitId;

    [Header("iOS")]
    public string iosAppKey;
    public string iosRewardedAdUnitId;

    [Header("Testing")]
    public bool validateIntegration;
    public bool grantRewardInEditor = true;

    private static AdsConfig cached;

    public static AdsConfig Default
    {
        get
        {
            if (cached == null)
            {
                cached = Resources.Load<AdsConfig>(RESOURCE);
                if (cached == null) cached = CreateInstance<AdsConfig>();
            }
            return cached;
        }
    }

    public string AppKey
    {
        get
        {
#if UNITY_IOS
            return iosAppKey;
#else
            return androidAppKey;
#endif
        }
    }

    public string RewardedAdUnitId
    {
        get
        {
#if UNITY_IOS
            return iosRewardedAdUnitId;
#else
            return androidRewardedAdUnitId;
#endif
        }
    }
}
