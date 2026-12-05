using System.Collections.Generic;

namespace ShiftHappens.Locations.Baking
{
    public static class RunLength
    {
        public static int[] Encode(IReadOnlyList<int> values)
        {
            var runs = new List<int>();
            for (int start = 0; start < values.Count;)
            {
                int end = start + 1;
                while (end < values.Count && values[end] == values[start]) end++;
                runs.Add(values[start]);
                runs.Add(end - start);
                start = end;
            }
            return runs.ToArray();
        }

        public static int[] Decode(IReadOnlyList<int> runs, int length)
        {
            var values = new int[length];
            int index = 0;
            for (int i = 0; i + 1 < runs.Count; i += 2)
            {
                for (int n = 0; n < runs[i + 1] && index < length; n++) values[index++] = runs[i];
            }
            return values;
        }
    }
}
