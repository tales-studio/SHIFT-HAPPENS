using System.Collections.Generic;
using System.Linq;
using ShiftHappens.Locations.Generation;
using UnityEngine;

namespace ShiftHappens.Locations.Unity
{
    public sealed class OpenSpaceAreaSource : IAuthoredSpaceSource
    {
        private readonly List<AuthoredSpace> spaces;

        public OpenSpaceAreaSource(IEnumerable<OpenSpaceArea> areas, CellLayout layout)
        {
            spaces = areas
                .Where(area => area != null && area.isActiveAndEnabled)
                .Select(area => new AuthoredSpace(layout.CenteredIn(area.WorldRect), area.SpaceName, area.NameFollowsParent))
                .ToList();
        }

        public IReadOnlyList<AuthoredSpace> AuthoredSpaces => spaces;

        public static OpenSpaceAreaSource FromScene(CellLayout layout) =>
            new OpenSpaceAreaSource(Object.FindObjectsByType<OpenSpaceArea>(FindObjectsInactive.Exclude, FindObjectsSortMode.None), layout);
    }
}
