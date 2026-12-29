using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace SafeStringGenerator.Editor.Generation
{
    // The same layout drives generation, change detection and AssetDatabase moves.
    internal sealed class OutputLayout
    {
        internal const string AssemblyReferenceContent =
            "{\n    \"reference\": \"GUID:9506df4bc967a9d41999a4af89f51b8b\"\n}\n";

        internal string Folder { get; }
        internal string AssemblyReference { get; }
        private string Tags { get; }
        private string Layers { get; }
        private string SortingLayers { get; }
        private string Scenes { get; }
        internal IReadOnlyList<string> Paths { get; }

        internal OutputLayout(string directory)
        {
            if (!GeneratedPathUtility.TryNormalizeDirectory(directory, out string normalized, out string error))
                throw new ArgumentException(error, nameof(directory));

            Folder = normalized;
            AssemblyReference = Folder + "/SafeStringGenerator.Generated.asmref";
            Tags = Folder + "/Tags.g.cs";
            Layers = Folder + "/Layers.g.cs";
            SortingLayers = Folder + "/SortingLayers.g.cs";
            Scenes = Folder + "/Scenes.g.cs";
            Paths = new[] { AssemblyReference, Tags, Layers, SortingLayers, Scenes };
        }

        internal bool Contains(string assetPath)
        {
            for (int i = 0; i < Paths.Count; i++)
                if (Paths[i] == assetPath) return true;
            return false;
        }

        internal bool AllExist(string projectRoot) =>
            Paths.All(path => File.Exists(Path.Combine(projectRoot, path)));

        internal IReadOnlyDictionary<string, string> Render(GenerationState state, out IReadOnlyList<string> warnings)
        {
            string sceneCode = SceneGenerator.Generate(state.Scenes, out warnings);
            return new Dictionary<string, string>(StringComparer.Ordinal)
            {
                { AssemblyReference, AssemblyReferenceContent },
                { Tags, TagGenerator.Generate(state.Tags) },
                { Layers, LayerGenerator.Generate(state.Layers) },
                { SortingLayers, SortingLayerGenerator.Generate(state.SortingLayers) },
                { Scenes, sceneCode }
            };
        }
    }
}
