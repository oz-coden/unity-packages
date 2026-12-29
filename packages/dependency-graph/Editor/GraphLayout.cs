using System.Collections.Generic;
using System.Linq;

namespace OzCoden.DependencyGraph
{
    // Condense strongly connected components before assigning dependency layers.
    internal sealed class GraphLayout
    {
        internal readonly int[] Column;
        internal readonly int[] Row;
        internal readonly int[] Component;
        internal readonly bool[] Cyclic;
        internal readonly int[] Heights;
        internal readonly int CycleCount;
        internal readonly int Width;

        internal GraphLayout(DependencyModel model, int[] visible, bool reverse)
        {
            int n = model.Links.Length;
            Column = new int[n];
            Row = new int[n];
            Cyclic = new bool[n];
            Component = Enumerable.Repeat(-1, n).ToArray();
            Heights = new int[visible.Length];
            var included = new HashSet<int>(visible);
            var seen = new HashSet<int>();
            var finish = new Stack<int>();
            var stack = new Stack<int>();
            // Negative markers represent DFS exits. No recursion on long chains.
            foreach (int root in visible)
            {
                stack.Push(root);
                while (stack.Count > 0)
                {
                    int v = stack.Pop();
                    if (v < 0) { finish.Push(~v); continue; }
                    if (!seen.Add(v)) continue;
                    stack.Push(~v);
                    foreach (int w in model.Links[v].Keys)
                        if (included.Contains(w)) stack.Push(w);
                }
            }

            var groups = new List<List<int>>();
            foreach (int root in finish)
            {
                if (Component[root] >= 0) continue;
                int id = groups.Count;
                var members = new List<int>();
                groups.Add(members);
                stack.Push(root);
                while (stack.Count > 0)
                {
                    int v = stack.Pop();
                    if (Component[v] >= 0) continue;
                    Component[v] = id;
                    members.Add(v);
                    foreach (int w in model.Incoming[v])
                        if (included.Contains(w)) stack.Push(w);
                }
                members.Sort();
                if (members.Count > 1 || model.Links[root].ContainsKey(root))
                {
                    CycleCount++;
                    foreach (int v in members) Cyclic[v] = true;
                }
            }

            // Kosaraju discovered the components in topological order.
            var depth = new int[groups.Count];
            for (int g = 0; g < groups.Count; g++)
            {
                Width = System.Math.Max(Width, depth[g] + 1);
                foreach (int v in groups[g])
                    foreach (int w in model.Links[v].Keys)
                    {
                        int next = Component[w];
                        if (next >= 0 && next != g)
                            depth[next] = System.Math.Max(depth[next], depth[g] + 1);
                    }
            }
            foreach (var group in groups.OrderBy(members => members[0]))
                foreach (int v in group)
                {
                    int x = depth[Component[v]];
                    Column[v] = reverse ? Width - 1 - x : x;
                    Row[v] = Heights[Column[v]]++;
                }
        }
    }
}
