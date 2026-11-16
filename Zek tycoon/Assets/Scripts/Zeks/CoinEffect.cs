using UnityEngine;

/// <summary>Монетка, що крутиться, піднімається над складом і зникає. Створюється, коли зек здав дрова.</summary>
public class CoinEffect : MonoBehaviour
{
    private const float DURATION = 0.9f;
    private const float RISE = 0.7f;      // наскільки піднімається
    private const float SIZE = 0.45f;     // висота монетки в одиницях світу

    private SpriteRenderer spriteRenderer;
    private Sprite[] frames;
    private float fps;
    private float time;
    private Vector3 startPosition;

    public static void Play(Vector3 position, int sortingLayerId, int sortingOrder)
    {
        ZekAnimationSet set = ZekAnimationSet.Default;
        if (set == null || set.coin == null || set.coin.Length == 0) return;

        var go = new GameObject("CoinEffect");
        go.transform.position = position;

        var effect = go.AddComponent<CoinEffect>();
        effect.frames = set.coin;
        effect.fps = Mathf.Max(1f, set.coinFps);
        effect.startPosition = position;

        effect.spriteRenderer = go.AddComponent<SpriteRenderer>();
        effect.spriteRenderer.sprite = set.coin[0];
        effect.spriteRenderer.sortingLayerID = sortingLayerId;
        effect.spriteRenderer.sortingOrder = sortingOrder;

        float spriteHeight = set.coin[0] != null ? set.coin[0].bounds.size.y : 1f;
        if (spriteHeight > 0f) go.transform.localScale = Vector3.one * (SIZE / spriteHeight);
    }

    private void Update()
    {
        time += Time.deltaTime;
        float t = Mathf.Clamp01(time / DURATION);

        Sprite frame = frames[(int)(time * fps) % frames.Length];
        if (frame != null) spriteRenderer.sprite = frame;

        // Швидко злітає і сповільнюється; в останній третині розчиняється
        transform.position = startPosition + Vector3.up * (RISE * (1f - (1f - t) * (1f - t)));
        Color color = spriteRenderer.color;
        color.a = t < 0.66f ? 1f : Mathf.InverseLerp(1f, 0.66f, t);
        spriteRenderer.color = color;

        if (t >= 1f) Destroy(gameObject);
    }
}
