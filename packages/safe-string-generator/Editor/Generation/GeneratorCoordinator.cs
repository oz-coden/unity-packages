using System;
using System.Collections.Generic;
using System.IO;
using SafeStringGenerator.Editor.Settings;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

namespace SafeStringGenerator.Editor.Generation
{
    internal static class GeneratorCoordinator
    {
        internal static string ProjectRoot => Directory.GetParent(Application.dataPath)?.FullName
            ?? throw new IOException("Unable to determine the Unity project root.");

        private static bool _isGenerating;

        internal static bool IsGenerating => _isGenerating;

        [MenuItem("Tools/Safe String Generator/Generate All")]
        private static void GenerateAllFromMenu()
        {
            GenerateAll(true);
        }

        internal static GenerationState CaptureState()
        {
            string[] sourceLayers = InternalEditorUtility.layers;
            List<LayerDefinition> layers = new List<LayerDefinition>(sourceLayers.Length);
            for (int i = 0; i < sourceLayers.Length; i++)
            {
                string layerName = sourceLayers[i];
                layers.Add(new LayerDefinition(layerName, LayerMask.NameToLayer(layerName)));
            }

            SortingLayer[] sourceSortingLayers = SortingLayer.layers;
            List<SortingLayerDefinition> sortingLayers = new List<SortingLayerDefinition>(sourceSortingLayers.Length);
            for (int i = 0; i < sourceSortingLayers.Length; i++)
            {
                sortingLayers.Add(new SortingLayerDefinition(sourceSortingLayers[i].name, sourceSortingLayers[i].id));
            }

            EditorBuildSettingsScene[] sourceScenes = EditorBuildSettings.scenes;
            List<SceneDefinition> scenes = new List<SceneDefinition>(sourceScenes.Length);
            for (int i = 0; i < sourceScenes.Length; i++)
            {
                string path = sourceScenes[i].path;
                bool exists = !string.IsNullOrEmpty(path) && AssetDatabase.LoadAssetAtPath<SceneAsset>(path) != null;
                scenes.Add(new SceneDefinition(path, sourceScenes[i].enabled, exists));
            }

            return new GenerationState(InternalEditorUtility.tags, layers, sortingLayers, scenes);
        }

        internal static bool GenerateAll(bool logResult)
        {
            return GenerateAll(CaptureState(), SafeStringGeneratorSettings.instance.GeneratedFilesPath, logResult);
        }

        internal static bool GenerateAll(GenerationState state, string generatedDirectory, bool logResult)
        {
            if (_isGenerating)
            {
                return false;
            }

            _isGenerating = true;
            try
            {
                var layout = new OutputLayout(generatedDirectory);
                var writer = new GeneratedFileWriter(ProjectRoot);
                var changed = writer.WriteAll(layout, state, out var warnings);
                for (int i = 0; i < warnings.Count; i++)
                {
                    Debug.LogWarning("SafeStringGenerator: " + warnings[i]);
                }

                if (changed.Count > 0)
                {
                    ImportChangedAssets(changed);
                    if (logResult)
                    {
                        Debug.Log("SafeStringGenerator generated " + changed.Count + " changed file(s).");
                    }
                }
                else if (logResult)
                {
                    Debug.Log("SafeStringGenerator generated files are already up to date.");
                }

                return true;
            }
            catch (Exception exception)
            {
                Debug.LogError("SafeStringGenerator failed: " + exception);
                return false;
            }
            finally
            {
                _isGenerating = false;
            }
        }

        internal static bool TryMoveOwnedOutputs(string oldDirectory, string newDirectory, out string error)
        {
            error = null;
            var moved = new Stack<int>();
            OutputLayout source = null;
            OutputLayout destination = null;
            try
            {
                source = new OutputLayout(oldDirectory);
                destination = new OutputLayout(newDirectory);
                if (source.Folder == destination.Folder) return true;

                string root = ProjectRoot;
                new GeneratedFileWriter(root).ValidateMove(source, destination);
                var existing = new List<int>();
                for (int i = 0; i < source.Paths.Count; i++)
                {
                    string path = source.Paths[i];
                    if (AssetDatabase.LoadMainAssetAtPath(destination.Paths[i]) != null)
                        throw new IOException("Destination already registered: " + destination.Paths[i]);
                    if (!File.Exists(Path.Combine(root, path))) continue;
                    if (AssetDatabase.LoadMainAssetAtPath(path) == null)
                        throw new IOException("The generated file is not registered in the AssetDatabase: " + path);
                    existing.Add(i);
                }

                if (!EnsureAssetFolder(destination.Folder, out error)) return false;
                foreach (int i in existing)
                {
                    MoveAsset(source.Paths[i], destination.Paths[i]);
                    moved.Push(i);
                }
                return true;
            }
            catch (Exception failure)
            {
                error = "Failed to move generated files: " + failure.Message;
                foreach (int i in moved)
                {
                    try { MoveAsset(destination.Paths[i], source.Paths[i]); }
                    catch (Exception rollback) { error += " Rollback failed: " + rollback.Message; }
                }
                return false;
            }
        }

        private static void MoveAsset(string from, string to)
        {
            string error = AssetDatabase.MoveAsset(from, to);
            if (!string.IsNullOrEmpty(error)) throw new IOException(from + ": " + error);
        }

        private static bool EnsureAssetFolder(string assetFolder, out string error)
        {
            error = null;
            string[] segments = assetFolder.Split('/');
            string current = segments[0];
            for (int i = 1; i < segments.Length; i++)
            {
                string next = current + "/" + segments[i];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    string guid = AssetDatabase.CreateFolder(current, segments[i]);
                    if (string.IsNullOrEmpty(guid))
                    {
                        error = "Failed to create generated files folder: " + next;
                        return false;
                    }
                }

                current = next;
            }

            return true;
        }

        private static void ImportChangedAssets(IReadOnlyList<string> assetPaths)
        {
            AssetDatabase.StartAssetEditing();
            try
            {
                for (int i = 0; i < assetPaths.Count; i++)
                {
                    AssetDatabase.ImportAsset(assetPaths[i], ImportAssetOptions.Default);
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }
        }
    }
}
