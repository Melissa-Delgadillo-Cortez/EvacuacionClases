using UnityEngine;

// base de todo lo que se usa con E
public abstract class Interactable : MonoBehaviour
{
    public virtual string Prompt(PlayerController p) { return ""; }
    public virtual bool CanInteract(PlayerController p) { return true; }
    public abstract void Interact(PlayerController p);
}
