# Dependency Graph

Unity Editor で C# スクリプトのフィールド参照を調べます。たとえば `Player` に
`List<Weapon[]>` 型のフィールドがあれば、通常表示は `Player → Weapon` です。

## 導入

Unity 2021.3 以降の Package Manager で **+ → Add package from git URL** を選びます。

```text
https://github.com/oz-coden/unity-packages.git?path=/packages/dependency-graph
```

以前のスクリプトを Assets にコピーしていた場合は、同名のメニューが重複するため先に取り除いてください。

## 調べ方

1. スクリプトのコンパイル完了後に **Tools → Dependency Graph** を開きます。
2. 検索欄に型名、名前空間、アセンブリ名、またはパスの一部を入力します。**Neighbors** は直接参照する型と直接参照される型を追加します。**Hide isolated** はどの型とも接続のない型を隠します。
3. 左から右に参照をたどります。**Reverse** で向きが反転します。ノードの数値にマウスを合わせると、参照元のフィールド名と参照先を確認できます。**Open script** でソースを開きます。
4. 同じ循環グループの型には同じ番号と ↻ が付きます。自己参照は線を引かずに印と詳細で示します。**Fit** で全体を表示し、ファイル変更後は **Rescan** で再取得します。

## 解析範囲

- 対象は Assets 以下の .cs から `MonoScript.GetClass()` が返す型です。Editor、Plugins、ThirdParty フォルダーは除きます。1ファイル内の追加の型など、取得できない型は表示されません。
- 各型が宣言したインスタンスフィールドを調べます。非公開フィールド、自動プロパティのバッキングフィールド、配列、ジェネリックの型引数を含みます。継承したフィールド、静的フィールド、メソッド呼び出し、実行時のデータの流れは対象外です。
- 数値は検索前の参照先・参照元の型数です。循環の判定は表示中の型に限ります。表示が350型を超えたら条件を絞ってください。表示の操作でソースやシーンは変更されません。
- Unity の実験的な GraphView API を使用します。Editor 専用です。

## English

Install the Git URL above in Unity Package Manager. Remove any manually copied version first. After compilation, open **Tools → Dependency Graph**. Search by type, namespace, assembly or path. **Neighbors** includes direct users and targets. **Reverse** flips the display direction. Hover over the counts for field names or choose **Open script**. Use **Rescan** after file changes.

The graph follows declared instance fields, including private and compiler-generated fields, arrays and nested generic arguments. For example, a field of type `List<Weapon[]>` on `Player` gives one link from Player to Weapon. Counts refer to distinct types across the full scan. Cycle markers (↻) apply to the visible subgraph and include self-references.

Only types returned by `MonoScript.GetClass()` for C# scripts under Assets are scanned. Editor, Plugins and ThirdParty folders, inherited and static fields, calls and runtime flow are excluded. Narrow the search above 350 visible types. This Editor-only tool uses Unity's experimental GraphView API.
