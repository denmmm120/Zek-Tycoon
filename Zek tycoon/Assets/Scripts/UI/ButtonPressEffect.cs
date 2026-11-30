using UnityEngine;
using UnityEngine.EventSystems;

[DisallowMultipleComponent]
public class ButtonPressEffect : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    [Tooltip("Масштаб натиснутої кнопки відносно звичайного")]
    [SerializeField] private float pressedScale = 0.88f;
    [Tooltip("Швидкість анімації (більше — різкіше)")]
    [SerializeField] private float speed = 18f;

    private Vector3 normalScale;
    private bool hasNormalScale;
    private bool isPressed;

    public float Pulse { get; set; } = 1f;

    private void Awake()
    {
        CacheScale();
    }

    private void CacheScale()
    {
        if (hasNormalScale) return;
        normalScale = RestScale.Of(transform);
        hasNormalScale = true;
    }

    private void OnDisable()
    {
        isPressed = false;
        if (hasNormalScale) transform.localScale = normalScale;
    }

    private void Update()
    {
        Vector3 target = (isPressed ? normalScale * pressedScale : normalScale) * Pulse;
        if (transform.localScale == target) return;

        if (!isPressed && !Mathf.Approximately(Pulse, 1f))
        {
            transform.localScale = target;
            return;
        }

        transform.localScale = Vector3.Lerp(transform.localScale, target, 1f - Mathf.Exp(-speed * Time.unscaledDeltaTime));
        if ((transform.localScale - target).sqrMagnitude < 0.000001f) transform.localScale = target;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        CacheScale();
        isPressed = true;
    }

    public void OnPointerUp(PointerEventData eventData) => isPressed = false;
    public void OnPointerExit(PointerEventData eventData) => isPressed = false;
}
