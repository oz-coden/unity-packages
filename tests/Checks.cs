using System;
using System.Linq;
using System.Collections.Generic;
using OzCoden.DependencyGraph;
using SafeStringGenerator.Editor.Generation;

internal static class Checks
{
#pragma warning disable 0169, 0649
    class A { private Dictionary<B, List<B[]>> nested; public B other; public static C ignored; }
    class B { public C next; }
    class C { public B cycle; }
    class D { public D self; }
    class E : A { }
#pragma warning restore 0169, 0649

    static void Check(bool value, string detail)
    {
        if (!value) throw new Exception(detail);
    }

    static void Main()
    {
        var m = new DependencyModel(new[] { typeof(A), typeof(B), typeof(C), typeof(D), typeof(E) });
        Check(m.Links[0].Count == 1 && m.Links[0][1].SetEquals(new[] { "nested", "other" }), "Nested fields");
        Check(m.Incoming[1].SequenceEqual(new[] { 0, 2 }), "Duplicate incoming references");
        Check(m.Select(i => i == 0, true, false).SequenceEqual(new[] { 0, 1 }), "One hop only");
        Check(m.Select(i => true, false, true).Length == 4, "Inherited and isolated fields");
        var sub = new GraphLayout(m, new[] { 0, 1 }, false);
        Check(sub.CycleCount == 0 && sub.Column[1] == 1, "Filtered graph");
        Check(new GraphLayout(m, new[] { 0, 1, 2, 3, 4 }, false).CycleCount == 2, "Disconnected cycles");
        var random = new Random(42);
        for (int trial = 0; trial < 500; trial++)
        {
            int n = random.Next(1, 21);
            var graph = new DependencyModel(n);
            var reach = new bool[n,n];
            for (int i = 0; i < n; i++)
                for (int j = 0; j < n; j++)
                    if (random.Next(7) == 0)
                    {
                        graph.Link(i, j, "field");
                        reach[i,j] = true;
                    }
            for (int k = 0; k < n; k++)
                for (int i = 0; i < n; i++)
                    for (int j = 0; j < n; j++)
                        reach[i,j] |= reach[i,k] && reach[k,j];
            var ids = Enumerable.Range(0, n).ToArray();
            var layout = new GraphLayout(graph, ids, false);
            var mirror = new GraphLayout(graph, ids, true);
            var cells = new HashSet<int>();
            foreach (int i in ids)
            {
                Check(cells.Add(layout.Column[i] * n + layout.Row[i]), "Overlap");
                Check(layout.Cyclic[i] == reach[i,i], "Cycle detection");
                Check(mirror.Column[i] + layout.Column[i] == layout.Width - 1, "Reverse");
                foreach (int j in ids)
                {
                    Check((layout.Component[i] == layout.Component[j]) ==
                        (i == j || (reach[i,j] && reach[j,i])), "Component membership");
                    if (reach[i,j] && !reach[j,i]) Check(layout.Column[i] < layout.Column[j], "Ordering");
                }
            }
        }
        var chain = new DependencyModel(20000);
        for (int i = 1; i < chain.Links.Length; i++) chain.Link(i - 1, i, "next");
        Check(new GraphLayout(chain, Enumerable.Range(0, 20000).ToArray(), false).Width == 20000, "Long chain");
        var marquee = new MarqueeText.MarqueeEngine();
        marquee.Configure(MarqueeText.MarqueeScrollMode.Continuous, 60, 10, 0, 0);
        marquee.SetGeometry(100, 200);
        marquee.Tick(0.5f);
        Check(marquee.Offset == 30, "Marquee movement");
        marquee.Restart();
        Check(marquee.Offset == 0, "Marquee restart");
        Check(IdentifierUtility.Sanitize("Test") == "Test", "Identifier");
        Check(CSharpLiteral.Quote("a\nb") == "\"a\\nb\"", "String escaping");
        Console.WriteLine("Passed: 500 graph comparisons, 20,000-node chain, field discovery, filters, scrolling and code generation.");
    }
}
