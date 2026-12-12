using UnityEngine;

/// <summary>Base de todo lo que el jugador puede usar con la tecla E.</summary>
public abstract class Interactable : MonoBehaviour
{
    public virtual string Prompt(PlayerController p) { return ""; }
    public virtual bool CanInteract(PlayerController p) { return true; }
    public abstract void Interact(PlayerController p);
}
