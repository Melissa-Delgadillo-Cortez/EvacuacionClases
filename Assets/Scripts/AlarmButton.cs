using UnityEngine;

/// <summary>Pulsador de alarma de incendio (misión).</summary>
public class AlarmButton : Interactable
{
    public Renderer lamp;
    public override bool CanInteract(PlayerController p) { return GameManager.I.phase == GameManager.Phase.Normal; }
    public override string Prompt(PlayerController p) { return "E: Activar pulsador de alarma"; }
    public override void Interact(PlayerController p) { GameManager.I.TriggerAlarm(true); }
}
