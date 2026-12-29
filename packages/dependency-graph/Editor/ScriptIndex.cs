using System;
using System.Collections.Generic;
using System.Linq;

namespace OzCoden.DependencyGraph
{
    internal sealed class ScriptEntry
    {
        internal readonly Type Type;
        internal readonly string Path;
        internal readonly string Name;
        internal readonly string SearchText;
        internal string Title { get; private set; }

        internal ScriptEntry(Type type, string path)
        {
            Type = type;
            Path = path;
            Name = type.FullName ?? type.Name;
            Title = type.Name;
            SearchText = Name + " (" + type.Assembly.GetName().Name + ")\n" + path;
        }

        internal void QualifyTitle(bool includeAssembly)
        {
            Title = includeAssembly ? Name + " (" + Type.Assembly.GetName().Name + ")" : Name;
        }
    }

    // Built once per scan. Filtering and reversing reuse the same type and field data.
    internal sealed class ScriptIndex
    {
        private static readonly HashSet<string> Excluded = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            { "Editor", "Plugins", "ThirdParty" };

        internal readonly ScriptEntry[] Scripts;
        internal readonly DependencyModel Model;
        internal int LoadErrors { get; private set; }

        internal ScriptIndex(IEnumerable<string> paths, Func<string, Type> resolve,
            Action<string, Exception> reportError)
        {
            var entries = new Dictionary<Type, ScriptEntry>();
            foreach (string path in paths.OrderBy(p => p, StringComparer.Ordinal))
            {
                if (!path.EndsWith(".cs", StringComparison.OrdinalIgnoreCase) ||
                    path.Split('/').Any(Excluded.Contains)) continue;
                try
                {
                    var type = resolve(path);
                    if (type != null && !entries.ContainsKey(type))
                        entries.Add(type, new ScriptEntry(type, path));
                }
                catch (Exception error) when (DependencyModel.IsTypeLoadError(error))
                {
                    LoadErrors++;
                    reportError(path, error);
                }
            }

            Scripts = entries.Values.OrderBy(s => s.Name, StringComparer.Ordinal)
                .ThenBy(s => s.Path, StringComparer.Ordinal).ToArray();
            foreach (var names in Scripts.GroupBy(s => s.Type.Name).Where(group => group.Count() > 1))
            {
                foreach (var group in names.GroupBy(s => s.Name))
                {
                    bool useAssembly = group.Count() > 1;
                    foreach (var script in group) script.QualifyTitle(useAssembly);
                }
            }
            Model = new DependencyModel(Scripts.Select(s => s.Type).ToArray(), (i, error) =>
            {
                LoadErrors++;
                reportError(Scripts[i].Path, error);
            });
        }

        internal GraphSelection Select(string query, bool neighbors, bool hideIsolated, bool reverse)
        {
            string term = (query ?? "").Trim();
            var visible = Model.Select(i =>
                Scripts[i].SearchText.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0,
                neighbors && term.Length > 0, hideIsolated);
            return new GraphSelection(this, visible, reverse);
        }
    }

    // Only construct a layout for selections small enough to render in GraphView.
    internal sealed class GraphSelection
    {
        private const int NodeLimit = 350;
        private const int EdgeLimit = 1500;

        internal readonly ScriptIndex Index;
        internal readonly int[] Visible;
        internal readonly bool Reverse;
        internal readonly GraphLayout Layout;
        internal readonly string Status;

        internal GraphSelection(ScriptIndex index, int[] visible, bool reverse)
        {
            Index = index;
            Visible = visible;
            Reverse = reverse;

            if (visible.Length == 0)
                Status = "No matching scripts. Check filters and compilation.";
            else if (visible.Length > NodeLimit)
                Status = $"{visible.Length} matches (limit {NodeLimit}). Narrow the search or turn off Neighbors.";
            else
            {
                int edges = index.Model.CountEdges(visible);
                if (edges > EdgeLimit)
                    Status = $"{edges} edges (limit {EdgeLimit}). Narrow the search or turn off Neighbors.";
                else
                {
                    Layout = new GraphLayout(index.Model, visible, reverse);
                    string direction = reverse ? "Target → user" : "User → target";
                    Status = $"{direction}   |   {visible.Length}/{index.Scripts.Length} types   |   " +
                             $"{edges} edges   |   {Layout.CycleCount} cyclic groups";
                }
            }

            if (index.LoadErrors > 0) Status += $"   |   {index.LoadErrors} load errors (see Console)";
        }
    }
}
