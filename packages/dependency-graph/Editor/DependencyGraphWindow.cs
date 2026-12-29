using System;
using System.Linq;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace OzCoden.DependencyGraph
{
    public sealed class DependencyGraphWindow : EditorWindow
    {
        [SerializeField] private string query = "";
        [SerializeField] private bool reverse;
        [SerializeField] private bool hideIsolated;
        [SerializeField] private bool neighbors = true;

        private ScriptIndex index;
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
            search?.Pause();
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
            status.style.whiteSpace = WhiteSpace.Normal;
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
            var paths = AssetDatabase.FindAssets("t:MonoScript", new[] { "Assets" })
                .Select(guid => AssetDatabase.GUIDToAssetPath(guid));
            index = new ScriptIndex(paths, path =>
            {
                var script = AssetDatabase.LoadAssetAtPath<MonoScript>(path);
                return script ? script.GetClass() : null;
            }, (path, error) => Debug.LogWarning($"Dependency Graph could not inspect {path}: {error.Message}"));
            Draw();
        }

        private void Draw()
        {
            search?.Pause();
            if (index == null) return;
            viewport.Clear();
            graph = null;
            var selection = index.Select(query, neighbors, hideIsolated, reverse);
            status.text = selection.Status;
            if (selection.Layout == null) return;
            graph = new DependencyGraphView();
            viewport.Add(graph);
            graph.Populate(selection);
        }
    }
}
