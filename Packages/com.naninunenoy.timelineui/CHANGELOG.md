# Changelog

All notable changes to this package will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Added

- Clip, property (keyframe) and marker tracks, registered through `TrackDefinition` / `TrackRegistry`.
- Edit operations with undo/redo: move, delete, add clip/key/marker, copy/cut/paste.
- Time ruler with zoom-dependent ticks and timecode/frame/seconds display.
- Playhead scrubbing, frame stepping, playback with auto-scroll, loop range.
- Multi-selection, rubber band selection and keyboard shortcuts.
- Snapping to clip edges, keys, markers, the playhead, loop edges and frames.
- `TimelinePlayer`: playback, marker events and evaluation.
- JSON save/load with a format version (`SequenceSerializer`).

### Changed

- Depends on `com.unity.nuget.newtonsoft-json`.

## [0.1.0] - 2026-12-05

### Added

- Initial package structure.
