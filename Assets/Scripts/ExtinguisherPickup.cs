using UnityEngine;

/// <summary>Extintor en el suelo. Se recoge con E.</summary>
public class ExtinguisherPickup : Interactable
{
    // Se puede recoger si no tiene uno, o si el que tiene ya está vacío (se cambia por este).
    public override bool CanInteract(PlayerController p) { return !p.hasExtinguisher || p.extCharge <= 0f; }
    // Texto al mirarlo.
    public override string Prompt(PlayerController p) { return p.hasExtinguisher ? "E: Cambiar tu extintor vacío por este" : "E: Recoger extintor"; }
    // Al pulsar E se lo da al jugador, suena un pitido y desaparece del suelo.
    public override void Interact(PlayerController p) { p.GiveExtinguisher(); Fx.PlayBeep(transform.position, 600f); Destroy(gameObject); }
}
