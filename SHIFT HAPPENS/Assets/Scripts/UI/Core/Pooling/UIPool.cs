using System;
using UnityEngine;
using UnityEngine.Pool;
using Object = UnityEngine.Object;

namespace ShiftHappens.UI
{
    public sealed class UIPool<T> : IDisposable where T : Component
    {
        private readonly ObjectPool<T> pool;
        private readonly T template;
        private readonly Transform container;
        private readonly Action<T> onGet;
        private readonly Action<T> onRelease;

        public int CountAll => pool.CountAll;
        public int CountActive => pool.CountActive;
        public int CountInactive => pool.CountInactive;

        public UIPool(
            T template,
            Transform container,
            Action<T> onGet = null,
            Action<T> onRelease = null,
            int defaultCapacity = 8,
            int maxSize = 64)
        {
            this.template = template ?? throw new ArgumentNullException(nameof(template));
            this.container = container;
            this.onGet = onGet;
            this.onRelease = onRelease;

            pool = new ObjectPool<T>(
                CreateItem,
                HandleGet,
                HandleRelease,
                HandleDestroy,
                collectionCheck: false,
                defaultCapacity: defaultCapacity,
                maxSize: maxSize);
        }

        public T Get() => pool.Get();

        public void Release(T item)
        {
            if (item != null) pool.Release(item);
        }

        public void Clear() => pool.Clear();

        public void Dispose() => pool.Dispose();

        private T CreateItem()
        {
            return Object.Instantiate(template, container);
        }

        private void HandleGet(T item)
        {
            if (item == null) return;

            item.gameObject.SetActive(true);
            onGet?.Invoke(item);
        }

        private void HandleRelease(T item)
        {
            if (item == null) return;

            onRelease?.Invoke(item);
            item.gameObject.SetActive(false);
        }

        private static void HandleDestroy(T item)
        {
            if (item != null) Object.Destroy(item.gameObject);
        }
    }
}
