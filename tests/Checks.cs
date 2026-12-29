using System;
using System.Linq;
using System.Reflection;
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

    sealed class BrokenType : TypeDelegator
    {
        internal BrokenType() : base(typeof(E)) {}
        public override FieldInfo[] GetFields(BindingFlags flags)
        {
            throw new TypeLoadException("Missing field type");
        }
    }

    static void Check(bool value, string detail)
    {
        if (!value) throw new Exception(detail);
    }

    static void CheckScriptIndex()
    {
        var paths = new Dictionary<string, Type> {
            { "Assets/Source/First.cs", typeof(A) }, { "Assets/Source/Target.cs", typeof(B) },
            { "Assets/Source/Next.cs", typeof(C) }, { "Assets/ZDuplicate.cs", typeof(A) },
            { "Assets/ThirdParty/File.cs", typeof(D) }, { "Assets/Editor/File.cs", typeof(D) },
            { "Assets/Plugins/File.cs", typeof(D) }, { "Assets/Unrelated.txt", typeof(D) },
            { "Assets/Broken.cs", null }
        };
        int warnings = 0;
        var index = new ScriptIndex(paths.Keys.Reverse(),
            path => paths[path] ?? throw new TypeLoadException(path),
            (path, error) => warnings++);
        Check(warnings == 1 && index.LoadErrors == 1 && index.Scripts.Length == 3, "Scan exclusions and errors");
        var found = index.Select("  first.CS ", true, false, false);
        Check(found.Visible.Length == 2 && found.Layout.CycleCount == 0, "Search expands one hop");
        Check(index.Select("Source/", false, false, true).Layout.CycleCount == 1, "Reverse filtered cycle");
        Check(index.Select("unknown", true, false, false).Layout == null, "Empty filter");

        var types = new[] { typeof(int), typeof(uint), typeof(long), typeof(ulong), typeof(byte), typeof(sbyte),
            typeof(short), typeof(ushort), typeof(float), typeof(double), typeof(decimal), typeof(bool), typeof(char),
            typeof(string), typeof(DateTime), typeof(TimeSpan), typeof(Guid), typeof(object), typeof(Type) };
        var scripts = types.SelectMany(a => types.Select(b => typeof(Tuple<,>).MakeGenericType(a, b)))
            .Take(351).Select((type, i) => new { type, path = (i < 350 ? "Assets/Group/" : "Assets/") + i + ".cs" })
            .ToDictionary(entry => entry.path, entry => entry.type);
        var large = new ScriptIndex(scripts.Keys, path => scripts[path], (path, error) => { throw error; });
        Check(large.Select("", false, false, false).Layout == null, "Too many nodes");
        var subset = large.Select("Group/", false, false, false);
        Check(subset.Layout != null && subset.Visible.Length == 350, "Node limit inclusive");
        var ids = subset.Visible;
        for (int i = 0; i < 1500; i++)
            large.Model.Link(ids[i / 349], ids[(i / 349 + i % 349 + 1) % 350], "test");
        Check(large.Select("Group/", false, false, false).Layout != null, "Edge limit inclusive");
        large.Model.Link(ids[10], ids[11], "test");
        Check(large.Select("Group/", false, false, false).Layout == null, "Too many edges");
    }

    static void Main(string[] args)
    {
        GeneratorChecks.Run(args[0]);
        CheckScriptIndex();
        var m = new DependencyModel(new[] { typeof(A), typeof(B), typeof(C), typeof(D), typeof(E) });
        Check(m.Links[0].Count == 1 && m.Links[0][1].SetEquals(new[] { "nested", "other" }), "Nested fields");
        Check(m.Incoming[1].SequenceEqual(new[] { 0, 2 }), "Duplicate incoming references");
        Check(m.Select(i => i == 0, true, false).SequenceEqual(new[] { 0, 1 }), "One hop only");
        Check(m.Select(i => true, false, true).Length == 4, "Inherited and isolated fields");
        Check(m.CountEdges(new[] { 0, 1, 3 }) == 1, "Count visible edges once and exclude self references");
        int broken = -1;
        var partial = new DependencyModel(new Type[] { typeof(A), new BrokenType(), typeof(B) },
            (index, error) => broken = index);
        Check(broken == 1 && partial.Links[0].ContainsKey(2), "Isolate type load failure");
        var dense = new DependencyModel(40);
        for (int i = 0; i < 40; i++)
            for (int j = 0; j < 40; j++)
                dense.Link(i, j, "many");
        Check(dense.CountEdges(Enumerable.Range(0, 40).ToArray()) == 1560, "Dense graph");
        Check(dense.CountEdges(Enumerable.Range(0, 10).ToArray()) == 90, "Filtered edge count");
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
        MarqueeChecks.Run();
        Check(IdentifierUtility.Sanitize("Test") == "Test", "Identifier");
        Check(CSharpLiteral.Quote("a\nb") == "\"a\\nb\"", "String escaping");
        Console.WriteLine("Passed: 500 graph comparisons, 20,000-node chain, field discovery, filters, dense edges and type load failures.");
    }
}
