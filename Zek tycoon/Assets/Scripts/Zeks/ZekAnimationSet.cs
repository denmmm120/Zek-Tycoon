using UnityEngine;

/// <summary>
/// Кадри анімацій зека та монетки. Файл лежить у Assets/Resources/ZekAnimations.asset — ZekWorker завантажує його сам.
/// Щоб змінити анімацію, перетягніть сюди інші спрайти в потрібному порядку.
/// </summary>
[CreateAssetMenu(fileName = "ZekAnimations", menuName = "Tycoon/Zek Animation Set")]
public class ZekAnimationSet : ScriptableObject
{
    private const string RESOURCE = "ZekAnimations";

    [Header("Кадри")]
    public Sprite[] idle;
    public Sprite[] walk;
    public Sprite[] chop;
    [Tooltip("Зек отримав дрова / віддає їх на склад")]
    public Sprite[] receive;
    [Tooltip("Монетка над складом, коли дрова здано")]
    public Sprite[] coin;

    [Header("Швидкість (кадрів за секунду)")]
    public float idleFps = 4f;
    public float walkFps = 10f;
    public float chopFps = 8f;
    public float receiveFps = 8f;
    public float coinFps = 14f;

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
