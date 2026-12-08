using ShiftHappens.Locations.Unity;
using Unity.Cinemachine;
using UnityEngine;

[DisallowMultipleComponent]
public class CameraShots : MonoBehaviour
{
    private CinemachineCamera active;

    public void Show(CinemachineCamera shot)
    {
        if (active == shot) return;

        if (active != null) active.gameObject.SetActive(false);
        active = shot;
        if (active != null) active.gameObject.SetActive(true);

        UpdatePreview();
        ResetBrain();
    }

    public void Clear() => Show(null);

    private void OnDisable() => Clear();

    private void UpdatePreview()
    {
        if (active != null) LocationPreview.Show(active.transform.position);
        else LocationPreview.Clear();
    }

    private static void ResetBrain()
    {
        Camera main = Camera.main;
        CinemachineBrain brain = main != null ? main.GetComponent<CinemachineBrain>() : null;
        if (brain != null) brain.ResetState();
    }
}
