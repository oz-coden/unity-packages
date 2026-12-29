# Changelog

## 2.0.1

- Use the same output layout for generation, change detection and moves. Preserve scheduled updates while Unity is busy.
- Require the complete generation header, handle CRLF and BOM differences, and validate destination folders before introducing an assembly reference.
- Restore original bytes on write failure, reject linked output paths and preserve existing metadata.
- Handle additional reserved identifiers and document scene name collisions with a compiled example.

## 2.0.0

- UPM distribution in unity-packages uses `com.oz-coden.safestringgenerator`. Script GUIDs and assembly names are unchanged.

- Redesigned generation around deterministic, Unity-independent identifier, literal, and Scene-tree logic.
- Added collision-safe generated APIs under `SafeStringGenerator.Generated`.
- Added an ownership-aware, write-if-different generated file transaction that preserves `.meta` files.
- Added event-driven regeneration with snapshot comparison and no per-frame polling.
- Added Project Settings for the generated files path.
- Reworked all PropertyDrawers to preserve missing and mixed values until explicit user input.
- Added Runtime and Editor assembly definitions, including generated `.asmref` integration.
- Added internal Editor tests for identifiers, literals, Scene generation, writer safety, update decisions, and drawer mutations.
- Moved selector attributes into the `SafeStringGenerator` namespace.

## 1.0.2

- Improved generated variable names.

## 1.0.1

- Made the generated file location easier to configure.

## 1.0.0

- Initial release.

