using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace OzCoden.DependencyGraph
{
    public sealed class DependencyGraphWindow : EditorWindow
    {
        private const int NodeLimit = 350;
        [SerializeField] private string query = "";
        [SerializeField] private bool reverse;
        [SerializeField] private bool hideIsolated;
        [SerializeField] private bool neighbors = true;

        private ScriptEntry[] scripts;
        private DependencyModel model;
        private Label status;
        private VisualElement viewport;
        private DependencyGraphView graph;
        private IVisualElementScheduledItem search;

        [MenuItem("Tools/Dependency Graph")]
        public static void OpenWindow()
        {
            GetWindow<DependencyGraphWindow>("Dependency Graph").Show();
        }

        public void CreateGUI()
        {
            rootVisualElement.Clear();
            minSize = new Vector2(540, 260);
            var toolbar = new Toolbar();
            toolbar.Add(new ToolbarButton(Scan) { text = "Rescan" });
            toolbar.Add(new ToolbarButton(() => graph?.Fit()) { text = "Fit" });
            toolbar.Add(Option("Reverse", reverse, value => reverse = value));
            toolbar.Add(Option("Hide isolated", hideIsolated, value => hideIsolated = value));
            toolbar.Add(Option("Neighbors", neighbors, value => neighbors = value));
            rootVisualElement.Add(toolbar);
            var filter = new ToolbarSearchField { value = query, tooltip = "Type, namespace, assembly or script path" };
            filter.style.width = Length.Percent(100);
            filter.RegisterValueChangedCallback(evt =>
            {
                query = evt.newValue;
                search?.Pause();
                search = rootVisualElement.schedule.Execute(Draw).StartingIn(160);
            });
            rootVisualElement.Add(filter);
            status = new Label();
            rootVisualElement.Add(status);
            viewport = new VisualElement { style = { flexGrow = 1 } };
            rootVisualElement.Add(viewport);
            Scan();
        }

        private ToolbarToggle Option(string title, bool initial, Action<bool> apply)
        {
            var toggle = new ToolbarToggle { text = title, value = initial };
            toggle.RegisterValueChangedCallback(evt => { apply(evt.newValue); Draw(); });
            return toggle;
        }

        private void Scan()
        {
            var entries = new Dictionary<Type, ScriptEntry>();
            var excluded = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                { "Editor", "Plugins", "ThirdParty" };
            var paths = AssetDatabase.FindAssets("t:MonoScript", new[] { "Assets" })
                .Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p, StringComparer.Ordinal);
            foreach (var path in paths)
            {
                if (!path.EndsWith(".cs", StringComparison.OrdinalIgnoreCase) ||
                    path.Split('/').Any(excluded.Contains)) continue;
                var script = AssetDatabase.LoadAssetAtPath<MonoScript>(path);
                if (!script) continue;
                var type = script.GetClass();
                if (type != null && !entries.ContainsKey(type))
                    entries.Add(type, new ScriptEntry(type, path));
            }
            scripts = entries.Values.OrderBy(s => s.Name, StringComparer.Ordinal)
                .ThenBy(s => s.Path, StringComparer.Ordinal).ToArray();
            model = new DependencyModel(scripts.Select(s => s.Type).ToArray());
            Draw();
        }

        private void Draw()
        {
            if (model == null) return;
            viewport.Clear();
            graph = null;
            string term = query.Trim();
            var visible = model.Select(i => scripts[i].SearchText.IndexOf(term,
                StringComparison.OrdinalIgnoreCase) >= 0, neighbors && term.Length > 0, hideIsolated);
            if (visible.Length > NodeLimit || visible.Length == 0)
            {
                status.text = visible.Length == 0 ? "No matching scripts. Check filters and compilation." :
                    $"{visible.Length} matches. Narrow the search to {NodeLimit} scripts or fewer.";
                return;
            }
            var layout = new GraphLayout(model, visible, reverse);
            graph = new DependencyGraphView();
            viewport.Add(graph);
            int edges = graph.Populate(scripts, model, visible, layout, reverse);
            string direction = reverse ? "Target → user" : "User → target";
            status.text = $"{direction}   |   {visible.Length}/{scripts.Length} types   |   {edges} links   |   {layout.CycleCount} cycles/groups";
        }
    }

    internal sealed class ScriptEntry
    {
        internal readonly Type Type;
        internal readonly string Path;
        internal readonly string Name;
        internal readonly string SearchText;

        internal ScriptEntry(Type type, string path)
        {
            Type = type;
            Path = path;
            Name = type.FullName ?? type.Name;
            SearchText = Name + " (" + type.Assembly.GetName().Name + ")\n" + path;
        }
    }
}
