using System;
using UnityEngine;

namespace ShiftHappens.Locations.Unity
{
    [DisallowMultipleComponent]
    public sealed class SpaceTracker : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float jumpDistance = 6f;

        private SpaceTracking tracking;
        private Rigidbody2D body;

        public event Action<SpaceChange> Changed;

        public SpaceId Space => tracking != null ? tracking.Space : SpaceId.None;
        public FloorId Floor => tracking != null ? tracking.Floor : FloorId.None;
        public LocationSpace Current => LocationServices.IsAvailable ? LocationServices.Map.Get(Space) : null;
        public SpaceId Root => LocationServices.IsAvailable ? LocationServices.Map.RootOf(Space) : SpaceId.None;

        private Vector2 Position => body != null ? body.position : (Vector2)transform.position;

        private void Awake() => body = GetComponent<Rigidbody2D>();

        private void OnEnable()
        {
            LocationServices.MapChanged += Rebuild;
            Rebuild();
        }

        private void OnDisable()
        {
            LocationServices.MapChanged -= Rebuild;
            Release();
        }

        private void Update()
        {
            if (tracking != null) tracking.MoveTo(CurrentCell());
        }

        public void Refresh()
        {
            if (tracking != null) tracking.JumpTo(CurrentCell());
        }

        private void Rebuild()
        {
            Release();
            if (!LocationServices.IsAvailable) return;

            ILocationQuery map = LocationServices.Map;
            tracking = new SpaceTracking(map, Mathf.CeilToInt(jumpDistance / map.Layout.CellSize));
            tracking.Changed += Raise;
            tracking.JumpTo(CurrentCell());
        }

        private void Release()
        {
            if (tracking != null) tracking.Changed -= Raise;
            tracking = null;
        }

        private Cell CurrentCell() => LocationServices.Map.Layout.CellAt(Position.x, Position.y);

        private void Raise(SpaceChange change) => Changed?.Invoke(change);
    }
}
