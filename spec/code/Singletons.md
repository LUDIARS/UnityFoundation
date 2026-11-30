# シングルトンの作り方

シングルトンは、ゲームの実行中に同じ種類のものを一つだけ使いたいときの道具です。たとえば、どの画面からでも同じ効果音を鳴らす窓口に使えます。再生を止めてもう一度始めると、Foundation が前回の共有状態を初期化します。

## どちらを使うか

- シーンに置かない普通の C# クラスには `PlayModeSingleton<T>` を使います。
- シーンに置いたり、Inspector で値を設定したりするコンポーネントには `SingletonBehaviour<T>` を使います。

### 普通の C# クラス

```csharp
using Foundation.PlayMode;

public sealed class ScoreCounter
{
    private ScoreCounter() { }

    public static ScoreCounter Instance =>
        PlayModeSingleton<ScoreCounter>.GetOrCreate(() => new ScoreCounter());

    public int Total { get; set; }
}
```

最初に `Instance` を使ったときに作られ、その再生中は同じものが返ります。次の再生では、最初に使ったときに新しく作られます。外部イベントを購読する場合は、使い終わったときに購読を解除します。

### シーンのコンポーネント

`AmbiencePlayer.cs` の例です。

```csharp
using Foundation.PlayMode;

public sealed class AmbiencePlayer : SingletonBehaviour<AmbiencePlayer>
{
    protected override bool PersistAcrossScenes => true;
}
```

- 設定済みのものを使う場合は、有効な GameObject にコンポーネントを一つ置きます。再生中に `AmbiencePlayer.Instance` を取得すると、既存のものを使い、無ければ GameObject とコンポーネントを作ります。
- 同じ型が重複した場合は、先に登録した方を使います。重複側はコンポーネントだけを無効化して破棄します。ゲーム終了処理中に `Instance` を呼ぶと `null` が返ります。
- シーンをまたいで残したい型は `PersistAcrossScenes` を `true` にし、Hierarchy の一番上にある GameObject に置きます。既定の `false` ではシーンとともに破棄されます。
- 再生ごとに作り直す値の設定は `OnSingletonInitialize()` に書きます。イベント購読などの片付けには `OnSingletonDestroyed()` を使います。

## 共有する static を初期化する

シングルトン基底が初期化するのは、基底が持つ共有インスタンスです。自分で `static` な値を追加すると、その値の初期化処理も必要になります。同じクラスに、引数なしの `static void` メソッドを作って `[PlayModeReset]` を付けます。属性には初期化するフィールドや自動プロパティの名前を `nameof` で指定します。

```csharp
using Foundation.PlayMode;

public static class StageScore
{
    public static int Current { get; set; }

    [PlayModeReset(nameof(Current))]
    private static void ResetScore()
    {
        Current = 0;
    }
}
```

メソッドは Editor の再生開始時に自動で呼ばれます。ほかの型の初期化順には依存しないようにし、前回登録したイベントやキャッシュも処理の中で片付けます。

## Console の警告を確認する

1. Unity の **Tools > Foundation > Check Play Mode Static Fields** を選びます。
2. Console に出た型とフィールドの名前を確認し、初期化が必要なら上の例と同じように書きます。
3. 再生開始時の自動点検を切り替えるには **Edit > Project Settings > Foundation > Play Mode** を開きます。既定ではオンで、警告を出して再生を続けます。手動点検は設定にかかわらず使えます。

点検対象は Foundation のランタイムアセンブリ（`BasySystem`）です。Editor 専用アセンブリ、`const`、`readonly` のフィールドは対象外です。再生をまたいで意図的に残す値や、ランタイムのファイルで `#if UNITY_EDITOR` に囲んだ Editor 専用フィールドには、理由を付けて除外できます。

```csharp
[PlayModeResetIgnore("Editor の画面で選んだ表示モードを保持する")]
private static int _displayMode;
```

自動プロパティやフィールド形式のイベントには `[field: PlayModeResetIgnore("理由")]` を使うと、その値を保持するフィールドに属性が付きます。点検は登録された名前を照合します。初期化処理の中で実際に値を戻しているかは、コードとテストで確認します。

## よくある間違い

| 症状 | 確認すること |
| --- | --- |
| 再生し直しても前回の数値が残る | インスタンスの値はコンストラクターや `OnSingletonInitialize()` で戻します。自分で追加した `static` は `[PlayModeReset]` の対象に含めます。 |
| `readonly` にしたリストに前回の項目が残る | `readonly` でもリストの中身は変わります。再生ごとに空にする処理を書きます。 |
| 画面を切り替えたら見つからなくなった | シーンをまたいで使うものは `PersistAcrossScenes` を `true` にし、ルートに置きます。 |
| 自分の `Awake`、`OnEnable`、`OnDestroy` を追加したら動かなくなった | 基底クラスがこれらを使います。個別の初期化・片付けには `OnSingletonInitialize()` と `OnSingletonDestroyed()` を使います。 |
| アプリを閉じるときに `Instance` が `null` になる | 終了処理から新しいコンポーネントを作ることを防いでいます。解除や片付けには既に保持している参照を使います。 |

関連タスク `actio:db66fa40-3e86-4141-9874-f8b79f45119d`。
