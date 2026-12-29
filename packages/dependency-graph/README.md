# Dependency Graph

C# スクリプト間のフィールド参照を Unity Editor でたどれます。たとえば `Player` に `List<Weapon[]>` 型のフィールドがあると、通常表示では `Player → Weapon` と表示されます。

**Unity 2021.3+** · `com.oz-coden.dependencygraph` · [Changelog](CHANGELOG.md) · [MIT](LICENSE.md)

## 導入 / Install

Unity Package Manager の **Add / Install package from git URL** に貼り付けます。旧版を手動でコピーしていた場合は、メニューの重複を避けるため先に旧版を取り除いてください。

```text
https://github.com/oz-coden/unity-packages.git?path=/packages/dependency-graph#dependency-graph/v0.1.1
```

## 使い方 / Explore

コンパイル完了後に **Tools → Dependency Graph** を開きます。検索欄には型名、名前空間、アセンブリ名、スクリプトのパスの一部を指定できます。

| 操作 | 用途 |
| --- | --- |
| Neighbors | 検索結果に直接の参照元と参照先を追加 |
| Hide isolated | どの型とも接続していない型を除外 |
| Reverse | 矢印と左右の配置を反転。参照される側から利用元を探すときに使用 |
| Fit / Rescan | グラフを画面内に収める / スクリプトを再取得 |
| Open script | 対象のスクリプトを開く |

**Uses** は参照先の型数、**Used by** は参照元の型数です。数値にカーソルを合わせるとフィールド名と参照先を確認できます。同じ相手への複数の参照は1本にまとめます。

- 型数の集計は検索前のグラフ全体が対象です。ステータスの線の本数と循環判定は表示範囲だけが対象です。
- 同じ循環グループには同じ番号と ↻ が付きます。自己参照は線を引かず、印と詳細で示します。
- 表示上限は350型・1,500本です。超えた場合は検索条件を絞るか **Neighbors** をオフにします。読み込みエラーの対象は Console で確認できます。

## 解析範囲 / Scope

`Assets` 以下の C# スクリプトから `MonoScript.GetClass()` で取得できる型を調べます。`Editor`、`Plugins`、`ThirdParty` フォルダは除外します。ファイル内の追加の型など、取得できない型は表示されません。

各型自身が宣言したインスタンスフィールドが対象です。非公開フィールド、自動プロパティのバッキングフィールド、配列、入れ子のジェネリック型引数を含みます。継承したフィールド、静的フィールド、メソッド呼び出し、実行時のデータの流れは対象外です。表示には Unity の実験的な GraphView API を使用します。

## Quick start

Install the Git URL in Unity Package Manager and open **Tools → Dependency Graph**. A field of type `List<Weapon[]>` on `Player` produces one edge from Player to Weapon. Search by type, namespace, assembly or path. **Neighbors** includes direct users and targets. **Reverse** flips the display direction. Hover over counts for fields, click **Open script** to inspect the source, and use **Rescan** after changes.

The scan covers declared instance fields on types returned by `MonoScript.GetClass()` under `Assets`, including private fields, arrays and nested generic arguments. Editor, Plugins and ThirdParty folders, static and inherited fields, calls and runtime flow are excluded. Node counts cover the full scan. Edges and cycle groups (↻) reflect the visible graph. Self references use markers only. Filter to at most 350 types and 1,500 edges. Check the Console for load errors.
