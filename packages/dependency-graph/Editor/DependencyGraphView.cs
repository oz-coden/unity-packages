using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;

namespace OzCoden.DependencyGraph
{
    internal sealed class DependencyGraphView : GraphView
    {
        internal DependencyGraphView()
        {
            style.flexGrow = 1;
            SetupZoom(ContentZoomer.DefaultMinScale, ContentZoomer.DefaultMaxScale);
            this.AddManipulator(new ContentDragger());
            this.AddManipulator(new SelectionDragger());
            this.AddManipulator(new RectangleSelector());
        }

        internal void Fit() { FrameAll(); }

        internal int Populate(ScriptEntry[] scripts, DependencyModel model, int[] visible,
            GraphLayout layout, bool reverse)
        {
            var inputs = new Dictionary<int, Port>();
            var outputs = new Dictionary<int, Port>();
            var labels = new Dictionary<int, Label>();
            var names = new HashSet<string>(visible.GroupBy(i => scripts[i].Type.Name)
                .Where(group => group.Count() > 1).Select(group => group.Key));

            foreach (int i in visible)
            {
                var script = scripts[i];
                string title = names.Contains(script.Type.Name) ? script.Name : script.Type.Name;
                var node = new Node { title = title, tooltip = script.SearchText };
                node.capabilities &= ~(Capabilities.Deletable | Capabilities.Copiable);
                if (layout.Cyclic[i])
                {
                    node.titleContainer.style.backgroundColor = new Color(0.53f, 0.23f, 0.08f);
                    node.title = $"↻ {layout.Component[i] + 1}  {title}";
                }
                var input = node.InstantiatePort(Orientation.Horizontal, Direction.Input, Port.Capacity.Multi, typeof(Type));
                var output = node.InstantiatePort(Orientation.Horizontal, Direction.Output, Port.Capacity.Multi, typeof(Type));
                input.portName = "In";
                output.portName = "Out";
                input.SetEnabled(false);
                output.SetEnabled(false);
                node.inputContainer.Add(input);
                node.outputContainer.Add(output);
                inputs.Add(i, input);
                outputs.Add(i, output);
                var details = new Label("Fields") { tooltip = string.Join("\n",
                    model.Links[i].OrderBy(pair => pair.Key).Select(pair =>
                        string.Join(", ", pair.Value) + " → " + scripts[pair.Key].Name)) };
                labels.Add(i, details);
                node.extensionContainer.Add(details);
                node.extensionContainer.Add(new Button(() =>
                {
                    var asset = AssetDatabase.LoadAssetAtPath<MonoScript>(script.Path);
                    if (asset) AssetDatabase.OpenAsset(asset);
                }) { text = "Open script" });
                node.RefreshExpandedState();
                node.RefreshPorts();
                AddElement(node);
                int column = layout.Column[i];
                float row = layout.Row[i] - (layout.Heights[column] - 1) * 0.5f;
                node.style.width = 260;
                node.SetPosition(new Rect(column * 360, row * 170, 260, 140));
            }
            int count = 0;
            foreach (int source in visible)
            {
                labels[source].text = $"Uses {model.Links[source].Count}   •   Used by {model.Incoming[source].Count}";
                foreach (var pair in model.Links[source])
                {
                    int target = pair.Key;
                    if (!inputs.ContainsKey(target)) continue;
                    count++;
                    if (source == target) continue; // Marked in the header and field details.
                    var edge = reverse ? outputs[target].ConnectTo(inputs[source])
                        : outputs[source].ConnectTo(inputs[target]);
                    edge.tooltip = scripts[source].Name + " → " + scripts[target].Name +
                        "\n" + string.Join(", ", pair.Value);
                    edge.capabilities &= ~(Capabilities.Deletable | Capabilities.Copiable);
                    AddElement(edge);
                }
            }
            schedule.Execute(Fit);
            return count;
        }
    }
}
