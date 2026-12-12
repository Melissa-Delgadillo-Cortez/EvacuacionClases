using UnityEngine;

/// <summary>Hace que un cartel (TextMesh) mire siempre a la cámara.</summary>
public class FaceCamera : MonoBehaviour
{
    // Cada cuadro gira el cartel para que siempre quede de cara al jugador.
    void LateUpdate()
    {
        Camera c = Camera.main;
        if (c == null) return;
        transform.rotation = Quaternion.LookRotation(transform.position - c.transform.position, Vector3.up);
    }
}
