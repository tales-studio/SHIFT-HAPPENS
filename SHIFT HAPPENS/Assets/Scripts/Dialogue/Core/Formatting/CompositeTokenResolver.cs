using System;

namespace ShiftHappens.Dialogue
{
    public sealed class CompositeTokenResolver : ITokenResolver
    {
        private readonly ITokenResolver[] resolvers;

        public CompositeTokenResolver(params ITokenResolver[] resolvers)
        {
            this.resolvers = resolvers ?? Array.Empty<ITokenResolver>();
        }

        public event Action Changed
        {
            add => Subscribe(value);
            remove => Unsubscribe(value);
        }

        public bool TryResolve(string token, out string value)
        {
            foreach (ITokenResolver resolver in resolvers)
            {
                if (resolver.TryResolve(token, out value)) return true;
            }

            value = null;
            return false;
        }

        private void Subscribe(Action handler)
        {
            foreach (ITokenResolver resolver in resolvers) resolver.Changed += handler;
        }

        private void Unsubscribe(Action handler)
        {
            foreach (ITokenResolver resolver in resolvers) resolver.Changed -= handler;
        }
    }
}
