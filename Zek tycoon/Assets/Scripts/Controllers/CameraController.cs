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

    private void Start()
    {
        targetPosition = transform.position;
    }

    void Update()
    {
        if (Input.GetMouseButtonDown(0))
        {
            isMovingToTarget = false;
            dragOrigin = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        }

        if (Input.GetMouseButton(0))
        {
            Vector3 currentMousePos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            Vector3 difference = dragOrigin - currentMousePos;

            Vector3 newPosition = transform.position;
            newPosition.y += difference.y;

            newPosition.y = Mathf.Clamp(newPosition.y, minY, maxY);

            newPosition.x = targetPosition.x;
            newPosition.z = transform.position.z;

            transform.position = newPosition;

            dragOrigin = Camera.main.ScreenToWorldPoint(Input.mousePosition);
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