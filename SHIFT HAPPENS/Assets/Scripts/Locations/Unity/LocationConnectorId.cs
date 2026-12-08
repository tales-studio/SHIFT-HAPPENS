using System;
using UnityEngine;

namespace ShiftHappens.Locations.Unity
{
    [DisallowMultipleComponent]
    public sealed class LocationConnectorId : MonoBehaviour
    {
        [SerializeField] private string id;

        public string Id => id;

        private void Reset() => EnsureId();

        private void OnValidate() => EnsureId();

        public string EnsureId()
        {
            if (string.IsNullOrEmpty(id)) id = Guid.NewGuid().ToString("N");
            return id;
        }
    }
}
