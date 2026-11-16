using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Перевірка, чи палець / курсор зараз над елементом UI (кнопка, панель, повзунок).</summary>
public static class PointerUtil
{
    private static readonly List<RaycastResult> results = new List<RaycastResult>();
    private static PointerEventData eventData;
    private static EventSystem eventDataOwner;

    /// <summary>Позиція пальця (на телефоні) або курсора на екрані.</summary>
    public static Vector2 ScreenPosition =>
        Input.touchCount > 0 ? Input.GetTouch(0).position : (Vector2)Input.mousePosition;

    public static bool IsOverUI() => IsOverUI(ScreenPosition);

    /// <summary>
    /// Сам робить рейкаст по всіх Canvas, тому однаково працює з мишею і з пальцем.
    /// Об'єкти світу (зеки, охоронці) за UI не вважаються.
    /// </summary>
    public static bool IsOverUI(Vector2 screenPosition)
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
            if (result.module is GraphicRaycaster) return true;
        return false;
    }
}
