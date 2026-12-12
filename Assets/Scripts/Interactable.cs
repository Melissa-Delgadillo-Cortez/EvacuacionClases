using UnityEngine;

/// <summary>Base de todo lo que el jugador puede usar con la tecla E.</summary>
public abstract class Interactable : MonoBehaviour
{
    // Texto que se muestra al mirar el objeto (por ejemplo 'E: Abrir puerta').
    public virtual string Prompt(PlayerController p) { return ""; }
    // Si ahora se puede usar. Por defecto sí.
    public virtual bool CanInteract(PlayerController p) { return true; }
    // Qué pasa al pulsar E: cada objeto lo define.
    public abstract void Interact(PlayerController p);
}
