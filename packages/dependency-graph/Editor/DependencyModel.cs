using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

namespace OzCoden.DependencyGraph
{
    // Indices refer to the same ordered script list throughout a scan.
    internal sealed class DependencyModel
    {
        internal readonly Dictionary<int, SortedSet<string>>[] Links;
        internal readonly List<int>[] Incoming;

        internal DependencyModel(int count)
        {
            Links = new Dictionary<int, SortedSet<string>>[count];
            Incoming = new List<int>[count];
            for (int i = 0; i < count; i++)
            {
                Links[i] = new Dictionary<int, SortedSet<string>>();
                Incoming[i] = new List<int>();
            }
        }

        internal DependencyModel(IList<Type> types, Action<int, Exception> onLoadError = null) : this(types.Count)
        {
            var ids = new Dictionary<Type, int>();
            for (int i = 0; i < types.Count; i++) ids.Add(types[i], i);
            const BindingFlags flags = BindingFlags.DeclaredOnly | BindingFlags.Instance |
                BindingFlags.Public | BindingFlags.NonPublic;
            for (int i = 0; i < types.Count; i++)
            {
                try
                {
                    foreach (var field in types[i].GetFields(flags))
                        Add(i, field.FieldType, field.Name, ids);
                }
                catch (Exception error) when (onLoadError != null && IsTypeLoadError(error))
                {
                    // A field type can fail to load after earlier fields were recorded.
                    foreach (int target in Links[i].Keys) Incoming[target].Remove(i);
                    Links[i].Clear();
                    onLoadError(i, error);
                }
            }
        }

        internal static bool IsTypeLoadError(Exception error) =>
            error is TypeLoadException || error is ReflectionTypeLoadException ||
            error is FileNotFoundException || error is FileLoadException || error is BadImageFormatException;

        // Self references are indicated on nodes and never create GraphView edges.
        internal int CountEdges(int[] visible)
        {
            var included = new HashSet<int>(visible);
            int count = 0;
            foreach (int source in visible)
                foreach (int target in Links[source].Keys)
                    if (source != target && included.Contains(target)) count++;
            return count;
        }

        private void Add(int source, Type type, string field, Dictionary<Type, int> ids)
        {
            while (type.HasElementType) type = type.GetElementType();
            var definition = type.IsGenericType ? type.GetGenericTypeDefinition() : type;
            if (ids.TryGetValue(definition, out int target)) Link(source, target, field);
            if (type.IsGenericType)
                foreach (var argument in type.GetGenericArguments())
                    Add(source, argument, field, ids);
        }

        internal void Link(int source, int target, string field)
        {
            if (!Links[source].TryGetValue(target, out var names))
            {
                names = new SortedSet<string>(StringComparer.Ordinal);
                Links[source].Add(target, names);
                Incoming[target].Add(source);
            }
            names.Add(field);
        }

        // Expand the original matches only, so search remains one hop deep.
        internal int[] Select(Func<int, bool> matches, bool neighbors, bool hideIsolated)
        {
            var selected = new SortedSet<int>();
            for (int i = 0; i < Links.Length; i++)
            {
                if (!matches(i)) continue;
                if (hideIsolated && Links[i].Count == 0 && Incoming[i].Count == 0) continue;
                selected.Add(i);
                if (!neighbors) continue;
                selected.UnionWith(Links[i].Keys);
                selected.UnionWith(Incoming[i]);
            }
            return selected.ToArray();
        }
    }
}
