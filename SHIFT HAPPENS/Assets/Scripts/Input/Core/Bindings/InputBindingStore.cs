using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ShiftHappens.Input
{
    [DisallowMultipleComponent]
    public class InputBindingStore : MonoBehaviour, IInputBindings
    {
        [SerializeField] private InputActionAsset actions;
        [SerializeField] private string saveKey = "InputBindings";
        [SerializeField] private string bindingGroup = "Keyboard&Mouse";
        [SerializeField] private string controlPath = "<Keyboard>";
        [SerializeField] private string cancelPath = "<Keyboard>/escape";
        [SerializeField] private string[] conflictMaps = new string[0];
        [SerializeField] private InputContextProfile rebindingProfile;
        [SerializeField, Min(0f)] private float matchDelay = 0.1f;

        private InputActionRebindingExtensions.RebindingOperation operation;
        private Coroutine startRoutine;
        private Action onFinished;

        public bool IsRebinding => operation != null || startRoutine != null;

        private void Awake()
        {
            Load();
            InputServices.RegisterBindings(this);
        }

        private void OnDestroy()
        {
            CancelRebind();
            InputServices.Unregister(this);
        }

        public void Rebind(InputAction action, int bindingIndex, Action finished)
        {
            if (action == null || bindingIndex < 0 || bindingIndex >= action.bindings.Count)
            {
                finished?.Invoke();
                return;
            }

            CancelRebind();
            onFinished = finished;
            InputServices.Contexts.Push(rebindingProfile, this);
            startRoutine = StartCoroutine(StartWhenReleased(action, bindingIndex));
        }

        public void CancelRebind()
        {
            if (startRoutine != null)
            {
                StopCoroutine(startRoutine);
                startRoutine = null;
                Finish();
            }
            else if (operation != null)
            {
                operation.Cancel();
            }
        }

        public void ResetAll()
        {
            CancelRebind();
            if (actions != null) actions.RemoveAllBindingOverrides();
            PlayerPrefs.DeleteKey(saveKey);
            PlayerPrefs.Save();
        }

        private IEnumerator StartWhenReleased(InputAction action, int bindingIndex)
        {
            yield return null;
            while (Keyboard.current != null && Keyboard.current.anyKey.isPressed) yield return null;

            startRoutine = null;
            action.Disable();

            operation = action.PerformInteractiveRebinding(bindingIndex)
                .WithControlsHavingToMatchPath(controlPath)
                .WithCancelingThrough(cancelPath)
                .OnMatchWaitForAnother(matchDelay)
                .OnComplete(HandleComplete)
                .OnCancel(HandleCancel);

            ExcludeConflicts(action, bindingIndex);
            operation.Start();
        }

        private void ExcludeConflicts(InputAction rebound, int reboundIndex)
        {
            if (actions == null) return;

            InputBinding mask = InputBinding.MaskByGroup(bindingGroup);

            foreach (string mapName in conflictMaps)
                ExcludeMap(actions.FindActionMap(mapName), rebound, reboundIndex, mask);
        }

        private void ExcludeMap(InputActionMap map, InputAction rebound, int reboundIndex, InputBinding mask)
        {
            if (map == null) return;

            foreach (InputAction action in map.actions)
            {
                for (int i = 0; i < action.bindings.Count; i++)
                {
                    if (IsConflict(action, i, rebound, reboundIndex, mask))
                        operation.WithControlsExcluding(action.bindings[i].effectivePath);
                }
            }
        }

        private static bool IsConflict(InputAction action, int index, InputAction rebound, int reboundIndex, InputBinding mask)
        {
            InputBinding binding = action.bindings[index];
            bool isRebound = action == rebound && index == reboundIndex;

            return !binding.isComposite
                && mask.Matches(binding)
                && !isRebound
                && !string.IsNullOrEmpty(binding.effectivePath);
        }

        private void HandleComplete(InputActionRebindingExtensions.RebindingOperation completed)
        {
            Save();
            Finish();
        }

        private void HandleCancel(InputActionRebindingExtensions.RebindingOperation cancelled)
        {
            Finish();
        }

        private void Finish()
        {
            if (operation != null)
            {
                operation.Dispose();
                operation = null;
            }

            InputServices.Contexts.Release(this);

            Action finished = onFinished;
            onFinished = null;
            finished?.Invoke();
        }

        private void Load()
        {
            if (actions == null) return;

            string json = PlayerPrefs.GetString(saveKey, string.Empty);
            if (!string.IsNullOrEmpty(json)) actions.LoadBindingOverridesFromJson(json);
        }

        private void Save()
        {
            if (actions == null) return;

            PlayerPrefs.SetString(saveKey, actions.SaveBindingOverridesAsJson());
            PlayerPrefs.Save();
        }
    }
}
