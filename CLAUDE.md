# CLAUDE.md — Runtime 演出タイムライン

## プロジェクト概要

Unity の **runtime（ビルド上）で動くタイムライン/シーケンサーのライブラリ**を作る。
タイムライン UI（コンポーネント）と、UI で作ったデータを再生する評価エンジンを提供する。
Unity Editor 標準の Timeline は Editor 専用のため使わない（または再生部分のみ参考にする）。

- **ライブラリの利用者**: ゲーム側のプログラマ。`Clip` / `Marker` を継承して独自データを定義し、`ClipBehaviour<TClip>` で振る舞いを書く（MonoBehaviour に近い拡張）。
- **最終的なユーザー**: 演出担当者（プランナー、アーティスト）。Unity Editor の知識は前提にしない。
- **用途**: カットシーンやスキル演出などを、実際のゲーム画面でプレビューしながら作成する。

### スコープ
- 含む: タイムライン UI、独自データを編集するインスペクタ、編集と Undo、再生と評価、独自データ/振る舞いの拡張点。
- 含まない: 永続化（JSON など）。モデルの保存と読み込みは利用側が行う。

## リポジトリ構成

このリポジトリは UPM パッケージ **`com.naninunenoy.timelineui`** を開発・公開するための Unity プロジェクト。
ライブラリ本体は embedded package として `Packages/` 以下に置く。

```
Packages/com.naninunenoy.timelineui/   # 公開するパッケージ本体（ここだけが配布物）
  package.json                         # バージョンはここで管理（CHANGELOG.md と揃える）
  Runtime/Core/     TimelineUI.Core.asmdef      # モデル・編集・時間（UnityEngine を参照しない）
  Runtime/Playback/ TimelineUI.Playback.asmdef  # 再生と評価（Core に依存）
  Runtime/View/     TimelineUI.View.asmdef      # UI Toolkit の UI（Core に依存）
  Editor/           TimelineUI.Editor.asmdef    # Editor 専用コード
  Tests/{Core,Playback,View}/                   # asmdef ごとのテスト
  Tests/Editor/     TimelineUI.Editor.Tests.asmdef
  Documentation~/                      # Unity にインポートされないドキュメント
Assets/Sandbox/                        # 動作確認用。パッケージには含めない
```

- ライブラリのコードは必ず `Packages/com.naninunenoy.timelineui` 以下に書く。`Assets/` に置かない。
- Runtime アセンブリは `UnityEditor` を参照しない。Editor 依存のコードは `Editor/` に分ける。
- パッケージ内のファイルを追加したら `.meta` もコミットする（embedded package は GUID が配布先でも使われる）。
- 配布は git URL（`?path=Packages/com.naninunenoy.timelineui`）と `v0.1.0` 形式のタグで行う。

### アセンブリ・フォルダと namespace

| アセンブリ | フォルダ | namespace | 内容 |
|---|---|---|---|
| Core | `Core/Time/` | `TimelineUI` | `TimeTick`、`FrameRate`、`TimeRange`、`TimeConversion`（tick と秒・フレーム・表示文字列の変換はここだけ） |
| Core | `Core/Model/` | `TimelineUI.Model` | `Sequence`、`Track<TItem>`、`TrackItem`（Clip / Keyframe / Marker の基底）、`ModelChange`、`ITimelineModelSource` |
| Core | `Core/Editing/` | `TimelineUI.Editing` | `EditOperation` の各型、`ICommand` の実装、`CommandHistory`、`TimelineController`、`ClipboardContent` |
| Playback | `Playback/` | `TimelineUI.Playback` | `ClipBehaviour<TClip>`、`ClipBehaviourRegistry`、`SequenceEvaluator`、`TimelinePlayer`、`IBindingResolver`、`IPropertyApplier`、`StateRecorder`、`SceneObjects`、`ITimelineSource` |
| View | `View/` | `TimelineUI.View` | `TimelineViewState`、`TimeAxis`（時間とピクセルの変換はここだけ）、`Snapper`、`TimelineView`、`View/Lanes/` のレーンと `TrackLaneRegistry`、`View/Inspector/` の `ItemInspector` と `FieldEditorRegistry` |
| Editor | `Editor/` | `TimelineUI.Editor` | `TimelinePreviewWindow`（Play Mode 外での編集とプレビュー） |

- **Core は `noEngineReferences: true`**。UnityEngine を使うコードを Core に書かない。
- **Playback と View は互いを参照しない。** 両者をつなぐのは利用側（例: `Assets/Sandbox` の `PlaybackViewLink`）。
- 1パッケージに複数の asmdef を置く。パッケージを分けるのは依存や配布の単位が変わるときだけ。
- 新しいトラック種別の表示は `TrackLaneFactory<TTrack>` を実装して `TrackLaneRegistry` に登録する（`[TrackLaneFactory]` 属性と `RegisterFromAttributes()` でも可）。
- Core と Playback のテストは Unity の外でも動くように、UnityEngine のネイティブ機能に依存しないロジックを対象にする。

## ベンチマーク（参照先）

UX と構造の判断に迷ったら、以下の順で参照する。

1. **Unity Timeline**: 同じ用途のツール。Track / Clip / Marker の構造、バインディング、Signal の考え方を踏襲する。
2. **Unreal Sequencer**: プロパティトラック、カメラカット、サブシーケンス、Channel の設計を参考にする。
3. **Theatre.js**: キーフレームとカーブ編集の UX、transaction による変更の流れを参考にする。
4. **After Effects / Blender**: ドープシートとグラフエディタの操作感の基準。

NLE（動画編集ソフト）特有の ripple / roll / slip / slide 編集は優先度を下げる（Non-goals を参照）。

## アーキテクチャ

3層に分け、責務を混ぜない。

| 層 | 内容 | 保存 | Undo 対象 |
|---|---|---|---|
| **Model** | Sequence / Track / Clip / Keyframe / Marker（利用側のサブクラスを含む） | 利用側が行う | する |
| **ViewState** | ズーム、スクロール、選択、再生ヘッド、ループ範囲、スナップ設定 | しない（任意で別保存） | しない |
| **Evaluator** | 「時刻 t → シーン状態」を適用する評価エンジン | — | — |

### データの流れ（一方向）

```
UI ──(EditOperation: 編集の意図)──▶ Controller ──(Command 実行)──▶ Model
 ▲                                                                │
 └──────────────(ModelChange: 変更通知)───────────────────────────┘
```

- **UI はモデルを直接書き換えない。** 必ず `EditOperation` を発行し、Controller が `Command` に変換して実行する。
- Undo/Redo、ファイルの再読み込み、外部からの変更は、すべて `ModelChange` の同じ経路で UI に届く。
- ドラッグ操作は **Begin / Update / Commit / Cancel** の4段階に分ける。
  - `Update` はプレビュー評価のみ行い、Undo には積まない。
  - `Commit` で Command を **1つだけ** Undo スタックに積む。
  - `Cancel` で開始前の状態に戻す。

## 設計ルール

### 時間
- 時間は **整数 tick（`TimeTick`、`long`）** で持つ。float 秒は表示や外部 API の境界でだけ使う。
- tick とフレーム、秒、ピクセルの変換は1か所（変換ユーティリティ）に集約する。UI 内で独自に変換しない。
- **モデル（時間）とビュー（ピクセル座標）の変換層** を明確に分ける。ズームやスナップはこの層の上で実装する。

### ID
- Sequence / Track / Clip / Keyframe / Marker はすべて **一意の `string Id`** を持つ。
- 選択、Undo、変更通知は ID で要素を指す。オブジェクト参照を UI に長く保持させない。

### バインディング
- シーンオブジェクトへの直接参照はシリアライズしない。Track は `BindingId` を持ち、ロード時に解決する。
- 解決に失敗したバインディングはエラーにせず、UI 上で「未解決」として表示する。

### 評価の決定性
- 評価は **差分の積み上げではなく、時刻 t の関数** として実装する。任意の時刻へシークしても同じ結果になること。
- パーティクルは `ParticleSystem.Simulate(t)`、アニメーションは `AnimationClip.SampleAnimation` など、時刻指定の評価に寄せる。
- シーク不可能な副作用（SE 再生、イベント発火）はマーカーとして扱い、通常再生時のみ発火させる。スクラブ中に発火するかどうかは設定で切り替え可能にする。

### データと振る舞いの分離
- 独自データは `Clip` / `Marker` のサブクラスに持たせる（public parameterless constructor が必要）。参照型のフィールドを持つなら `OnCloned` で複製する。
- 振る舞いは `ClipBehaviour<TClip>` に書き、`ClipBehaviourRegistry` に登録する（`RegisterFromAssemblies` でも可）。モデルに振る舞いを持たせない。
- 呼び出し順は OnCreate →（OnEnter → Evaluate… → OnExit）× n → OnDestroy。
  - `Evaluate` は時刻の関数にする。生成・破棄などシークで戻せない処理は OnEnter / OnExit に置く。
  - シーク（`SequenceEvaluator.Evaluate`）では飛び越えたクリップに Enter/Exit を呼ばない。アクティブなクリップの集合は時刻だけで決まる。
  - 再生（`Advance`）では1ステップ内に始まって終わるクリップにも Enter → Exit を呼ぶ。
  - Exit は Enter より先に、入った順の逆で呼ぶ。クリップの削除・ミュート・Reset でも Exit が呼ばれる。
- シーンの状態を変える前に `StateRecorder`（`ClipContext.State` / `PropertyContext.State`）で記録する。記録した値は、記録したトラック・クリップの削除・ミュート時と `SequenceEvaluator.Reset` 時に元へ戻る（プレビュー終了でシーンを元に戻すため）。クリップの終了時に戻すのは従来どおり OnExit の役目。
- 振る舞いは Play Mode 外（エディタのプレビュー）でも動くように書く。オブジェクトの生成・破棄は `SceneObjects.MarkTemporary` / `SceneObjects.Destroy` を使い、`Renderer.material` ではなく `MaterialPropertyBlock` を使う。

### 拡張性
- トラック種別の表示、クリップの振る舞いは、**属性とリフレクションで登録** できる仕組みにする。新しい種別の追加で UI のコアを変更しなくて済むこと。
- リフレクションはレジストリの中に閉じ込める。将来 Source Generator で登録コードやインスペクタを生成する余地を残すため。
- 独自データの編集項目は `ItemField` が列挙する（public なフィールドと読み書きできるプロパティ。`[HideInItemInspector]` / `[NonSerialized]` / `[HideInInspector]` で除外）。インスペクタはそれを `SetItemField` 操作として発行し、モデルを直接書き換えない。新しい値の型の編集 UI は `FieldEditorRegistry` に `FieldEditor` を登録して追加する。
- IL2CPP のストリッピングに注意する（`[Preserve]` か明示登録）。

### UI 実装
- **UI Toolkit** を使う。ルーラー、カーブ、波形などのカスタム描画は `generateVisualContent` / `Painter2D` を使う。
- 画面外のクリップとキーは描画しない（仮想化）。長尺で大量の要素がある場合を想定する。
- Unity の `Undo` は Editor 専用のため使わない。Command パターンで自前実装する。

## 主要な型（スケッチ）

```csharp
public readonly struct TimeTick { public readonly long Value; }

// ---- Model ----
public class Sequence { public string Id; public TimeTick Duration; public List<Track> Tracks; }

public abstract class Track { public string Id, Name, BindingId; public bool Muted, Locked; }
public class ClipTrack     : Track { public List<Clip> Clips; }
public class PropertyTrack : Track { public string PropertyPath; public List<Keyframe> Keys; }
public class MarkerTrack   : Track { public List<Marker> Markers; }

public abstract class TrackItem { public string Id; public TimeTick Time; }
public class Clip     : TrackItem { public TimeTick Start, Length; }          // 利用側が継承して独自データを足す
public class Keyframe : TrackItem { public float Value; public Tangent In, Out; }
public class Marker   : TrackItem { public string EventName; }               // 利用側が継承して独自データを足す

// ---- Playback ----
public abstract class ClipBehaviour<TClip> where TClip : Clip {
    protected virtual void OnCreate(); protected virtual void OnEnter(ClipContext c);
    protected virtual void Evaluate(ClipContext c); protected virtual void OnExit(ClipContext c);
    protected virtual void OnDestroy();
}

// ---- ViewState ----
public class TimelineViewState {
    public double PixelsPerSecond, ScrollTime; public float ScrollY;
    public TimeTick Playhead;
    public HashSet<string> SelectedIds;
    public (TimeTick start, TimeTick end)? LoopRange;
    public SnapSettings Snap;
}

// ---- UI → 外 ----
public interface ITimelineEvents {
    event Action<TimeTick> PlayheadScrubbed;
    event Action PlayRequested, PauseRequested;
    event Action<IReadOnlyCollection<string>> SelectionChanged;
    event Action<EditOperation> EditBegan, EditUpdated, EditCommitted, EditCanceled;
}

public abstract record EditOperation;
public record MoveItems(IReadOnlyList<string> Ids, TimeTick Delta, int TrackDelta) : EditOperation;
public record TrimClip(string ClipId, bool LeftEdge, TimeTick NewEdgeTime) : EditOperation;
public record AddKey(string TrackId, TimeTick Time, float Value) : EditOperation;
public record DeleteItems(IReadOnlyList<string> Ids) : EditOperation;

// ---- 外 → UI ----
public interface ITimelineModelSource {
    Sequence Current { get; }
    event Action<ModelChange> Changed;
}
public record ModelChange(IReadOnlyList<string> AddedIds,
                          IReadOnlyList<string> RemovedIds,
                          IReadOnlyList<string> ModifiedIds);
```

型名や細部は実装に合わせて変えてよいが、**3層の分離、ID ベースの参照、EditOperation の4段階、一方向のデータの流れ** は維持すること。

## 機能の優先順位

### Phase 0: 骨組み（最初に通す）
- [x] Model / ViewState / Evaluator / Controller の空実装をつなぐ
- [x] クリップを1つ表示し、ドラッグで移動して **Undo/Redo できる** ところまで通す

### Phase 1: 演出ツールの中核
- [x] 時間ルーラー（ズームに応じた目盛り、フレーム/タイムコード表示）
- [x] 再生ヘッド（スクラブ、フレーム送り、再生中の自動スクロール）
- [x] プロパティトラックとキーフレームの追加、移動、削除
- [x] マーカー（イベント）トラック
- [x] 選択（複数選択、ラバーバンド）、コピー＆ペースト、ショートカット
- [x] スナップ（クリップ端、キー、再生ヘッド、マーカー）
- [x] ループ範囲と範囲再生
- [x] 独自データ（Clip / Marker のサブクラス）と振る舞い（`ClipBehaviour`）の拡張
- ~~JSON 保存と読み込み~~（スコープ外にした。利用側が行う）
- [x] 独自データのインスペクタ（`ItemInspector`。Source Generator での生成は将来の候補）

### Phase 2: 演出の作り込み
- [ ] カーブエディタ（グラフ表示、タンジェント、イージングのプリセット）
- [ ] カメラトラックとカメラカット
- [ ] サブシーケンス（入れ子）
- [ ] トラックのミュート、ロック、ソロ、グループ化、並べ替え

### Non-goals（当面やらない）
- NLE 的な ripple / roll / slip / slide 編集
- 動画や音声の波形編集を主目的とする機能
- Unity Editor Timeline（`TimelineAsset`）との双方向互換
- 永続化（JSON などの保存形式）

## 作業時の注意（Claude 向け）

- 新しい編集操作を追加するときは、`EditOperation` → `Command`（Execute/Undo）→ `ModelChange` の3点セットで実装し、UI からモデルを直接触らない。
- 時間計算に float を持ち込まない。変換は変換ユーティリティを通す。
- 新しいトラック種別は、登録の仕組みを通して追加する。UI コアに種別ごとの分岐を書かない。
- 評価処理を書くときは「任意の時刻へシークして同じ結果になるか」を必ず確認する。可能ならシークの決定性をテストで担保する。
- asmdef の境界を守る。Core に UnityEngine を持ち込まない。Playback と View を互いに参照させない。
- static な可変状態や static event を持たない（レジストリなどはインスタンスにする）。Enter Play Mode Options でドメインリロードを切った「Reload Scene only」でも、前回の Play Mode の状態が残らないこと。
