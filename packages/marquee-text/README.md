# Marquee Text

Canvas 上の `TextMeshProUGUI` で、枠に収まらないテキストだけを横にスクロールします。短い文字列は元のラベルで表示します。

**Unity 6000.0+** · `com.oz-coden.marqueetext` · [Changelog](CHANGELOG.md) · [MIT](LICENSE.md)

## 導入 / Install

Unity Package Manager の **Add / Install package from git URL** に貼り付けます。

```text
https://github.com/oz-coden/unity-packages.git?path=/packages/marquee-text#marquee-text/v1.0.2
```

1. Canvas の下に **Text - TextMeshPro** を作成し、RectTransform の幅を表示したい範囲に合わせます。
2. 同じオブジェクトに **Marquee Text (TextMeshPro)** を追加します。切り抜きには `RectMask2D` を使用します。
3. 1行の長いテキストを入力し、Inspector の **Preview** で動きを確認します。**Stop Preview** で元の表示に戻ります。

Unity UI 2.0.0 が依存関係に含まれます。対象は UI 用の `TextMeshProUGUI` です。3D 用の `TextMeshPro` には対応していません。

## 動きの設定 / Scrolling

| Scroll Mode | 動作 / Behavior | 専用設定 |
| --- | --- | --- |
| Continuous | 後ろに同じテキストが続く / Seamless loop | **Gap** でコピー間の余白を調整 |
| Restart | 全文が枠を出たら先頭に戻る / Scroll out and reset | **End Pause** で再開までの待ち時間を調整 |
| Ping Pong | 先頭と末尾の間を往復 / Bounce between ends | **End Pause** で両端の待ち時間を調整 |

**Direction** で左右、**Speed** で毎秒の移動量、**Start Delay** で開始までの秒数を指定します。ゲームを一時停止しても動かす場合は **Advanced → Use Unscaled Time** を有効にします。

## コードから操作する / Runtime API

同じ GameObject に付けたラベルと Marquee を操作する例です。独自の asmdef では `OzCoden.MarqueeText.Runtime` を参照し、TMP を直接使う場合は `Unity.TextMeshPro` と `UnityEngine.UI` も追加します。

```csharp
using TMPro;
using UnityEngine;
using Marquee = MarqueeText.MarqueeText;

[RequireComponent(typeof(Marquee))]
public sealed class NewsTicker : MonoBehaviour
{
    public void Show(string message)
    {
        GetComponent<TextMeshProUGUI>().text = message;
        var marquee = GetComponent<Marquee>();
        marquee.Speed = 80f;
        marquee.Restart();
    }
}
```

- テキスト変更は自動検出されます。`Restart()` は同じメッセージでも先頭から再生したいときに使います。
- `Pause()` でその場に止まり、`Play()` で続きから再生します。`IsPlaying` は再生の許可状態、`IsOverflowing` は直近の計測でテキストが幅を超えたかを示します。
- スクロールしない場合は、テキストに合わせて表示枠まで広がっていないか確認してください。判定には TMP の `preferredWidth` を使います。Auto Size を使用している場合は、固定サイズに切り替えると表示幅を確認しやすくなります。

## Quick start

Install the Git URL above using Unity Package Manager. Set a fixed width on a Canvas label, add **Marquee Text (TextMeshPro)** to the same object and use **Preview** with a long single line. The component uses `TextMeshProUGUI` and `RectMask2D`. It only scrolls when the preferred width exceeds the viewport.

Choose a mode in the table above. **Gap** sets the distance between copies. **End Pause** sets the wait at an edge. **Use Unscaled Time** lets scrolling continue at zero time scale. Assign text on the original label. Call `Pause()` and `Play()` to suspend and resume, or `Restart()` to start over with the initial delay.
