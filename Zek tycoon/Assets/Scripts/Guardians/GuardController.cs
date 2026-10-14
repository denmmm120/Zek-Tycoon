using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

[RequireComponent(typeof(Collider2D))]
[RequireComponent(typeof(Animator))]
public class GuardController : MonoBehaviour, IPointerClickHandler
{
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Animator animator;

    [Header("Shooting Settings")]
    [SerializeField] private float shootInterval = 10f;
    [SerializeField] private float shootDuration = 2f;
    public event Action OnGuardShouted;

    public GuardDataSO Data { get; private set; }
    public int CurrentLevelIndex { get; private set; } = 0;
    public GuardLevelData CurrentLevel => Data.GetLevelData(CurrentLevelIndex);
    public bool CanUpgrade => Data != null && Data.HasNextLevel(CurrentLevelIndex);
    public GuardLevelData NextLevel => CanUpgrade ? Data.GetLevelData(CurrentLevelIndex + 1) : CurrentLevel;

    private Coroutine shootRoutine;

    private void Awake()
    {
        if (animator == null) animator = GetComponent<Animator>();
    }
    public void Initialize(GuardDataSO data)
    {
        Data = data;
        CurrentLevelIndex = 0;
        if (animator != null && data.animatorController != null)
        {
            animator.runtimeAnimatorController = data.animatorController;
        }
        UpdateVisuals();
        if (shootRoutine != null) StopCoroutine(shootRoutine);
        shootRoutine = StartCoroutine(ShootRoutine());
    }
    private IEnumerator ShootRoutine()
    {
        while (true)
        {
            yield return new WaitForSeconds(shootInterval);

            if (animator != null)
            {
                animator.SetBool("IsShooting", true);
            }
            OnGuardShouted?.Invoke();
            yield return new WaitForSeconds(shootDuration);
            if (animator != null)
            {
                animator.SetBool("IsShooting", false);
            }
        }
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
    private void OnDestroy()
    {
        if (shootRoutine != null) StopCoroutine(shootRoutine);
    }
}