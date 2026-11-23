using UnityEngine;

/// <summary>
/// Камера в'язниці.
/// - Гравець перетягує пальцем / мишею — камера прокручується лише по вертикалі в межах minY..maxY.
/// - WorkshopManager викликає MoveToPosition, коли гравець перемикає цех (камера плавно переїжджає по X).
/// - TutorialManager викликає FocusOnY, щоб показати потрібну кнопку.
/// Перетягування не починається над UI (кнопки, вікна, налаштування, затемнення туторіалу).
/// Висить на Main Camera у сценах в'язниць.
/// </summary>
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
        CancelClickOnDrag.AttachToAllWorldCanvases();
        CancelClickOnDrag.ApplyDragThreshold();
    }
    private static bool IsDragBlocked()
    {
        return SettingsUI.IsOpen || PointerUtil.IsOverScreenUI(PointerUtil.ScreenPosition, TutorialManager.OverlayRoot);
    }

    void Update()
    {
        if (cam == null) return;

        if (PointerUtil.PressedThisFrame)
        {
            isDragging = !IsDragBlocked();
            if (isDragging)
            {
                isMovingToTarget = false;
                dragOrigin = cam.ScreenToWorldPoint(PointerUtil.ScreenPosition);
            }
        }
        if (PointerUtil.ReleasedThisFrame || SettingsUI.IsOpen) isDragging = false;

        if (isDragging && PointerUtil.IsPressed)
        {
            Vector3 currentMousePos = cam.ScreenToWorldPoint(PointerUtil.ScreenPosition);
            Vector3 difference = dragOrigin - currentMousePos;

            Vector3 newPosition = transform.position;
            newPosition.y += difference.y;

            newPosition.y = Mathf.Clamp(newPosition.y, minY, maxY);

            newPosition.x = targetPosition.x;
            newPosition.z = transform.position.z;

            transform.position = newPosition;

            dragOrigin = cam.ScreenToWorldPoint(PointerUtil.ScreenPosition);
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

    public void FocusOnY(float worldY)
    {
        Camera view = cam != null ? cam : Camera.main;
        if (view != null && view.orthographic)
        {
            float halfHeight = view.orthographicSize;
            float margin = halfHeight * 0.3f;
            float centerY = isMovingToTarget ? targetPosition.y : transform.position.y;
            if (worldY > centerY - halfHeight + margin && worldY < centerY + halfHeight - margin) return;
        }

        targetPosition = new Vector3(targetPosition.x, Mathf.Clamp(worldY, minY, maxY), transform.position.z);
        isMovingToTarget = true;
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
