using UnityEngine;
using UnityEngine.UI;
using ShiftHappens.Input;

[DisallowMultipleComponent]
[RequireComponent(typeof(Button))]
public class ResetBindingsButton : MonoBehaviour
{
    private void Awake()
    {
        GetComponent<Button>().onClick.AddListener(ResetBindings);
    }

    private void ResetBindings()
    {
        InputServices.Bindings.ResetAll();
    }
}
