using System.Collections.Generic;
using System.Linq;
using ShiftHappens.Locations.Naming;

namespace ShiftHappens.Locations.Generation.Passes
{
    public sealed class NamePass : IGenerationPass
    {
        public void Run(GenerationContext context)
        {
            ApplyCustomNames(context);
            LabelRoomGroups(context);
            LabelGeneratedParts(context);
            LabelAuthoredParts(context);
        }

        private static void ApplyCustomNames(GenerationContext context)
        {
            foreach (SpaceDraft draft in context.Spaces.Where(draft => draft.HasCustomName))
            {
                draft.Name = draft.CustomName;
                draft.Label = SpaceLabel.Custom(draft.Type != null ? draft.Type.Id : string.Empty);
            }
        }

        private static void LabelRoomGroups(GenerationContext context)
        {
            IEnumerable<SpaceDraft> rooms = context.Spaces.Where(draft => draft.Type != null && !draft.HasCustomName && !draft.IsPart);
            foreach (var group in rooms.GroupBy(draft => (draft.Floor, draft.Type.Id)))
            {
                LabelGroup(group.ToList(), group.First().Type);
            }
        }

        private static void LabelGeneratedParts(GenerationContext context)
        {
            IEnumerable<SpaceDraft> parts = context.Spaces.Where(draft => draft.Type != null && !draft.HasCustomName && draft.IsPart);
            foreach (var group in parts.GroupBy(draft => (draft.Parent, draft.Type.Id)))
            {
                LabelParts(context.Draft(group.Key.Parent), group.ToList(), group.First().Type);
            }
        }

        private static void LabelAuthoredParts(GenerationContext context)
        {
            foreach (SpaceDraft drawn in context.Spaces.Where(draft => draft.Authored && draft.IsPart && !draft.HasCustomName))
            {
                drawn.Name = $"{context.Draft(drawn.Parent).Name} {drawn.AuthoredName}";
                drawn.Label = SpaceLabel.Part(string.Empty);
            }
        }

        private static void LabelGroup(List<SpaceDraft> drafts, RoomTypeInfo type)
        {
            SpaceLabel[] labels = SpaceNumbering.Label(type, drafts.Select(draft => draft.Bounds).ToList());
            for (int i = 0; i < drafts.Count; i++)
            {
                drafts[i].Label = labels[i];
                drafts[i].Name = type.NameFor(labels[i]);
            }
        }

        private static void LabelParts(SpaceDraft parent, List<SpaceDraft> parts, RoomTypeInfo type)
        {
            List<int> order = SpaceNumbering.ReadingOrder(parts.Select(part => part.Bounds).ToList());
            for (int i = 0; i < order.Count; i++)
            {
                SpaceDraft part = parts[order[i]];
                int number = parts.Count > 1 ? i + 1 : 0;
                part.Label = new SpaceLabel(type.Id, SpaceLabelStyle.Part, number);
                part.Name = number > 0 ? $"{parent.Name} {type.Name} {number}" : $"{parent.Name} {type.Name}";
            }
        }
    }
}
