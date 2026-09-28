using UnityEngine;
using UnityEngine.EventSystems;

[RequireComponent(typeof(Collider2D))]
public class GuardController : MonoBehaviour, IPointerClickHandler
{
    [SerializeField] private SpriteRenderer spriteRenderer;
    public GuardDataSO Data { get; private set; }
    public int CurrentLevelIndex { get; private set; } = 0;
    public GuardLevelData CurrentLevel => Data.GetLevelData(CurrentLevelIndex);
    public bool CanUpgrade => Data != null && Data.HasNextLevel(CurrentLevelIndex);
    public GuardLevelData NextLevel => CanUpgrade ? Data.GetLevelData(CurrentLevelIndex + 1) : CurrentLevel;

    public void Initialize(GuardDataSO data)
    {
        Data = data;
        CurrentLevelIndex = 0;
        UpdateVisuals();
    }
    public void OnPointerClick(PointerEventData eventData)
    {
        Debug.Log("OnPointerClick 1");
        if (GuardUpgradeUI.Instance != null)
        {
            Debug.Log("OnPointerClick 2");
            GuardUpgradeUI.Instance.ShowPanel(this);
        }
    }
    public bool Upgrade()
    {
        if (!CanUpgrade) return false;

        CurrentLevelIndex++;
        UpdateVisuals();
        return true;
    }

    private void UpdateVisuals()
    {
        if (spriteRenderer != null && CurrentLevel.worldSprite != null)
        {
            spriteRenderer.sprite = CurrentLevel.worldSprite;
        }
    }
}