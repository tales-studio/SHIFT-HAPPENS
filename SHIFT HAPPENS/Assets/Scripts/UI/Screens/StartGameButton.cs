using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using ShiftHappens.Cutscenes;

[RequireComponent(typeof(Button))]
public class StartGameButton : MonoBehaviour
{
    [SerializeField] private Cutscene intro;
    [SerializeField] private SceneId scene = SceneId.Gameplay;

    private bool starting;

    private void Awake()
    {
        GetComponent<Button>().onClick.AddListener(StartGame);
    }

    private void StartGame()
    {
        if (starting || SceneServices.Loader.IsLoading) return;

        starting = true;
        StartCoroutine(StartRoutine());
    }

    private IEnumerator StartRoutine()
    {
        yield return CutsceneRunner.PlayOnce(intro);

        if (SceneServices.Loader.IsLoading)
        {
            starting = false;
            yield break;
        }

        SceneServices.Loader.Load(scene);
    }
}
