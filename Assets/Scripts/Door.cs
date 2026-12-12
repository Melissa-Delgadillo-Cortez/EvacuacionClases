using UnityEngine;

/// <summary>Puerta que se abre/cierra con E. Las personas la abren solas al pasar.</summary>
public class Door : Interactable
{
    public Transform leaf;
    public bool startOpen = true, fireDoor;
    public string roomName = "";
    bool open; float cur;
    public bool IsClosed { get { return !open; } }

    void Start() { open = startOpen; cur = open ? 100f : 0f; Apply(); }

    void Apply() { if (leaf != null) leaf.localRotation = Quaternion.Euler(0, cur, 0); }

    void Update()
    {
        float tgt = open ? 100f : 0f;
        if (Mathf.Abs(cur - tgt) > 0.01f) { cur = Mathf.MoveTowards(cur, tgt, 240f * Time.deltaTime); Apply(); }
    }

    public override string Prompt(PlayerController p) { return open ? "E: Cerrar puerta" : "E: Abrir puerta"; }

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
