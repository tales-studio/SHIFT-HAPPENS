using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ShiftHappens.UI
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Selectable))]
    public class UISoundEmitter : MonoBehaviour, IPointerEnterHandler, ISelectHandler, IPointerClickHandler, ISubmitHandler
    {
        [SerializeField] private UISoundCue selectCue = UISoundCue.Select;
        [SerializeField] private UISoundCue confirmCue = UISoundCue.Confirm;

        private Selectable selectable;

        private bool CanPlay => selectable != null && selectable.IsInteractable();

        private void Awake()
        {
            selectable = GetComponent<Selectable>();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (CanPlay) UISoundServices.Play(selectCue);
        }

        public void OnSelect(BaseEventData eventData)
        {
            if (CanPlay && !(eventData is PointerEventData)) UISoundServices.Play(selectCue);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (CanPlay && eventData.button == PointerEventData.InputButton.Left) UISoundServices.Play(confirmCue);
        }

        public void OnSubmit(BaseEventData eventData)
        {
            if (CanPlay) UISoundServices.Play(confirmCue);
        }
    }
}
