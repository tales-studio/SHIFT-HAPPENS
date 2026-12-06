using System.Collections.Generic;
using System.Linq;
using ShiftHappens.Locations.Generation;
using UnityEngine;

namespace ShiftHappens.Locations.Unity
{
    public static class OpenSpaceAreaSource
    {
        public static List<AuthoredSpace> FromScene(CellLayout layout) =>
            From(Object.FindObjectsByType<OpenSpaceArea>(FindObjectsInactive.Exclude, FindObjectsSortMode.None), layout);

        public static List<AuthoredSpace> From(IEnumerable<OpenSpaceArea> areas, CellLayout layout) =>
            areas
                .Where(area => area != null && area.isActiveAndEnabled)
                .Select(area => new AuthoredSpace(layout.CenteredIn(area.WorldRect), area.SpaceName, area.NameFollowsParent))
                .ToList();
    }
}
