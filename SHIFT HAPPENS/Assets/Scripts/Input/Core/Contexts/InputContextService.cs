using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

namespace ShiftHappens.Input
{
    [DisallowMultipleComponent]
    public class InputContextService : MonoBehaviour, IInputContexts
    {
        private sealed class Entry
        {
            public readonly object Owner;
            public InputContextProfile Profile;

            public Entry(object owner, InputContextProfile profile)
            {
                Owner = owner;
                Profile = profile;
            }
        }

        [SerializeField] private InputActionAsset actions;

        private readonly List<Entry> stack = new List<Entry>();
        private BaseInputModule blockedModule;
        private bool registered;

        public InputContextProfile Current { get; private set; }

        public event Action<InputContextProfile> Changed;

        private InputContextProfile Top => stack.Count > 0 ? stack[stack.Count - 1].Profile : null;

        private void Awake()
        {
            if (InputServices.HasContexts)
            {
                enabled = false;
                Destroy(this);
                return;
            }

            registered = true;
            InputServices.RegisterContexts(this);
        }

        private void Start()
        {
            Apply(Top);
        }

        private void OnDestroy()
        {
            if (!registered) return;

            UnblockMenus();
            InputServices.Unregister(this);
        }

        public void Push(InputContextProfile profile, object owner)
        {
            if (owner == null) return;

            Entry entry = Find(owner);
            if (entry != null) entry.Profile = profile;
            else stack.Add(new Entry(owner, profile));

            Refresh();
        }

        public void Release(object owner)
        {
            Entry entry = Find(owner);
            if (entry == null) return;

            stack.Remove(entry);
            Refresh();
        }

        private Entry Find(object owner)
        {
            foreach (Entry entry in stack)
                if (ReferenceEquals(entry.Owner, owner)) return entry;

            return null;
        }

        private void Refresh()
        {
            InputContextProfile profile = Top;
            Apply(profile);

            if (profile == Current) return;

            Current = profile;
            Changed?.Invoke(profile);
        }

        private void Apply(InputContextProfile profile)
        {
            ApplyActions(profile);
            ApplyMenus(profile);
        }

        private void ApplyActions(InputContextProfile profile)
        {
            if (actions == null) return;

            InputSystemUIInputModule uiModule = FindUIModule();

            foreach (InputActionMap map in actions.actionMaps)
            {
                foreach (InputAction action in map.actions)
                {
                    if (!IsUIAction(uiModule, action)) SetEnabled(action, profile != null && profile.Allows(action));
                }
            }
        }

        private static void SetEnabled(InputAction action, bool enabled)
        {
            if (enabled) action.Enable();
            else action.Disable();
        }

        private static InputSystemUIInputModule FindUIModule()
        {
            EventSystem eventSystem = EventSystem.current;
            return eventSystem != null ? eventSystem.GetComponent<InputSystemUIInputModule>() : null;
        }

        private static bool IsUIAction(InputSystemUIInputModule module, InputAction action)
        {
            if (module == null) return false;

            return Matches(module.point, action)
                || Matches(module.move, action)
                || Matches(module.submit, action)
                || Matches(module.cancel, action)
                || Matches(module.leftClick, action)
                || Matches(module.middleClick, action)
                || Matches(module.rightClick, action)
                || Matches(module.scrollWheel, action)
                || Matches(module.trackedDevicePosition, action)
                || Matches(module.trackedDeviceOrientation, action);
        }

        private static bool Matches(InputActionReference reference, InputAction action)
        {
            return reference != null && reference.action != null && reference.action.id == action.id;
        }

        private void ApplyMenus(InputContextProfile profile)
        {
            if (profile != null && profile.BlocksUI) BlockMenus();
            else UnblockMenus();
        }

        private void BlockMenus()
        {
            if (blockedModule != null) return;

            EventSystem eventSystem = EventSystem.current;
            if (eventSystem == null) return;

            eventSystem.SetSelectedGameObject(null);

            BaseInputModule module = eventSystem.GetComponent<BaseInputModule>();
            if (module == null || !module.enabled) return;

            module.enabled = false;
            blockedModule = module;
        }

        private void UnblockMenus()
        {
            if (blockedModule != null) blockedModule.enabled = true;
            blockedModule = null;
        }
    }
}
