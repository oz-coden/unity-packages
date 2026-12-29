# Changelog

## 0.1.1

- Separate script indexing and filtered layout selection from the Editor window. Disambiguate duplicate type names.
- Keep the graph usable when a type cannot load and report the affected path in the Console.
- Limit rendering to 350 visible types and 1,500 visible edges. Count self references only in node details and cycle markers.

## 0.1.0

- Initial Editor-only UPM package for Unity 2021.3 and later.
- Group field references by type pair, including nested arrays and generic arguments.
- Lay out disconnected cycles and multi-parent graphs by dependency depth.
- Add search, direct neighbors, reverse view, script navigation and field tooltips.
