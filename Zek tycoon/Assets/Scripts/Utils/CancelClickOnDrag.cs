using UnityEngine;
using UnityEngine.EventSystems;

public class CancelClickOnDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public const float TAP_MAX_MOVE = 0.02f;

    public static void AttachToWorldCanvases(GameObject root)
    {
        if (root == null) return;
        foreach (Canvas canvas in root.GetComponentsInChildren<Canvas>(true))
            Attach(canvas);
    }

    public static void AttachToAllWorldCanvases()
    {
        foreach (Canvas canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include))
            Attach(canvas);
    }

    public static void ApplyDragThreshold()
    {
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem == null) return;
        int threshold = Mathf.RoundToInt(Screen.height * TAP_MAX_MOVE);
        if (eventSystem.pixelDragThreshold < threshold) eventSystem.pixelDragThreshold = threshold;
    }

    private static void Attach(Canvas canvas)
    {
        if (canvas == null || canvas.renderMode != RenderMode.WorldSpace) return;
        if (canvas.GetComponent<CancelClickOnDrag>() == null) canvas.gameObject.AddComponent<CancelClickOnDrag>();
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
    }

    public void OnDrag(PointerEventData eventData)
    {
    }

    public void OnEndDrag(PointerEventData eventData)
    {
    }
}
