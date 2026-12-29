using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace SafeStringGenerator.Editor.Generation
{
    internal sealed class GeneratedFileWriter
    {
        private static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, true);
        private readonly string _projectRoot;

        internal GeneratedFileWriter(string projectRoot)
        {
            if (string.IsNullOrWhiteSpace(projectRoot))
                throw new ArgumentException("A project root is required.", nameof(projectRoot));
            _projectRoot = Path.GetFullPath(projectRoot);
        }

        private string FullPath(string assetPath) => Path.GetFullPath(Path.Combine(_projectRoot, assetPath));

        // Read and validate the entire batch before changing anything. Keep the original
        // bytes, including BOM and line endings, for rollback if a later write fails.
        internal IReadOnlyList<string> WriteAll(OutputLayout layout, GenerationState state,
            out IReadOnlyList<string> warnings)
        {
            var contents = layout.Render(state, out warnings);
            var previous = Inspect(layout, moveDestination: false, checkAssembly: true);
            var changes = new List<string>();
            foreach (string path in layout.Paths)
            {
                string content = contents[path];
                if (path != layout.AssemblyReference && !content.StartsWith(GeneratedCode.Header, StringComparison.Ordinal))
                    throw new InvalidDataException("Missing generation header: " + path);
                if (previous.TryGetValue(path, out byte[] bytes))
                {
                    if (ReadText(bytes) == content) continue;
                    if ((File.GetAttributes(FullPath(path)) & FileAttributes.ReadOnly) != 0)
                        throw new IOException("The generated file is read-only: " + path);
                }
                changes.Add(path);
            }

            if (changes.Count == 0) return changes;
            Directory.CreateDirectory(FullPath(layout.Folder));
            int completed = 0;
            try
            {
                foreach (string path in changes)
                {
                    WriteAtomically(FullPath(path), Utf8.GetBytes(contents[path]), previous.ContainsKey(path));
                    completed++;
                }
            }
            catch (Exception failure)
            {
                var errors = new List<Exception> { failure };
                for (int i = completed - 1; i >= 0; i--)
                {
                    string path = changes[i];
                    try
                    {
                        if (previous.TryGetValue(path, out byte[] original))
                            WriteAtomically(FullPath(path), original, true);
                        else
                            File.Delete(FullPath(path));
                    }
                    catch (Exception error)
                    {
                        errors.Add(error);
                    }
                }
                if (errors.Count > 1) throw new AggregateException("Generation and rollback failed.", errors);
                throw;
            }

            return changes;
        }

        internal void ValidateMove(OutputLayout source, OutputLayout destination)
        {
            Inspect(source, moveDestination: false, checkAssembly: false);
            Inspect(destination, moveDestination: true, checkAssembly: true);
        }

        private Dictionary<string, byte[]> Inspect(OutputLayout layout, bool moveDestination, bool checkAssembly)
        {
            string folder = _projectRoot;
            foreach (string part in layout.Folder.Split('/'))
            {
                folder = Path.Combine(folder, part);
                if (File.Exists(folder)) throw new IOException("Expected a directory: " + folder);
                if (Directory.Exists(folder)) RejectLink(folder);
            }

            var originals = new Dictionary<string, byte[]>(StringComparer.Ordinal);
            foreach (string path in layout.Paths)
            {
                string fullPath = FullPath(path);
                if (Directory.Exists(fullPath) || (moveDestination && File.Exists(fullPath + ".meta")))
                    throw new IOException("Output path already in use: " + path);
                if (!File.Exists(fullPath)) continue;
                RejectLink(fullPath);
                if (moveDestination) throw new IOException("Destination already exists: " + path);

                byte[] original = File.ReadAllBytes(fullPath);
                string text = ReadText(original);
                bool owned = path == layout.AssemblyReference
                    ? text == OutputLayout.AssemblyReferenceContent
                    : text.StartsWith(GeneratedCode.Header, StringComparison.Ordinal);
                if (!owned) throw new IOException("Not owned by SafeStringGenerator: " + path);
                originals.Add(path, original);
            }

            if (checkAssembly && Directory.Exists(folder) && !originals.ContainsKey(layout.AssemblyReference))
                CheckAssemblyFolder(folder, layout);

            return originals;
        }

        // An asmref changes the assembly of all scripts beneath the destination.
        private void CheckAssemblyFolder(string folder, OutputLayout layout)
        {
            var expected = new HashSet<string>(layout.Paths.Select(FullPath), StringComparer.Ordinal);
            var directories = new Stack<string>();
            directories.Push(folder);
            while (directories.Count != 0)
            {
                foreach (string path in Directory.EnumerateFileSystemEntries(directories.Pop()))
                {
                    FileAttributes attributes = RejectLink(path);
                    if ((attributes & FileAttributes.Directory) != 0)
                    {
                        directories.Push(path);
                        continue;
                    }

                    string extension = Path.GetExtension(path).ToLowerInvariant();
                    if (!expected.Contains(path) && (extension == ".cs" || extension == ".asmdef" || extension == ".asmref"))
                        throw new IOException("Choose a dedicated output folder. Found unrelated code: " + path);
                }
            }
        }

        private static FileAttributes RejectLink(string path)
        {
            FileAttributes attributes = File.GetAttributes(path);
            if ((attributes & FileAttributes.ReparsePoint) != 0)
                throw new IOException("Cannot generate through symbolic links or junctions: " + path);
            return attributes;
        }

        private static string ReadText(byte[] bytes)
        {
            using (var reader = new StreamReader(new MemoryStream(bytes), Utf8, true))
                return reader.ReadToEnd().Replace("\r\n", "\n");
        }

        private static void WriteAtomically(string path, byte[] content, bool replace)
        {
            string temporary = path + ".ssg-" + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllBytes(temporary, content);
                if (replace) File.Replace(temporary, path, null);
                else File.Move(temporary, path);
            }
            finally
            {
                if (File.Exists(temporary)) File.Delete(temporary);
            }
        }
    }
}
