using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class WorkshopManager : MonoBehaviour
{
    public static WorkshopManager Instance { get; private set; }

    [Header("Workshop Settings")]
    [SerializeField] private Workshop workshopPrefab;
    [SerializeField] private Transform[] spawnPoints;
    [SerializeField] private double[] workshopCosts = { 0, 500, 2500, 10000, 50000 };

    [Header("Camera Control")]
    [SerializeField] private Camera mainCamera;
    [SerializeField] private float cameraMoveSpeed = 5f;
    [SerializeField] private float cameraOffsetY = 0f;

    [Header("UI Controls")]
    [SerializeField] private Button buyWorkshopButton;
    [SerializeField] private TextMeshProUGUI buyCostText;
    [SerializeField] private Button leftArrowButton;
    [SerializeField] private Button rightArrowButton;
    [SerializeField] private TextMeshProUGUI workshopTitleText;

    private List<Workshop> activeWorkshops = new List<Workshop>();
    private int currentIndex = 0;
    private Vector3 targetCameraPos;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    private void Start()
    {
        if (mainCamera == null) mainCamera = Camera.main;

        if (buyWorkshopButton != null) buyWorkshopButton.onClick.AddListener(BuyNextWorkshop);
        if (leftArrowButton != null) leftArrowButton.onClick.AddListener(ShowPreviousWorkshop);
        if (rightArrowButton != null) rightArrowButton.onClick.AddListener(ShowNextWorkshop);

        if (spawnPoints.Length > 0)
        {
            SpawnWorkshop(0);
        }

        UpdateTargetCameraPosition(true);
        RefreshUI();
    }

    private void Update()
    {
        if (mainCamera != null)
        {
            mainCamera.transform.position = Vector3.Lerp(
                mainCamera.transform.position,
                targetCameraPos,
                Time.deltaTime * cameraMoveSpeed
            );
        }
    }
    public void BuyNextWorkshop()
    {
        int nextIndex = activeWorkshops.Count;

        if (nextIndex >= spawnPoints.Length)
        {
            Debug.Log("[WorkshopManager] Досягнуто максимуму цехів!");
            return;
        }

        double cost = (nextIndex < workshopCosts.Length) ? workshopCosts[nextIndex] : 100000;

        if (EconomyManager.Instance != null && EconomyManager.Instance.TrySpendMoney(cost))
        {
            SpawnWorkshop(nextIndex);

            currentIndex = nextIndex;
            UpdateTargetCameraPosition(false);
            RefreshUI();
        }
    }

    public void ShowNextWorkshop()
    {
        Debug.Log("ShowNextWorkshop 1");
        if (currentIndex < activeWorkshops.Count - 1)
        {
            Debug.Log("ShowNextWorkshop 1");
            currentIndex++;
            UpdateTargetCameraPosition(false);
            RefreshUI();
        }
    }

    public void ShowPreviousWorkshop()
    {
        if (currentIndex > 0)
        {
            currentIndex--;
            UpdateTargetCameraPosition(false);
            RefreshUI();
        }
    }

    private void SpawnWorkshop(int index)
    {
        if (index < 0 || index >= spawnPoints.Length) return;

        Transform parentPoint = spawnPoints[index];
        ClearChildren(parentPoint);
        Workshop newWorkshop = Instantiate(workshopPrefab, parentPoint);
        newWorkshop.name = $"Workshop_{index + 1}";

        //newWorkshop.transform.localPosition = Vector3.zero;
        //newWorkshop.transform.localRotation = Quaternion.identity;

        activeWorkshops.Add(newWorkshop);
    }
    private void ClearChildren(Transform parent)
    {
        if (parent == null) return;

        foreach (Transform child in parent)
        {
            Destroy(child.gameObject);
        }
    }

    private void UpdateTargetCameraPosition(bool immediate)
    {
        if (activeWorkshops.Count == 0 || currentIndex >= activeWorkshops.Count) return;

        Vector3 workshopPos = activeWorkshops[currentIndex].transform.position;
        targetCameraPos = new Vector3(workshopPos.x, workshopPos.y + cameraOffsetY, mainCamera.transform.position.z);

        if (immediate && mainCamera != null)
        {
            mainCamera.transform.position = targetCameraPos;
        }
    }

    public void RefreshUI()
    {
        if (leftArrowButton != null) leftArrowButton.interactable = (currentIndex > 0);
        if (rightArrowButton != null) rightArrowButton.interactable = (currentIndex < activeWorkshops.Count - 1);

        if (workshopTitleText != null)
        {
            workshopTitleText.text = $"Цех {currentIndex + 1} / {activeWorkshops.Count}";
        }

        int nextIndex = activeWorkshops.Count;
        if (buyWorkshopButton != null)
        {
            if (nextIndex >= spawnPoints.Length)
            {
                buyWorkshopButton.gameObject.SetActive(false);
            }
            else
            {
                buyWorkshopButton.gameObject.SetActive(true);
                double nextCost = (nextIndex < workshopCosts.Length) ? workshopCosts[nextIndex] : 100000;

                if (buyCostText != null)
                {
                    buyCostText.text = $"Купити цех: ${FormatNumber(nextCost)}";
                }
            }
        }
    }

    private string FormatNumber(double number)
    {
        if (number >= 1_000_000_000) return (number / 1_000_000_000D).ToString("0.##") + "B";
        if (number >= 1_000_000) return (number / 1_000_000D).ToString("0.##") + "M";
        if (number >= 1_000) return (number / 1_000D).ToString("0.##") + "K";
        return number.ToString("0");
    }
}