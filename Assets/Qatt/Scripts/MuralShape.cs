using UnityEngine;

// Add the SpriteRenderer and the Collider2D before this component.
[RequireComponent(typeof(SpriteRenderer), typeof(Collider2D))]
public class MuralShape : MonoBehaviour
{
    public PigmentColor target;
    [HideInInspector] public MuralPuzzle Puzzle;
    public bool Done { get; set; }
    public SpriteRenderer Renderer => GetComponent<SpriteRenderer>();
}
