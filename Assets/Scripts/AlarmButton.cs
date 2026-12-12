using UnityEngine;

/// <summary>Pulsador de alarma de incendio (misión).</summary>
public class AlarmButton : Interactable
{
    // Lámpara del pulsador.
    public Renderer lamp;
    // Solo se puede pulsar mientras todavía no suena la alarma.
    public override bool CanInteract(PlayerController p) { return GameManager.I.phase == GameManager.Phase.Normal; }
    // Texto que ve el jugador al mirarlo.
    public override string Prompt(PlayerController p) { return "E: Activar pulsador de alarma"; }
    // Al pulsar E da la alarma, avisando que la dio el jugador (misión cumplida, sin penalización).
    public override void Interact(PlayerController p) { GameManager.I.TriggerAlarm(true); }
}
