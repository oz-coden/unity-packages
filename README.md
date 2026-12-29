# Unity Packages

Unity のプロジェクトに必要なパッケージを個別に追加できます。それぞれの導入手順と API はパッケージ名のリンクから確認できます。

| パッケージ | 用途 | 対象 Unity | パッケージ ID |
| --- | --- | --- | --- |
| [Dependency Graph](packages/dependency-graph/) | C# のフィールド参照と循環を可視化する Editor ウィンドウ | 2021.3+ | `com.oz-coden.dependencygraph` |
| [Marquee Text](packages/marquee-text/) | TextMeshProUGUI の横スクロール | 6000.0+ | `com.oz-coden.marqueetext` |
| [Safe String Generator](packages/safe-string-generator/) | タグ・レイヤー・ソートレイヤー・シーンの定数を生成 | 2021.3+ | `com.oz-coden.safestringgenerator` |

## Unity Package Manager

Git を利用できる環境で Unity の **Window → Package Manager**（Unity 6 では **Window → Package Management → Package Manager**）を開き、**+ → Add / Install package from git URL** を選択します。必要な URL を1つずつ貼り付けてください。

Choose **Add / Install package from git URL** in Unity Package Manager and paste one URL at a time. Git must be installed. The URLs below pin individual package versions.

**Dependency Graph 0.1.0**

```text
https://github.com/oz-coden/unity-packages.git?path=/packages/dependency-graph#dependency-graph/v0.1.0
```

**Marquee Text 1.0.1**

```text
https://github.com/oz-coden/unity-packages.git?path=/packages/marquee-text#marquee-text/v1.0.1
```

**Safe String Generator 2.0.0**

```text
https://github.com/oz-coden/unity-packages.git?path=/packages/safe-string-generator#safe-string-generator/v2.0.0
```

## 既存プロジェクトの移行 / Migration

プロジェクトをバックアップしてから、旧パッケージを新しいものに置き換えます。UPM で導入済みの場合は Unity を閉じ、プロジェクトの `Packages/manifest.json` の該当する依存項目を、上記の新しい ID と URL に置き換えると、一度の再起動で切り替えられます。

- `com.github.oz-coden.marqueetext` → `com.oz-coden.marqueetext`
- `com.github.oz-coden.safestringgenerator` → `com.oz-coden.safestringgenerator`

Assets 以下に手動で導入した場合は、旧版の配布ファイルだけを取り除いてください。生成したコードや利用側のスクリプトは削除しません。再起動後はコンパイル結果と既存シーンの参照を確認してください。

Back up the project first. For an existing Git dependency, close Unity and replace both the old ID and URL in the project's `Packages/manifest.json`. For a manual install, remove only the old package files before adding the Git dependency. Keep generated code and project scripts. Check compilation and scene references after reopening. Marquee Text and Safe String Generator retain the original script GUIDs and assembly names.

## Development

Run `python3 tests/validate.py` and `sh tests/run.sh` with Python 3 and Mono installed. The checks cover package metadata, assembly boundaries, GUID uniqueness and engine-independent C# behavior. To check the Unity integration, install each URL in a clean project, open **Tools → Dependency Graph**, test scrolling on a narrow TextMeshProUGUI element, and verify generation under **Project Settings → Safe String Generator**.

Each package has its own changelog and version. After updating a package, bump its manifest version and update its changelog and the URL above. Run the **Unity packages** workflow manually on main or include `[tag packages]` in the main commit message to create missing package tags after checks pass. Existing tags are never moved.

## License

Each package includes its own MIT license.
