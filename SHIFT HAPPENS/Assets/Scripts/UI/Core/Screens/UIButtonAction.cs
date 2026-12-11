using UnityEngine;
using UnityEngine.UI;

namespace ShiftHappens.UI
{
    [RequireComponent(typeof(Button))]
    public abstract class UIButtonAction : MonoBehaviour
    {
        private Button button;

        protected Button Button => button != null ? button : (button = GetComponent<Button>());

        protected virtual void Awake()
        {
            button = GetComponent<Button>();
            button.onClick.AddListener(Execute);
        }

        protected virtual void OnDestroy()
        {
            if (button != null) button.onClick.RemoveListener(Execute);
        }

        protected abstract void Execute();
    }
}
