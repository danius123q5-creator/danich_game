using System.Collections.Generic;
using UnityEngine;

// Cells are stored x first, then y, then z. Only face contact transfers load.
public static class VoxelIslands
{
    public static List<List<int>> Find(bool[] cells, int width, int height)
    {
        var seen = new bool[cells.Length];
        var groups = new List<List<int>>();
        int layer = width * height;
        for (int seed = 0; seed < cells.Length; seed++)
        {
            if (!cells[seed] || seen[seed]) continue;
            var group = new List<int> {seed};
            groups.Add(group);
            seen[seed] = true;
            for (int head = 0; head < group.Count; head++)
            {
                int i = group[head], x = i % width, y = i / width % height;
                if (x > 0) Visit(i - 1);
                if (x + 1 < width) Visit(i + 1);
                if (y > 0) Visit(i - width);
                if (y + 1 < height) Visit(i + width);
                if (i >= layer) Visit(i - layer);
                if (i + layer < cells.Length) Visit(i + layer);
            }
            void Visit(int index)
            {
                if (seen[index] || !cells[index]) return;
                seen[index] = true;
                group.Add(index);
            }
        }
        return groups;
    }
}

