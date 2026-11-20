using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

[RequireComponent(typeof(Collider2D))]
[RequireComponent(typeof(Animator))]
public class GuardController : MonoBehaviour, IPointerDownHandler, IPointerClickHandler
{
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Animator animator;

    [Header("Shooting Settings")]
    [SerializeField] private float shootInterval = 10f;

    public GuardDataSO Data { get; private set; }
    public int CurrentLevelIndex { get; private set; } = 0;
    public GuardLevelData CurrentLevel => Data != null ? Data.GetLevelData(CurrentLevelIndex) : default;
    public bool CanUpgrade => Data != null && Data.HasNextLevel(CurrentLevelIndex);
    public GuardLevelData NextLevel => CanUpgrade ? Data.GetLevelData(CurrentLevelIndex + 1) : CurrentLevel;

    private Coroutine shootRoutine;
    private TextMeshPro levelLabel;

    private void OnEnable()
    {
        LocalizationManager.OnLanguageChanged += RefreshLevelLabel;
        Skins.Changed += ApplySkin;
    }

    private void OnDisable()
    {
        LocalizationManager.OnLanguageChanged -= RefreshLevelLabel;
        Skins.Changed -= ApplySkin;
    }

    // Скін охоронців: відтінок поверх кольору картки і, якщо задано, власний аніматор
    private void ApplySkin()
    {
        if (Data == null) return;
        if (spriteRenderer != null) spriteRenderer.color = Data.tint * GuardSkins.Tint;

        RuntimeAnimatorController controller = GuardSkins.Animator != null ? GuardSkins.Animator : Data.animatorController;
        if (animator != null && controller != null && animator.runtimeAnimatorController != controller)
            animator.runtimeAnimatorController = controller;
    }

    private void RefreshLevelLabel()
    {
        LevelLabel.SetLevel(levelLabel, CurrentLevelIndex + 1);
    }

    private void Awake()
    {
        if (animator == null) animator = GetComponent<Animator>();
    }
    public void Initialize(GuardDataSO data)
    {
        if (data == null) return;
        Data = data;
        CurrentLevelIndex = 0;
        UpdateVisuals();
        if (shootRoutine != null) StopCoroutine(shootRoutine);
        shootRoutine = StartCoroutine(ShootRoutine());
    }
    private IEnumerator ShootRoutine()
    {
        while (true)
        {
            yield return new WaitForSeconds(shootInterval);
            if (animator != null) {
                animator.SetTrigger("Shoot");
            }
            Sfx.PlayShot(transform.position);
        }
    }
    private Vector2 pressPosition;
    private bool pressValid;

    public void OnPointerDown(PointerEventData eventData)
    {
        pressPosition = eventData.position;
        pressValid = !SettingsUI.IsOpen && !MetaUI.IsWindowOpen;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (!pressValid) return;
        pressValid = false;
        if ((eventData.position - pressPosition).magnitude > Screen.height * CancelClickOnDrag.TAP_MAX_MOVE) return;
        if (SettingsUI.IsOpen || MetaUI.IsWindowOpen) return;

        if (GuardUpgradeUI.Instance != null)
        {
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
        if (Data != null && spriteRenderer != null && CurrentLevel.worldSprite != null)
        {
            spriteRenderer.sprite = CurrentLevel.worldSprite;
        }
        ApplySkin();

        if (levelLabel == null) levelLabel = LevelLabel.Create(transform, spriteRenderer);
        RefreshLevelLabel();
    }
    private void OnDestroy()
    {
        if (shootRoutine != null) StopCoroutine(shootRoutine);
    }
}