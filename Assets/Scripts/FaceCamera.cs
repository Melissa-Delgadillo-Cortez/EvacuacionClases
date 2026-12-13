using UnityEngine;

// el cartel siempre mira a la cámara
public class FaceCamera : MonoBehaviour
{
    void LateUpdate()
    {
        Camera c = Camera.main;
        if (c == null) return;
        transform.rotation = Quaternion.LookRotation(transform.position - c.transform.position, Vector3.up);
    }
}
