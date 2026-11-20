using UnityEngine;

public class CoinEffect : MonoBehaviour
{
    private const float MIN_DURATION = 0.9f;
    private const float FADE_PART = 0.3f;
    private const float SIZE = 0.45f;

    private SpriteRenderer spriteRenderer;
    private float duration;
    private float time;

    public static void Play(Vector3 position, int sortingLayerId, int sortingOrder)
    {
        ZekAnimationSet set = ZekAnimationSet.Default;
        if (set == null || set.coinController == null) return;

        var root = new GameObject("CoinEffect");
        root.transform.position = position;

        var visual = new GameObject("Coin");
        visual.transform.SetParent(root.transform, false);

        var effect = root.AddComponent<CoinEffect>();
        effect.spriteRenderer = visual.AddComponent<SpriteRenderer>();
        effect.spriteRenderer.sortingLayerID = sortingLayerId;
        effect.spriteRenderer.sortingOrder = sortingOrder;

        Animator animator = visual.AddComponent<Animator>();
        animator.runtimeAnimatorController = set.coinController;
        FireTrigger(animator);
        animator.Update(0f);

        effect.duration = Mathf.Max(MIN_DURATION, LongestClip(set.coinController));

        Sprite sprite = effect.spriteRenderer.sprite;
        float spriteHeight = sprite != null ? sprite.bounds.size.y : 1f;
        if (spriteHeight > 0f) root.transform.localScale = Vector3.one * (SIZE / spriteHeight);
    }

    private static void FireTrigger(Animator animator)
    {
        foreach (AnimatorControllerParameter parameter in animator.parameters)
        {
            if (parameter.type != AnimatorControllerParameterType.Trigger) continue;
            animator.SetTrigger(parameter.nameHash);
            return;
        }
    }

    private static float LongestClip(RuntimeAnimatorController controller)
    {
        float longest = 0f;
        foreach (AnimationClip clip in controller.animationClips)
            if (clip != null && clip.length > longest) longest = clip.length;
        return longest;
    }

    private void Update()
    {
        time += Time.deltaTime;
        float t = Mathf.Clamp01(time / duration);

        Color color = spriteRenderer.color;
        color.a = t < 1f - FADE_PART ? 1f : Mathf.InverseLerp(1f, 1f - FADE_PART, t);
        spriteRenderer.color = color;

        if (t >= 1f) Destroy(gameObject);
    }
}
