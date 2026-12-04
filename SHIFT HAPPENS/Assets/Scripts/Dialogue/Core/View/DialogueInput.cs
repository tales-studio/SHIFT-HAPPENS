using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace ShiftHappens.Dialogue
{
    [DisallowMultipleComponent]
    public class DialogueInput : MonoBehaviour, IPointerClickHandler
    {
        [SerializeField] private InputActionReference advanceAction;

        public event Action AdvanceRequested;

        private void OnEnable()
        {
            advanceAction.action.performed += HandleAdvance;
        }

        private void OnDisable()
        {
            advanceAction.action.performed -= HandleAdvance;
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
