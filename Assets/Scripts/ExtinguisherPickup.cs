using UnityEngine;

/// <summary>Extintor en el suelo. Se recoge con E.</summary>
public class ExtinguisherPickup : Interactable
{
    public override bool CanInteract(PlayerController p) { return !p.hasExtinguisher; }
    public override string Prompt(PlayerController p) { return "E: Recoger extintor"; }
    public override void Interact(PlayerController p) { p.GiveExtinguisher(); Fx.PlayBeep(transform.position, 600f); Destroy(gameObject); }
}
