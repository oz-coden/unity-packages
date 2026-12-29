# Unity Packages

Unity Package Manager（UPM）から必要なものだけを導入できます。各パッケージは独立してバージョンを管理しています。使い方とサンプルはパッケージ名のリンクから確認できます。

| パッケージ | 用途 | 対象 Unity | パッケージ ID |
| --- | --- | --- | --- |
| [Dependency Graph](packages/dependency-graph/) | C# のフィールド参照と循環を可視化する Editor ウィンドウ | 2021.3+ | `com.oz-coden.dependencygraph` |
| [Marquee Text](packages/marquee-text/) | TextMeshProUGUI の横スクロール | 6000.0+ | `com.oz-coden.marqueetext` |
| [Safe String Generator](packages/safe-string-generator/) | タグ・レイヤー・ソートレイヤー・シーンの定数を生成 | 2021.3+ | `com.oz-coden.safestringgenerator` |

## 導入 / Install

Git を利用できる環境で Unity の **Window → Package Manager**（Unity 6 では **Window → Package Management → Package Manager**）を開き、**+ → Add / Install package from git URL** を選択します。必要な URL を1つずつ貼り付けてください。

Choose **Add / Install package from git URL** in Unity Package Manager and paste one URL at a time. Git must be installed. The URLs below pin individual package versions.

**Dependency Graph 0.1.1**

```text
https://github.com/oz-coden/unity-packages.git?path=/packages/dependency-graph#dependency-graph/v0.1.1
```

**Marquee Text 1.0.2**

```text
https://github.com/oz-coden/unity-packages.git?path=/packages/marquee-text#marquee-text/v1.0.2
```

**Safe String Generator 2.0.1**

```text
https://github.com/oz-coden/unity-packages.git?path=/packages/safe-string-generator#safe-string-generator/v2.0.1
```

## 更新と移行 / Updates and migration

同じ ID のパッケージを更新する場合は、プロジェクトの `Packages/manifest.json` で該当する Git URL を上記のものに差し替えます。末尾のタグでバージョンを固定しているため、他のパッケージはそのまま使えます。

To update one package, replace its Git URL in `Packages/manifest.json` with the corresponding URL above. Other package versions stay pinned.

### 旧リポジトリからの移行 / Previous repositories

プロジェクトをバックアップしてから、旧パッケージを新しいものに置き換えます。UPM で導入済みの場合は Unity を閉じ、プロジェクトの `Packages/manifest.json` の該当する依存項目を、上記の新しい ID と URL に置き換えると、一度の再起動で切り替えられます。

- `com.github.oz-coden.marqueetext` → `com.oz-coden.marqueetext`
- `com.github.oz-coden.safestringgenerator` → `com.oz-coden.safestringgenerator`

Assets 以下に手動で導入した場合は、旧版の配布ファイルだけを取り除いてください。生成したコードや利用側のスクリプトは削除しません。再起動後はコンパイル結果と既存シーンの参照を確認してください。

Back up the project first. For an existing Git dependency, close Unity and replace both the old ID and URL in the project's `Packages/manifest.json`. For a manual install, remove only the old package files before adding the Git dependency. Keep generated code and project scripts. Check compilation and scene references after reopening. Marquee Text and Safe String Generator retain the original script GUIDs and assembly names.

## 開発と検証 / Development

Python 3 と Mono（`mcs`、`mono`）が使える環境でリポジトリのルートから実行します。

```sh
python3 tests/validate.py
sh tests/run.sh
```

The checks validate install URLs, manifests, assembly references and asset GUIDs. They also exercise graph selection and layout, marquee timing and generated file handling, and compile the Safe String Generator example. Use a clean Unity project for the Editor checks below.

| パッケージ | Unity Editor での確認 / Editor checks |
| --- | --- |
| Dependency Graph | **Tools → Dependency Graph** で検索し、**Neighbors** と **Reverse** を切り替えて、参照元と参照先を確認 |
| Marquee Text | 幅を固定した TMP ラベルで長文と短文を切り替え、各モードで **Preview** を停止した後と Play Mode に入った後の表示を確認 |
| Safe String Generator | **Generate All** で定数を確認し、設定から出力先を移動して `.meta` の GUID と既存の参照が維持されることを確認 |

To publish a new package version, update its manifest, changelog and both README URLs. Run the **Unity packages** workflow on `main` or include `[tag packages]` in the main commit message. After the checks pass, the workflow creates missing version tags without moving existing ones.

## License

Each package includes its own MIT license.
