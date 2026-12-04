using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using ShiftHappens.Input;

namespace ShiftHappens.Dialogue
{
    [DisallowMultipleComponent]
    public class DialogueInput : MonoBehaviour, IPointerClickHandler
    {
        [SerializeField] private InputActionReference advanceAction;

        public event Action AdvanceRequested;

        private void OnEnable()
        {
            advanceAction.AddPerformed(HandleAdvance);
        }

        private void OnDisable()
        {
            advanceAction.RemovePerformed(HandleAdvance);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left) AdvanceRequested?.Invoke();
        }

        private void HandleAdvance(InputAction.CallbackContext context)
        {
            AdvanceRequested?.Invoke();
        }
    }
}
