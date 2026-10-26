using System.Collections;
using UnityEngine;

public class ZekWorker : MonoBehaviour
{
    public enum WorkerState
    {
        Waiting,         // <--- НОВИЙ СТАН: Чекає команди
        MovingToTree,
        Chopping,
        MovingToStorage,
        Unloading
    }

    [Header("Точки взаємодії")]
    public Transform treePoint;       
    public Transform storagePoint;    

    [Header("Характеристики зека")]
    public float moveSpeed = 2.5f;    
    public float chopDuration = 2.0f; 
    public int woodCapacity = 5;      
    public int level = 1;

    [Header("Наглядач (Автоматизація)")]
    public bool hasGuard = false;     // Чи куплений наглядач для цієї доріжки

    [Header("Поточний стан")]
    public WorkerState currentState = WorkerState.Waiting; // За замовчуванням стоїть і чекає
    public int currentWoodCarried = 0;

    private SpriteRenderer spriteRenderer;

    void Start()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        
        // Якщо наглядача немає - чекаємо. Якщо є - одразу йдемо працювати
        currentState = hasGuard ? WorkerState.MovingToTree : WorkerState.Waiting;
    }

    void Update()
    {
        switch (currentState)
        {
            case WorkerState.Waiting:
                // Зек просто стоїть на складі і чекає натискання кнопки
                break;

            case WorkerState.MovingToTree:
                MoveTowards(treePoint.position, () =>
                {
                    StartCoroutine(ChopRoutine());
                });
                break;

            case WorkerState.MovingToStorage:
                MoveTowards(storagePoint.position, () =>
                {
                    StartCoroutine(UnloadRoutine());
                });
                break;

            case WorkerState.Chopping:
            case WorkerState.Unloading:
                break;
        }
    }

    // Цей метод ми викличемо при натисканні на кнопку "Працювати!"
    public void SendToWork()
    {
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
        {
            onReached?.Invoke();
        }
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

        ConveyorStorage storage = storagePoint.GetComponent<ConveyorStorage>();
        if (storage != null)
        {
            storage.ReceiveResources(currentWoodCarried);
        }

        currentWoodCarried = 0;

        // ГОЛОВНА ЛОГІКА АВТОМАТИЗАЦІЇ:
        // Якщо є наглядач - йдемо назад до дерева. Якщо немає - переходимо в режим очікування
        if (hasGuard)
        {
            currentState = WorkerState.MovingToTree;
        }
        else
        {
            currentState = WorkerState.Waiting;
        }
    }

    private void OnMouseDown()
    {
        if (ZekUpgradeUI.Instance != null)
        {
            ZekUpgradeUI.Instance.OpenPanel(this);
        }
    }
}