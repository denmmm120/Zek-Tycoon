using UnityEngine;

public class CameraController : MonoBehaviour
{
    private Vector3 dragOrigin;

    [Header("Movement Settings")]
    [SerializeField] private float cameraMoveSpeed = 5f;
    [SerializeField] private float cameraOffsetY = 0f;

    [Header("Vertical Scroll Limits")]
    public float minY = -10f;
    public float maxY = 0f;

    private Vector3 targetPosition;
    private bool isMovingToTarget = false;
    private bool isDragging = false;
    private Camera cam;

    private void Start()
    {
        cam = Camera.main;
        targetPosition = transform.position;
    }

    // Карту не тягнемо, якщо палець на кнопці / панелі / повзунку або відкриті налаштування
    private static bool IsDragBlocked()
    {
        // Затемнення туторіалу закриває весь екран, але скролити крізь нього можна
        return SettingsUI.IsOpen || PointerUtil.IsOverUI(PointerUtil.ScreenPosition, TutorialManager.OverlayRoot);
    }

    void Update()
    {
        if (cam == null) return;

        // Не тягнемо камеру, якщо палець почав рух на кнопці/панелі
        if (Input.GetMouseButtonDown(0))
        {
            isDragging = !IsDragBlocked();
            if (isDragging)
            {
                isMovingToTarget = false;
                dragOrigin = cam.ScreenToWorldPoint(Input.mousePosition);
            }
        }
        if (Input.GetMouseButtonUp(0) || SettingsUI.IsOpen) isDragging = false;

        if (isDragging && Input.GetMouseButton(0))
        {
            Vector3 currentMousePos = cam.ScreenToWorldPoint(Input.mousePosition);
            Vector3 difference = dragOrigin - currentMousePos;

            Vector3 newPosition = transform.position;
            newPosition.y += difference.y;

            newPosition.y = Mathf.Clamp(newPosition.y, minY, maxY);

            newPosition.x = targetPosition.x;
            newPosition.z = transform.position.z;

            transform.position = newPosition;

            dragOrigin = cam.ScreenToWorldPoint(Input.mousePosition);
            targetPosition = transform.position;
        }
        else if (isMovingToTarget)
        {
            transform.position = Vector3.Lerp(
                transform.position,
                targetPosition,
                Time.deltaTime * cameraMoveSpeed
            );

            if (Vector3.Distance(transform.position, targetPosition) < 0.01f)
            {
                transform.position = targetPosition;
                isMovingToTarget = false;
            }
        }
    }

    public void MoveToPosition(Vector3 worldPosition, bool immediate)
    {
        targetPosition = new Vector3(worldPosition.x, worldPosition.y + cameraOffsetY, transform.position.z);

        targetPosition.y = Mathf.Clamp(targetPosition.y, minY, maxY);

        if (immediate)
        {
            transform.position = targetPosition;
            isMovingToTarget = false;
        }
        else
        {
            isMovingToTarget = true;
        }
    }
}