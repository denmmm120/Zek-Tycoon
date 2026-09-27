using UnityEngine;

public class CameraController : MonoBehaviour
{
    private Vector3 dragOrigin;
    public float minY = -15f; 
    public float maxY = 0f;  

    void Update()
    {
        if (Input.GetMouseButtonDown(0))
        {
            dragOrigin = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        }

        if (Input.GetMouseButton(0))
        {
            Vector3 difference = dragOrigin - Camera.main.ScreenToWorldPoint(Input.mousePosition);
            Vector3 newPosition = transform.position + difference;
            
            newPosition.y = Mathf.Clamp(newPosition.y, minY, maxY);
            newPosition.x = transform.position.x; 
            newPosition.z = transform.position.z;

            transform.position = newPosition;
        }
    }
}