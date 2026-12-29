# Safe String Generator

Unity のタグ、レイヤー、ソートレイヤー、シーンを C# の定数として参照できます。Inspector で値を選ぶための属性も利用できます。

**Unity 2021.3+** · `com.oz-coden.safestringgenerator` · [Changelog](CHANGELOG.md) · [MIT](LICENSE.md)

## 導入 / Install

Unity Package Manager の **Add / Install package from git URL** に貼り付けます。

```text
https://github.com/oz-coden/unity-packages.git?path=/packages/safe-string-generator#safe-string-generator/v2.0.1
```

初回の生成後、`Assets/Scripts/SafeStringGenerator` に4つの `.g.cs` と `.asmref` ができます。独自の asmdef から使う場合は `SafeStringGenerator.Runtime` を参照してください。

## 定数を使う / Generated constants

`Player` タグ、`Default` レイヤーとソートレイヤー、ビルド対象の `Assets/Scenes/World1/Battle.unity` があるプロジェクトの例です。

```csharp
using SafeStringGenerator.Generated;

public static class GameReferences
{
    public const string PlayerTag = Tags.Player;
    public const int DefaultLayer = Layers.Default;
    public const string SortingName = SortingLayers.Names.Default;
    public const int SortingId = SortingLayers.Ids.Default;
    public const string BattlePath = Scenes.Scenes_2.World1.Battle.Path;
}
```

- `BattlePath` の値は `"Assets/Scenes/World1/Battle"` です。`SceneManager.LoadScene(GameReferences.BattlePath)` のように使えます。無効なシーンや見つからないシーンは生成対象外です。
- フォルダ名の `Scenes` が外側のクラス名と重なるため、内側は `Scenes_2` になります。記号や日本語を含む名前も変換されるので、生成ファイルか入力補完で確認してください。
- `Layers.Default` はレイヤー番号です。ビットマスクが必要な API では `1 << Layers.Default` を使います。

## Inspector で選ぶ / Inspector selectors

`using SafeStringGenerator;` を追加し、シリアライズされるフィールドに属性を付けます。

| 属性 / Attribute | 型 / Type | 保存する値 / Stored value |
| --- | --- | --- |
| `[TagSelector]` | `string` | タグ名 / Tag name |
| `[LayerSelector]` | `int` | レイヤー番号 / Layer index |
| `[SortingLayerSelector]` | `string` / `int` | ソートレイヤー名または ID / Name or ID |
| `[SceneSelector]` | `string` | 拡張子を除いたパス / Scene path without extension |

## 生成先と更新 / Output and updates

- 設定やシーン一覧の変更を検出して再生成します。手動で更新するには **Tools → Safe String Generator → Generate All** を選びます。
- **Edit → Project Settings → Safe String Generator** から出力先を変更できます。`.asmref` が配下のコードの所属先を決めるため、`Assets` 以下に専用フォルダを用意してください。生成ファイルは直接編集しないでください。
- 生成コードを参照するプロジェクトを共有する場合は、初回コンパイル時に定数を解決できるよう、生成ファイルと対応する `.meta` も一緒に管理してください。

## Quick start

Install the Git URL above with Unity Package Manager. Reference `SafeStringGenerator.Runtime` from custom assembly definitions. For the example, enable `Assets/Scenes/World1/Battle.unity` in the build scene list. The folder becomes `Scenes_2` because the enclosing class already uses `Scenes`. The generated path retains the original folder name.

Use the attributes in the table with `using SafeStringGenerator;`. Changes trigger regeneration automatically. To force a refresh, choose **Tools → Safe String Generator → Generate All**. Keep the output directory dedicated to generated code because its assembly reference covers child folders. Change it in **Edit → Project Settings → Safe String Generator**. Commit the generated files and their metadata if other code needs them on the first compile.
