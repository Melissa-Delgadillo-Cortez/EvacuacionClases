using UnityEngine;

// extintor en el suelo, se recoge con E
public class ExtinguisherPickup : Interactable
{
    // si el que tiene esta vacio, lo cambia por este
    public override bool CanInteract(PlayerController p) { return !p.hasExtinguisher || p.extCharge <= 0f; }
    public override string Prompt(PlayerController p) { return p.hasExtinguisher ? "E: Cambiar tu extintor vacío por este" : "E: Recoger extintor"; }
    public override void Interact(PlayerController p) { p.GiveExtinguisher(); Fx.PlayBeep(transform.position, 600f); Destroy(gameObject); }
}
