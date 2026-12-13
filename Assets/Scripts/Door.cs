using UnityEngine;

// puerta con E, los npc la abren solos al pasar
public class Door : Interactable
{
    public Transform leaf;
    // fireDoor: puerta del aula en llamas, cerrarla cumple una mision
    public bool startOpen = true, fireDoor;
    public string roomName = "";
    bool open; float cur; bool wasMoving;
    public bool IsClosed { get { return !open; } }

    void Start() { open = startOpen; cur = open ? 100f : 0f; Apply(); }

    void Apply() { if (leaf != null) leaf.localRotation = Quaternion.Euler(0, cur, 0); }

    void Update()
    {
        float tgt = open ? 100f : 0f;
        if (Mathf.Abs(cur - tgt) > 0.01f) { cur = Mathf.MoveTowards(cur, tgt, 240f * Time.deltaTime); Apply(); wasMoving = true; }
        else if (wasMoving) { wasMoving = false; if (!open && Time.timeSinceLevelLoad > 1f) Fx.PlayAt(Fx.Slam(), leaf != null ? leaf.position : transform.position, 1f); }
    }

    public override string Prompt(PlayerController p) { return open ? "E: Cerrar puerta" : "E: Abrir puerta"; }

    // si es la del aula en llamas y se cierra con el fuego prendido, cumple la mision
    public override void Interact(PlayerController p)
    {
        open = !open;
        if (!open && fireDoor && GameManager.I != null && FireManager.I != null && FireManager.I.started)
        {
            GameManager.I.CompleteMission("puerta");
            Hud.I.Msg("Cerraste la puerta: el humo ya no sale al pasillo.", 4f);
        }
    }

    void OnTriggerStay(Collider o)
    {
        if (!open && o.GetComponentInParent<NpcAgent>() != null) open = true;
    }
}
