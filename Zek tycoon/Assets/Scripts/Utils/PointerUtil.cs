using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Палець / курсор: позиція, натискання і перевірка, чи він зараз над елементом UI (кнопка, панель, повзунок).
/// Працює через нову систему вводу (Input System). Pointer.current — це і миша в редакторі, і палець на телефоні.
/// </summary>
public static class PointerUtil
{
    private static readonly List<RaycastResult> results = new List<RaycastResult>();
    private static PointerEventData eventData;
    private static EventSystem eventDataOwner;

#if ENABLE_INPUT_SYSTEM
    /// <summary>Позиція пальця (на телефоні) або курсора на екрані.</summary>
    public static Vector2 ScreenPosition => Pointer.current != null ? Pointer.current.position.ReadValue() : Vector2.zero;

    /// <summary>Палець торкнувся екрана / натиснуто кнопку миші саме в цьому кадрі.</summary>
    public static bool PressedThisFrame => Pointer.current != null && Pointer.current.press.wasPressedThisFrame;

    /// <summary>Палець відпустили саме в цьому кадрі.</summary>
    public static bool ReleasedThisFrame => Pointer.current != null && Pointer.current.press.wasReleasedThisFrame;

    /// <summary>Палець зараз на екрані / кнопка миші затиснута.</summary>
    public static bool IsPressed => Pointer.current != null && Pointer.current.press.isPressed;
#else
    public static Vector2 ScreenPosition =>
        Input.touchCount > 0 ? Input.GetTouch(0).position : (Vector2)Input.mousePosition;

    public static bool PressedThisFrame => Input.GetMouseButtonDown(0);
    public static bool ReleasedThisFrame => Input.GetMouseButtonUp(0);
    public static bool IsPressed => Input.GetMouseButton(0);
#endif

    public static bool IsOverUI() => IsOverUI(ScreenPosition);

    /// <summary>
    /// Сам робить рейкаст по всіх Canvas, тому однаково працює з мишею і з пальцем.
    /// Об'єкти світу (зеки, охоронці) за UI не вважаються.
    /// </summary>
    public static bool IsOverUI(Vector2 screenPosition) => IsOverUI(screenPosition, null);

    /// <summary>Найвищий елемент UI під пальцем (той, що отримає натискання) або null.</summary>
    public static GameObject GetTopUI(Vector2 screenPosition)
    {
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem == null) return null;

        if (eventData == null || eventDataOwner != eventSystem)
        {
            eventData = new PointerEventData(eventSystem);
            eventDataOwner = eventSystem;
        }

        eventData.position = screenPosition;
        results.Clear();
        eventSystem.RaycastAll(eventData, results);

        // Результати вже відсортовані: перший — найвищий
        foreach (RaycastResult result in results)
            if (result.module is GraphicRaycaster) return result.gameObject;
        return null;
    }

    /// <summary>
    /// Те саме, але елементи всередині passThrough (наприклад, затемнення туторіалу) за UI не вважаються —
    /// окрім кнопок та інших інтерактивних елементів усередині нього.
    /// </summary>
    public static bool IsOverUI(Vector2 screenPosition, Transform passThrough) =>
        IsOverUI(screenPosition, passThrough, true);

    public static bool IsOverScreenUI(Vector2 screenPosition, Transform passThrough) =>
        IsOverUI(screenPosition, passThrough, false);

    private static bool IsOverUI(Vector2 screenPosition, Transform passThrough, bool includeWorldSpace)
    {
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem == null) return false;

        if (eventData == null || eventDataOwner != eventSystem)
        {
            eventData = new PointerEventData(eventSystem);
            eventDataOwner = eventSystem;
        }

        eventData.position = screenPosition;
        results.Clear();
        eventSystem.RaycastAll(eventData, results);

        foreach (RaycastResult result in results)
        {
            if (!(result.module is GraphicRaycaster)) continue;

            if (!includeWorldSpace && result.gameObject != null)
            {
                Canvas canvas = result.gameObject.GetComponentInParent<Canvas>();
                if (canvas != null && canvas.rootCanvas.renderMode == RenderMode.WorldSpace) continue;
            }

            if (passThrough != null && result.gameObject != null &&
                result.gameObject.transform.IsChildOf(passThrough) &&
                result.gameObject.GetComponentInParent<Selectable>() == null)
                continue;

            return true;
        }
        return false;
    }
}
