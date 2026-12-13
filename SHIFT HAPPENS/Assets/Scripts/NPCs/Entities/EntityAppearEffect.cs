using System;
using UnityEngine;

// Efecto que se reproduce cuando una entidad aparece o desaparece (la "vaina"
// que crece y se cierra). Es un prefab con SpriteRenderer + Animator; el clip
// llama con Animation Events a OnReveal (vaina al máximo) y OnFinished (final).
// Lo instancia EntityBrain como hijo de la entidad, que no se mueve hasta que acaba.
[RequireComponent(typeof(SpriteRenderer))]
public class EntityAppearEffect : MonoBehaviour
{
    private const float Timeout = 2f; // por si los Animation Events no saltaran

    private Action onReveal;
    private float age;

    public static EntityAppearEffect Spawn(EntityAppearEffect prefab, Vector3 position,
                                           Transform parent, SpriteRenderer reference, Action onReveal)
    {
        EntityAppearEffect effect = Instantiate(prefab, position, Quaternion.identity);
        effect.transform.SetParent(parent, true); // conserva su tamaño en el mundo
        effect.onReveal = onReveal;

        if (reference != null)
        {
            // Mismo orden que la entidad pero por delante de ella, con la misma iluminación 2D
            SpriteRenderer renderer = effect.GetComponent<SpriteRenderer>();
            renderer.sortingLayerID = reference.sortingLayerID;
            renderer.sortingOrder = reference.sortingOrder + 1;
            renderer.sharedMaterial = reference.sharedMaterial;
        }
        return effect;
    }

    // Se congela junto con la entidad
    public void SetPaused(bool paused)
    {
        if (TryGetComponent(out Animator animator)) animator.speed = paused ? 0f : 1f;
        enabled = !paused;
    }

    private void Update()
    {
        age += Time.deltaTime;
        if (age >= Timeout) OnFinished();
    }

    // Animation Event
    public void OnReveal()
    {
        Action callback = onReveal;
        onReveal = null;
        callback?.Invoke();
    }

    // Animation Event
    public void OnFinished()
    {
        OnReveal(); // por si acaso no hubiera saltado el otro evento
        enabled = false;
        Destroy(gameObject);
    }

    // La entidad se va antes de acabar el efecto: se quita sin avisarla
    public void Cancel()
    {
        onReveal = null;
        Destroy(gameObject);
    }
}
