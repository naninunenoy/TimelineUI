# CLAUDE.md — Runtime 演出タイムライン

## プロジェクト概要

Unity の **runtime（ビルド上）で動く演出作成ツール**のタイムライン/シーケンサー UI と、その評価エンジンを作る。
Unity Editor 標準の Timeline は Editor 専用のため使わない（または再生部分のみ参考にする）。

- **想定ユーザー**: 演出担当者（プランナー、アーティスト）。Unity Editor の知識は前提にしない。
- **用途**: カットシーンやスキル演出などを、実際のゲーム画面でプレビューしながら作成する。

## リポジトリ構成

このリポジトリは UPM パッケージ **`com.naninunenoy.timelineui`** を開発・公開するための Unity プロジェクト。
ライブラリ本体は embedded package として `Packages/` 以下に置く。

```
Packages/com.naninunenoy.timelineui/   # 公開するパッケージ本体（ここだけが配布物）
  package.json                         # バージョンはここで管理（CHANGELOG.md と揃える）
  Runtime/    TimelineUI.asmdef        # runtime コード（namespace: TimelineUI）
  Editor/     TimelineUI.Editor.asmdef # Editor 専用コード
  Tests/Runtime/ TimelineUI.Tests.asmdef
  Tests/Editor/  TimelineUI.Editor.Tests.asmdef
  Documentation~/                      # Unity にインポートされないドキュメント
Assets/Sandbox/                        # 動作確認用。パッケージには含めない
```

- ライブラリのコードは必ず `Packages/com.naninunenoy.timelineui` 以下に書く。`Assets/` に置かない。
- Runtime アセンブリは `UnityEditor` を参照しない。Editor 依存のコードは `Editor/` に分ける。
- パッケージ内のファイルを追加したら `.meta` もコミットする（embedded package は GUID が配布先でも使われる）。
- 配布は git URL（`?path=Packages/com.naninunenoy.timelineui`）と `v0.1.0` 形式のタグで行う。

### Runtime のフォルダと namespace

| フォルダ | namespace | 内容 |
|---|---|---|
| `Core/` | `TimelineUI` | `TimeTick`、`FrameRate`、`TimeRange`、`TimeConversion`（tick と秒・フレーム・表示文字列の変換はここだけ） |
| `Model/` | `TimelineUI.Model` | `Sequence`、`Track<TItem>`、`ITrackItem`（Clip / Keyframe / Marker）、`ModelChange` |
| `Editing/` | `TimelineUI.Editing` | `EditOperation` の各型、`ICommand` の実装、`CommandHistory`、`TimelineController`、`ClipboardContent` |
| `Evaluation/` | `TimelineUI.Evaluation` | `SequenceEvaluator` と、トラック種別ごとの `ITrackEvaluator` |
| `Playback/` | `TimelineUI.Playback` | `TimelinePlayer`（再生ヘッドを進め、評価し、マーカーを発火する。UI ではない） |
| `Tracks/` | `TimelineUI.Tracks` | `TrackDefinition` と `TrackRegistry`（トラック種別の登録。JSON 名・保存形式・レーン UI をまとめる） |
| `Serialization/` | `TimelineUI.Serialization` | `SequenceSerializer`（Newtonsoft.Json。時間は tick の整数で保存） |
| `View/` | `TimelineUI.View` | `TimelineViewState`、`TimeAxis`（時間とピクセルの変換はここだけ）、`Snapper`、`TimelineView`、`View/Lanes/` のレーン |

- 新しいトラック種別は `TrackDefinition<TTrack>` を実装して `TrackRegistry` に登録する（`[TrackDefinition]` 属性と `RegisterFromAttributes()` でも可）。評価が必要なら `TrackEvaluator<TTrack>` も足す。
- `Tests/Runtime` のテストは Unity の外でも動くように、UnityEngine のネイティブ機能に依存しないロジックを対象にする。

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
| **Model** | Sequence / Track / Clip / Keyframe / Marker | する（JSON） | する |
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

### シリアライズ
- runtime では ScriptableObject アセットを作れないため、保存形式は **JSON**。
- Editor からも同じ JSON を読めるようにしておく（将来ビルドに組み込むため）。
- 形式にはバージョン番号を持たせ、マイグレーションを可能にする。

### 拡張性
- トラック種別とアニメーション可能なプロパティは、**属性とリフレクションで登録** できる仕組みにする。新しい種別の追加で UI のコアを変更しなくて済むこと。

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

public class Clip     { public string Id; public TimeTick Start, Length; public string PayloadJson; }
public class Keyframe { public string Id; public TimeTick Time; public float Value; public Tangent In, Out; }
public class Marker   { public string Id; public TimeTick Time; public string EventName; public string PayloadJson; }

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
- [x] JSON 保存と読み込み

### Phase 2: 演出の作り込み
- [ ] カーブエディタ（グラフ表示、タンジェント、イージングのプリセット）
- [ ] カメラトラックとカメラカット
- [ ] サブシーケンス（入れ子）
- [ ] トラックのミュート、ロック、ソロ、グループ化、並べ替え

### Non-goals（当面やらない）
- NLE 的な ripple / roll / slip / slide 編集
- 動画や音声の波形編集を主目的とする機能
- Unity Editor Timeline（`TimelineAsset`）との双方向互換

## 作業時の注意（Claude 向け）

- 新しい編集操作を追加するときは、`EditOperation` → `Command`（Execute/Undo）→ `ModelChange` の3点セットで実装し、UI からモデルを直接触らない。
- 時間計算に float を持ち込まない。変換は変換ユーティリティを通す。
- 新しいトラック種別は、登録の仕組みを通して追加する。UI コアに種別ごとの分岐を書かない。
- 評価処理を書くときは「任意の時刻へシークして同じ結果になるか」を必ず確認する。可能ならシークの決定性をテストで担保する。
