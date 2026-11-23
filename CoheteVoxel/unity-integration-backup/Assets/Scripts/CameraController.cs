using UnityEngine;

public class CameraController : MonoBehaviour
{
    [SerializeField] private Transform objetivo;
    [SerializeField] private Vector3 offset = new(0, 3, -10);

    void LateUpdate()
    {
        transform.position = objetivo.position + offset;
    }
}
