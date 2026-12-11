using System.Collections.Generic;
using ShiftHappens.Localization;
using UnityEngine.InputSystem;
using UnityEngine.Localization;

namespace ShiftHappens.Input
{
    public static class InputKeyNames
    {
        private const string Table = "Prompts";
        private const string KeyPrefix = "key.name.";
        private const string PartSeparator = "/";
        private const string BindingSeparator = " | ";

        private static readonly HashSet<string> Translatable = new HashSet<string>
        {
            "tab", "enter", "numpadEnter", "escape", "space", "backspace", "delete", "capsLock",
            "shift", "leftShift", "rightShift", "ctrl", "leftCtrl", "rightCtrl", "alt", "leftAlt", "rightAlt",
            "upArrow", "downArrow", "leftArrow", "rightArrow",
            "leftButton", "rightButton", "middleButton", "scroll"
        };

        public static string For(InputAction action, int bindingIndex)
        {
            if (action == null || bindingIndex < 0 || bindingIndex >= action.bindings.Count) return string.Empty;

            return action.bindings[bindingIndex].isComposite
                ? CompositeName(action, bindingIndex, null)
                : PathName(action.bindings[bindingIndex].effectivePath);
        }

        public static string For(InputAction action, InputBinding mask)
        {
            if (action == null) return string.Empty;

            List<string> names = new List<string>();
            for (int i = 0; i < action.bindings.Count; i++)
                AddBindingName(action, i, mask, names);

            return string.Join(BindingSeparator, names);
        }

        public static string PathName(string path)
        {
            if (string.IsNullOrEmpty(path)) return string.Empty;

            string control = ControlName(path);
            string translated = Translatable.Contains(control) ? Translations.Get(new LocalizedString(Table, KeyPrefix + control)) : null;

            return string.IsNullOrEmpty(translated)
                ? InputControlPath.ToHumanReadableString(path, InputControlPath.HumanReadableStringOptions.OmitDevice)
                : translated;
        }

        private static void AddBindingName(InputAction action, int index, InputBinding mask, List<string> names)
        {
            InputBinding binding = action.bindings[index];
            if (binding.isPartOfComposite) return;

            string name = binding.isComposite ? CompositeName(action, index, mask) : MatchingName(binding, mask);
            if (!string.IsNullOrEmpty(name) && !names.Contains(name)) names.Add(name);
        }

        private static string MatchingName(InputBinding binding, InputBinding mask) => mask.Matches(binding) ? PathName(binding.effectivePath) : null;

        private static string CompositeName(InputAction action, int compositeIndex, InputBinding? mask)
        {
            List<string> parts = new List<string>();
            for (int i = compositeIndex + 1; i < action.bindings.Count && action.bindings[i].isPartOfComposite; i++)
                AddPartName(action.bindings[i], mask, parts);

            return string.Join(PartSeparator, parts);
        }

        private static void AddPartName(InputBinding part, InputBinding? mask, List<string> parts)
        {
            if (mask.HasValue && !mask.Value.Matches(part)) return;

            parts.Add(PathName(part.effectivePath));
        }

        private static string ControlName(string path)
        {
            int slash = path.LastIndexOf('/');
            return slash >= 0 ? path.Substring(slash + 1) : path;
        }
    }
}
