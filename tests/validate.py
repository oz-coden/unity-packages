"""Check each installable package and its stable Unity asset identifiers."""
import json
import re
from pathlib import Path

root = Path(__file__).resolve().parents[1] / "packages"
guids = {}
assemblies = set()
# Assembly names in Unity-Technologies/uGUI 6000.0, com.unity.ugui 2.0.0.
external = {"com.unity.ugui": {"UnityEngine.UI", "Unity.TextMeshPro", "Unity.TextMeshPro.Editor"}}
for package in sorted(root.iterdir()):
    if not package.is_dir():
        continue
    manifest = json.loads((package / "package.json").read_text())
    assert re.fullmatch(r"[a-z][a-z0-9-]*", package.name), package
    assert manifest["name"] == "com.oz-coden." + package.name.replace("-", ""), package
    assert re.fullmatch(r"[0-9]+\.[0-9]+\.[0-9]+", manifest["version"]), package
    assert manifest["license"] == "MIT" and (package / "LICENSE.md").exists(), package
    assert f"?path=/packages/{package.name}" in (package / "README.md").read_text(), package
    assert "## " + manifest["version"] in (package / "CHANGELOG.md").read_text(), package
    available = {json.loads(file.read_text(encoding="utf-8-sig"))["name"]
                 for file in package.rglob("*.asmdef")}
    for dependency in manifest.get("dependencies", {}):
        available.update(external.get(dependency, set()))
    for path in package.rglob("*"):
        if path.suffix == ".meta":
            assert path.with_suffix("").exists(), path
            match = re.search(r"^guid: ([a-f0-9]{32})$", path.read_text(), re.M)
            assert match, path
            guid = match.group(1)
            assert guid not in guids, (path, guids.get(guid))
            guids[guid] = path
        else:
            assert Path(str(path) + ".meta").is_file(), path
        if path.suffix == ".asmdef":
            asm = json.loads(path.read_text(encoding="utf-8-sig"))
            assert asm["name"] not in assemblies, path
            assemblies.add(asm["name"])
            missing = set(asm.get("references", [])) - available
            assert not missing, (path, missing)
            if "Editor" in path.relative_to(package).parts:
                assert asm["includePlatforms"] == ["Editor"], path
    print(f"{package.name}/v{manifest['version']}")
