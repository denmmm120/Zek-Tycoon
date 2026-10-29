using System.Collections;
using UnityEngine;

public class ZekWorker : MonoBehaviour
{
    public enum WorkerState
    {
        Waiting,         // Новий стан очікування
        MovingToTree,
        Chopping,
        MovingToStorage,
        Unloading
    }

    [Header("Точки взаємодії")]
    public Transform treePoint;       
    public Transform storagePoint;    

    [Header("Характеристики")]
    public int level = 1;
    public float moveSpeed = 2.5f;    
    public float chopDuration = 2.0f; 
    [Header("Наглядач (Автоматизація)")]
    public int woodCapacity = 5;   
    public bool hasGuard = false;   

    public WorkerState currentState = WorkerState.Waiting;
    public int currentWoodCarried = 0;

    private SpriteRenderer spriteRenderer;


    void Start()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        currentState = WorkerState.Waiting;
    }

    void Update()
    {
        switch (currentState)
        {
            case WorkerState.Waiting:
                // Нічого не робить, стоїть на складі
                break;
            case WorkerState.MovingToTree:
                MoveTowards(treePoint.position, () => { StartCoroutine(ChopRoutine()); });
                break;
            case WorkerState.MovingToStorage:
                MoveTowards(storagePoint.position, () => { StartCoroutine(UnloadRoutine()); });
                break;
            case WorkerState.Chopping:
            case WorkerState.Unloading:
                break;
        }
    }

    // Метод для виклику з кнопки або наглядача
    public void SendToWork()
    {
        // Зек піде працювати ТІЛЬКИ якщо він зараз стоїть і чекає
        if (currentState == WorkerState.Waiting)
        {
            currentState = WorkerState.MovingToTree;
        }
    }

    private void MoveTowards(Vector3 targetPosition, System.Action onReached)
    {
        if (spriteRenderer != null)
        {
            if (targetPosition.x > transform.position.x) spriteRenderer.flipX = false;
            else if (targetPosition.x < transform.position.x) spriteRenderer.flipX = true;
        }

        transform.position = Vector2.MoveTowards(transform.position, targetPosition, moveSpeed * Time.deltaTime);

        if (Vector2.Distance(transform.position, targetPosition) <= 0.1f)
            onReached?.Invoke();
    }

    private IEnumerator ChopRoutine()
    {
        currentState = WorkerState.Chopping;
        yield return new WaitForSeconds(chopDuration);
        currentWoodCarried = woodCapacity;
        currentState = WorkerState.MovingToStorage;
    }

    private IEnumerator UnloadRoutine()
    {
        currentState = WorkerState.Unloading;
        yield return new WaitForSeconds(0.5f);

        // Нараховуємо гроші через ваш ConveyorStorage
        ConveyorStorage storage = storagePoint.GetComponent<ConveyorStorage>();
        if (storage != null) storage.ReceiveResources(currentWoodCarried);

        currentWoodCarried = 0;
        
        // Зек зробив коло і зупиняється. 
        // Якщо є наглядач, він миттєво відправить його назад у наступному кадрі!
        currentState = WorkerState.Waiting;
    }

    private void OnMouseDown()
    {
        // Передаємо цього конкретного зека в глобальне меню прокачки
        if (ZekUpgradeUI.Instance != null)
        {
            ZekUpgradeUI.Instance.OpenPanel(this);
        }
    }
}