using UnityEngine;

/// <summary>Zona del patio (punto de encuentro). Recibe jugador y personas evacuadas.</summary>
[RequireComponent(typeof(BoxCollider))]
public class AssemblyPoint : MonoBehaviour
{
    // Acceso global al punto de encuentro.
    public static AssemblyPoint I;
    // Se registra y su zona funciona como disparador (no bloquea el paso).
    void Awake() { I = this; GetComponent<BoxCollider>().isTrigger = true; }

    // Da a cada persona un lugar propio dentro del patio para que no se amontonen (a partir de un número fijo).
    public Vector3 SpotFor(int id)
    {
        BoxCollider b = GetComponent<BoxCollider>();
        System.Random r = new System.Random(id);
        float x = (float)(r.NextDouble() - 0.5) * b.size.x * 0.8f, z = (float)(r.NextDouble() - 0.5) * b.size.z * 0.8f;
        return transform.TransformPoint(new Vector3(x, -b.size.y / 2f + 0.1f, z) + b.center);
    }

    // Quien entra a la zona: si es el jugador, termina el recorrido; si es una persona que evacuaba o seguía, queda a salvo.
    void OnTriggerStay(Collider o)
    {
        if (o.GetComponentInParent<PlayerController>() != null) { if (GameManager.I != null) GameManager.I.PlayerArrived(); return; }
        NpcAgent n = o.GetComponentInParent<NpcAgent>();
        if (n != null && n.state != NpcAgent.St.Waiting && n.state != NpcAgent.St.Routine && n.state != NpcAgent.St.Idle) n.SetSafe();
    }
}
