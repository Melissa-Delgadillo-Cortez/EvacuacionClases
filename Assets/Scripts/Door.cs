using UnityEngine;

/// <summary>Puerta que se abre/cierra con E. Las personas la abren solas al pasar.</summary>
public class Door : Interactable
{
    // La hoja de la puerta (la parte que gira).
    public Transform leaf;
    // startOpen: si empieza abierta. fireDoor: es la puerta del aula en llamas (cerrarla cumple una misión).
    public bool startOpen = true, fireDoor;
    public string roomName = "";
    // Estado (abierta/cerrada) y ángulo actual de la hoja (0 a 100 grados).
    bool open; float cur; bool wasMoving;
    // Otros scripts (humo, fuego) preguntan si está cerrada.
    public bool IsClosed { get { return !open; } }

    // Al empezar toma su estado inicial y coloca la hoja.
    void Start() { open = startOpen; cur = open ? 100f : 0f; Apply(); }

    // Gira la hoja al ángulo actual.
    void Apply() { if (leaf != null) leaf.localRotation = Quaternion.Euler(0, cur, 0); }

    // Anima la apertura/cierre: el ángulo se acerca poco a poco al objetivo.
    void Update()
    {
        float tgt = open ? 100f : 0f;
        if (Mathf.Abs(cur - tgt) > 0.01f) { cur = Mathf.MoveTowards(cur, tgt, 240f * Time.deltaTime); Apply(); wasMoving = true; }
        else if (wasMoving) { wasMoving = false; if (!open && Time.timeSinceLevelLoad > 1f) Fx.PlayAt(Fx.Slam(), leaf != null ? leaf.position : transform.position, 1f); }
    }

    // Texto al mirarla: abrir o cerrar según su estado.
    public override string Prompt(PlayerController p) { return open ? "E: Cerrar puerta" : "E: Abrir puerta"; }

    // Al pulsar E alterna abierta/cerrada. Si es la puerta del aula en llamas y se cierra con el fuego ya encendido, cumple la misión.
    public override void Interact(PlayerController p)
    {
        open = !open;
        if (!open && fireDoor && GameManager.I != null && FireManager.I != null && FireManager.I.started)
        {
            GameManager.I.CompleteMission("puerta");
            Hud.I.Msg("Cerraste la puerta: el humo ya no sale al pasillo.", 4f);
        }
    }

    // Las personas abren solas la puerta cerrada al pasar por ella.
    void OnTriggerStay(Collider o)
    {
        if (!open && o.GetComponentInParent<NpcAgent>() != null) open = true;
    }
}
