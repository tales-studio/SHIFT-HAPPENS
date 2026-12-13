using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Pantalla de jumpscare: cuando una entidad (o la Sombra) atrapa a Ramón,
// reproduce su clip de jumpscare a pantalla completa, por encima de todo.
//
// Es el prefab Resources/UI/JumpscareScreen (Canvas + Animator), que se instancia
// solo al arrancar el juego (no hay que ponerlo en ninguna escena). Cada entidad
// decide su clip con el campo "Jumpscare" de su prefab (EntityBrain / ShadowBrain).
// Los clips animan el sprite del Image "Frame".
public class JumpscareScreen : MonoBehaviour
{
    private const string PrefabPath = "UI/JumpscareScreen";
    private const float FadeOutDuration = 0.2f;
    private const float PunchScale = 1.12f;     // "golpe" de zoom al aparecer
    private const float PunchDuration = 0.12f;
    private static readonly int PlayState = Animator.StringToHash("Jumpscare");

    [SerializeField] private Canvas canvas;
    [SerializeField] private CanvasGroup group;
    [SerializeField] private Image frameImage;
    [SerializeField] private Animator animator;

    [Tooltip("Clip que tiene puesto el estado del controller; se sustituye por el de cada entidad.")]
    [SerializeField] private AnimationClip placeholderClip;

    public static JumpscareScreen Instance { get; private set; }
    public static bool IsPlaying => Instance != null && Instance.routine != null;

    // true al empezar, false al terminar (por si algo quiere pausar el juego, el HUD, etc.)
    public static event Action<bool> PlayingChanged;

    private AnimatorOverrideController overrides;
    private Coroutine routine;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        if (Instance != null) return;
        JumpscareScreen prefab = Resources.Load<JumpscareScreen>(PrefabPath);
        if (prefab == null)
        {
            Debug.LogWarning("Falta el prefab Resources/" + PrefabPath + ": no habrá jumpscares.");
            return;
        }
        DontDestroyOnLoad(Instantiate(prefab).gameObject);
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        overrides = new AnimatorOverrideController(animator.runtimeAnimatorController);
        animator.runtimeAnimatorController = overrides;
        animator.updateMode = AnimatorUpdateMode.UnscaledTime; // funciona en pausa
        Hide();
    }

    private void OnEnable()
    {
        EntityBrain.OnPlayerCaught += HandleEntityCaught;
        ShadowBrain.OnPlayerCaught += HandleShadowCaught;
    }

    private void OnDisable()
    {
        EntityBrain.OnPlayerCaught -= HandleEntityCaught;
        ShadowBrain.OnPlayerCaught -= HandleShadowCaught;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void HandleEntityCaught(EntityBrain entity)
    {
        if (entity != null) Play(entity.Jumpscare, true);
    }

    // La Sombra ya reproduce su propio sonido de susto
    private void HandleShadowCaught(ShadowBrain shadow)
    {
        if (shadow != null) Play(shadow.Jumpscare, false);
    }

    // Reproduce un jumpscare. Si ya había uno, lo sustituye.
    public void Play(AnimationClip clip, bool playSound = true)
    {
        if (clip == null || Instance != this) return;

        bool wasPlaying = routine != null;
        if (wasPlaying) StopCoroutine(routine);
        routine = StartCoroutine(PlayRoutine(clip));

        if (playSound) AudioServices.Sfx.Play(SoundId.Jumpscare);
        if (!wasPlaying) PlayingChanged?.Invoke(true);
    }

    public void Stop()
    {
        if (routine == null) return;
        StopCoroutine(routine);
        routine = null;
        Hide();
        PlayingChanged?.Invoke(false);
    }

    private IEnumerator PlayRoutine(AnimationClip clip)
    {
        canvas.enabled = true;
        group.alpha = 1f;

        overrides[placeholderClip] = clip;
        animator.enabled = true;
        animator.Play(PlayState, 0, 0f);
        animator.Update(0f);

        for (float time = 0f; time < clip.length; time += Time.unscaledDeltaTime)
        {
            float punch = Mathf.Clamp01(time / PunchDuration);
            frameImage.rectTransform.localScale = Vector3.one * Mathf.Lerp(PunchScale, 1f, 1f - (1f - punch) * (1f - punch));
            yield return null;
        }

        // Fundido de salida
        for (float t = 0f; t < FadeOutDuration; t += Time.unscaledDeltaTime)
        {
            group.alpha = 1f - t / FadeOutDuration;
            yield return null;
        }

        routine = null;
        Hide();
        PlayingChanged?.Invoke(false);
    }

    private void Hide()
    {
        group.alpha = 0f;
        canvas.enabled = false;
        animator.enabled = false;
    }
}
