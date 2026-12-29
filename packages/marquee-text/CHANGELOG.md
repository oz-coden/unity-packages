# Changelog

## 1.0.2

- Compute elapsed cycles directly in all scrolling modes. Preserve position across speed changes and remove the blank frame on a zero-pause restart.
- Synchronize appearance changes without restarting playback. Suppress the source mesh independently of mask culling.
- Restore the source label and clean up preview callbacks when stopping preview or entering Play Mode.

## 1.0.1

- Correct the uGUI assembly reference to `UnityEngine.UI` for Unity 6000.0.
- Remove unused direct editor references to uGUI and TextMeshPro.

## 1.0.0

- UPM distribution in unity-packages uses `com.oz-coden.marqueetext`. Script GUIDs and assembly names are unchanged.
- Initial release.
