using System;
using System.IO;
using System.Linq;
using SafeStringGenerator.Editor.Generation;

internal static class GeneratorChecks
{
    private static void Check(bool value, string detail)
    {
        if (!value) throw new Exception(detail);
    }

    private static void MustReject(Action action, string detail)
    {
        try { action(); }
        catch (IOException) { return; }
        throw new Exception("Did not reject: " + detail);
    }

    internal static void Run(string root)
    {
        var scenes = new[] {
            new SceneDefinition("Assets/Scenes/World1/Battle.unity", true, true),
            new SceneDefinition("Assets/Scenes/Disabled.unity", false, true),
            new SceneDefinition("Assets/Scenes/Missing.unity", true, false),
            new SceneDefinition("Assets/Scenes/Path/Path.unity", true, true),
            new SceneDefinition("Assets/Scenes/Foo Bar.unity", true, true),
            new SceneDefinition("Assets/Scenes/Foo-Bar.unity", true, true)
        };
        string sceneCode = SceneGenerator.Generate(scenes, out var warnings);
        Check(warnings.Count == 1 && !sceneCode.Contains("Disabled") && !sceneCode.Contains("Missing"), "Scene filtering");
        Check(sceneCode == SceneGenerator.Generate(scenes.Reverse(), out _), "Stable scene naming");

        var tags = new[] { "Player", "Tags", "日本語", "a b", "a-b", "a_b", "class", "1", "a\"b",
            "__arglist", "__makeref", "__reftype", "__refvalue" };
        const string dir = "Assets/Generated/";
        var state = new GenerationState(tags,
            new[] { new LayerDefinition("Default", 0), new LayerDefinition("Layers", 31) },
            new[] { new SortingLayerDefinition("Default", 0), new SortingLayerDefinition("Ids", -42) }, scenes);
        var layout = new OutputLayout(dir);
        var files = layout.Render(state, out var renderedWarnings);
        Check(renderedWarnings.Count == 1 && files.Count == 5 && layout.Paths.All(files.ContainsKey), "Output list");
        Check(layout.Contains(dir + "Tags.g.cs") && !layout.Contains(dir + "Other.cs"), "Only watch output paths");
        string signature = state.CreateSignature(layout.Folder);
        Check(!GenerationDecision.ShouldGenerate(signature, signature, true, false), "Skip unchanged generation");
        Check(GenerationDecision.ShouldGenerate(signature, signature, false, false), "Regenerate missing files");
        Check(GenerationDecision.ShouldGenerate(signature, signature, true, true), "Force generation");
        Check(GenerationDecision.ShouldGenerate(signature, state.CreateSignature("Assets/New"), true, false), "Path changed");

        var writer = new GeneratedFileWriter(root);
        string folder = Path.Combine(root, dir);
        string path = Path.Combine(folder, "Tags.g.cs");
        string reference = Path.Combine(root, layout.AssemblyReference);
        Directory.CreateDirectory(Path.Combine(folder, "Sub"));
        foreach (string name in new[] { "Sub/Other.cs", "Other.asmdef", "Other.asmref" })
        {
            string other = Path.Combine(folder, name);
            File.WriteAllText(other, "unrelated");
            MustReject(() => writer.WriteAll(layout, state, out _), "Assembly conflict: " + name);
            Check(!File.Exists(path) && !File.Exists(reference), "Conflict before first write");
            File.Delete(other);
        }

        string external = "class HandWritten {}\n" + GeneratedCode.Header;
        File.WriteAllText(path, external);
        MustReject(() => writer.WriteAll(layout, state, out _), "Embedded marker");
        Check(File.ReadAllText(path) == external && !File.Exists(reference), "Preserve handwritten code");
        File.Delete(path);

        Check(writer.WriteAll(layout, state, out _).Count == files.Count && layout.AllExist(root), "Initial output");
        File.WriteAllText(path + ".meta", "unchanged");
        foreach (var file in files)
            File.WriteAllText(Path.Combine(root, file.Key), file.Value.Replace("\n", "\r\n"), System.Text.Encoding.UTF8);
        Check(writer.WriteAll(layout, state, out _).Count == 0, "CRLF and BOM unchanged");

        var newLayout = new OutputLayout("Assets/Next");
        writer.ValidateMove(layout, newLayout);
        MustReject(() => writer.ValidateMove(layout, layout), "Move collision");
        File.WriteAllText(path, GeneratedCode.Header + "// Old version\n");
        Check(writer.WriteAll(layout, state, out _).SequenceEqual(new[] { dir + "Tags.g.cs" }), "Update one file");
        Check(File.ReadAllText(path + ".meta") == "unchanged", "Preserve GUID");
        foreach (string bad in new[] { "Assets/../Test", "Packages/Test", "Assets/", "/Assets", "Assets/.. /Test" })
            Check(!GeneratedPathUtility.TryNormalizeDirectory(bad, out _, out _), bad);
        foreach (string bad in new[] { "Assets/Link", "Assets/LinkedOutput" })
        {
            var linked = new OutputLayout(bad);
            MustReject(() => writer.WriteAll(linked, state, out _), "Write through link");
            MustReject(() => writer.ValidateMove(layout, linked), "Move through link");
        }

        string original = File.ReadAllText(path);
        string scenePath = Path.Combine(folder, "Scenes.g.cs");
        File.WriteAllText(path, GeneratedCode.Header + "// Outdated\n");
        File.WriteAllText(scenePath, external);
        MustReject(() => writer.WriteAll(layout, state, out _), "File conflict late in batch");
        Check(File.ReadAllText(path).EndsWith("// Outdated\n"), "Preflight the whole batch");
        File.WriteAllText(path, original);
        File.WriteAllText(scenePath, sceneCode);
        File.WriteAllText(reference, "{}");
        MustReject(() => writer.WriteAll(layout, state, out _), "Unowned asmref");
        MustReject(() => writer.ValidateMove(layout, newLayout), "Unowned source");
        Check(File.ReadAllText(reference) == "{}", "Preserve unowned reference");
        File.WriteAllText(reference, OutputLayout.AssemblyReferenceContent);
        Console.WriteLine("Passed: output layout, generator collisions, scene filtering, ownership, assembly and move checks.");
    }
}
