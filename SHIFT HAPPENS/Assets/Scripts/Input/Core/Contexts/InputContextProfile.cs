using UnityEngine;
using UnityEngine.InputSystem;

namespace ShiftHappens.Input
{
    [CreateAssetMenu(fileName = "InputContextProfile", menuName = "Shift Happens/Input Context Profile")]
    public class InputContextProfile : ScriptableObject
    {
        [SerializeField] private bool allowAll;
        [SerializeField] private string[] maps = new string[0];
        [SerializeField] private InputActionReference[] actions = new InputActionReference[0];
        [SerializeField] private bool blocksUI;

        public bool BlocksUI => blocksUI;

        public bool Allows(InputAction action) => allowAll || InMaps(action) || InActions(action);

        private bool InMaps(InputAction action)
        {
            if (action.actionMap == null) return false;

            foreach (string map in maps)
                if (map == action.actionMap.name) return true;

            return false;
        }

        private bool InActions(InputAction action)
        {
            foreach (InputActionReference reference in actions)
                if (reference != null && reference.action != null && reference.action.id == action.id) return true;

            return false;
        }
    }
}
