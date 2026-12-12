using UnityEngine;

/// <summary>Extintor en el suelo. Se recoge con E.</summary>
public class ExtinguisherPickup : Interactable
{
    // Solo se puede recoger si no tiene ya uno.
    public override bool CanInteract(PlayerController p) { return !p.hasExtinguisher; }
    // Texto al mirarlo.
    public override string Prompt(PlayerController p) { return "E: Recoger extintor"; }
    // Al pulsar E se lo da al jugador, suena un pitido y desaparece del suelo.
    public override void Interact(PlayerController p) { p.GiveExtinguisher(); Fx.PlayBeep(transform.position, 600f); Destroy(gameObject); }
}
