# Changelog

All notable changes to this package will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Added

- Three assemblies: `TimelineUI.Core` (model, editing, time; no UnityEngine), `TimelineUI.Playback` and `TimelineUI.View`.
- Model: clip, property (keyframe) and marker tracks. Clips and markers can be subclassed to carry user data
  (`ClipTrack.DefaultClipType`, `MarkerTrack.DefaultMarkerType`, `AddClip` / `AddMarker` with a type).
- Edit operations with undo/redo: move, delete, add clip/key/marker, copy/cut/paste.
- Playback: `ClipBehaviour<TClip>` (OnCreate / OnEnter / Evaluate / OnExit / OnDestroy) and `ClipBehaviourRegistry`,
  a stateful `SequenceEvaluator`, `TimelinePlayer` (play, seek, loop, marker events) independent of the UI,
  `IBindingResolver` / `BindingTable` and `IPropertyApplier` (with `PropertyContext`).
- Playback: `StateRecorder` (`ClipContext.State`, `PropertyContext.State`) remembers scene state before it is changed
  and puts it back when the track or clip is removed or muted, and on `SequenceEvaluator.Reset`
  (`SequenceEvaluator.RecordState`, on by default).
- View: time ruler, playhead scrubbing and frame stepping, auto-scroll, loop range, multi-selection,
  rubber band, keyboard shortcuts, snapping. Track types are shown through `TrackLaneFactory` / `TrackLaneRegistry`.

## [0.1.0] - 2026-12-05

### Added

- Initial package structure.
