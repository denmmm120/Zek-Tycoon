using UnityEngine;

[CreateAssetMenu(fileName = "ZekAnimations", menuName = "Tycoon/Zek Animation Set")]
public class ZekAnimationSet : ScriptableObject
{
    private const string RESOURCE = "ZekAnimations";

    public const int STATE_IDLE = 0;
    public const int STATE_WALK = 1;
    public const int STATE_CHOP = 2;
    public const int STATE_RECEIVE = 3;

    public static readonly int StateParameter = Animator.StringToHash("State");

    public RuntimeAnimatorController zekController;
    public RuntimeAnimatorController coinController;
    public Sprite icon;

    private static ZekAnimationSet cached;
    private static bool isLoaded;

    public static ZekAnimationSet Default
    {
        get
        {
            if (!isLoaded)
            {
                cached = Resources.Load<ZekAnimationSet>(RESOURCE);
                isLoaded = true;
            }
            return cached;
        }
    }
}
