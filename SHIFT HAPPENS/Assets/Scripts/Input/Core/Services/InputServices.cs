using UnityEngine;

namespace ShiftHappens.Input
{
    public static class InputServices
    {
        private static IInputDevice device;
        private static IInputPrompts prompts;
        private static IInputContexts contexts;
        private static IInputBindings bindings;

        public static IInputDevice Device => device ?? NullInputService.Instance;
        public static IInputPrompts Prompts => prompts ?? NullInputService.Instance;
        public static IInputContexts Contexts => contexts ?? NullInputService.Instance;
        public static IInputBindings Bindings => bindings ?? NullInputService.Instance;

        public static bool HasContexts => contexts != null;

        public static void RegisterDevice(IInputDevice service)
        {
            device = service;
        }

        public static void RegisterPrompts(IInputPrompts service)
        {
            prompts = service;
        }

        public static void RegisterContexts(IInputContexts service)
        {
            contexts = service;
        }

        public static void RegisterBindings(IInputBindings service)
        {
            bindings = service;
        }

        public static void Unregister(object owner)
        {
            if (ReferenceEquals(device, owner)) device = null;
            if (ReferenceEquals(prompts, owner)) prompts = null;
            if (ReferenceEquals(contexts, owner)) contexts = null;
            if (ReferenceEquals(bindings, owner)) bindings = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            device = null;
            prompts = null;
            contexts = null;
            bindings = null;
        }
    }
}
