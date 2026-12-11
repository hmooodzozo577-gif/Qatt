using System.Collections.Generic;
using UnityEngine;

// Add the Collider2D (trigger) to the GameObject before adding a subclass of this component.
[RequireComponent(typeof(Collider2D))]
public abstract class Interactable : MonoBehaviour
{
    // Every enabled interactable (InteractionPrompt looks for the one nearest to the player).
    public static readonly List<Interactable> All = new List<Interactable>();

    public string displayName = "";   // Arabic; NPCs show it as the dialog speaker
    public Transform interactPoint;   // optional: where the player stands

    public float InteractX => interactPoint ? interactPoint.position.x : transform.position.x;

    protected virtual void OnEnable() { if (!All.Contains(this)) All.Add(this); }
    protected virtual void OnDisable() { All.Remove(this); }

    // False while the story has not made this usable yet: no bubble, no hand cursor, no click.
    public virtual bool Available => true;

    // How far (in x) a player standing at px is from being able to use this. 0 or less = right in front of it.
    public virtual float ReachDistance(float px) => Mathf.Abs(px - InteractX);

    public abstract void Interact(ItemId usedItem);
}
