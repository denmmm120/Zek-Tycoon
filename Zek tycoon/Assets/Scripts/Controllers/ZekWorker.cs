using System.Collections;
using UnityEngine;

public class ZekWorker : MonoBehaviour
{
    public enum WorkerState
    {
        MovingToTree,
        Chopping,
        MovingToStorage,
        Unloading
    }

    [Header("Точки взаємодії")]
    public Transform treePoint;       // Об'єкт дерева
    public Transform storagePoint;    // Об'єкт складу/конвеєра

    [Header("Характеристики зека")]
    public float moveSpeed = 2.5f;    // Швидкість пересування
    public float chopDuration = 2.0f; // Скільки секунд рубає дерево
    public int woodCapacity = 5;      // Скільки деревини може нести за раз

    [Header("Поточний стан")]
    public WorkerState currentState = WorkerState.MovingToTree;
    public int currentWoodCarried = 0;

    private SpriteRenderer spriteRenderer;

    void Start()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        currentState = WorkerState.MovingToTree;
    }

    void Update()
    {
        switch (currentState)
        {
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

    private void MoveTowards(Vector3 targetPosition, System.Action onReached)
    {
        if (spriteRenderer != null)
        {
            if (targetPosition.x > transform.position.x)
                spriteRenderer.flipX = false;
            else if (targetPosition.x < transform.position.x)
                spriteRenderer.flipX = true;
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

        currentState = WorkerState.MovingToTree;
    }
}