# Changelog

## [2.0.0] - 2026-12-11

### Added

- Moving View sample that requests, animates, and despawns a GameObject prefab from ECS.
- EditMode and PlayMode coverage for view creation, hierarchy synchronization, cleanup, and Addressables.
- Standalone Player test for disposal with a real Addressables AssetBundle.

### Changed

- Requires Unity 6.7 LTS and Entities 6.7.0.
- View and prefab references use unmanaged `UnityObjectRef<GameObject>` components. Convert custom managed ECS components and use `WithComponent` in place of `WithManagedComponent`.
- Addressables 4.2.x and later 4.x versions are optional. The adapter exposes `WithGameObjectFromAddressables` in its own assembly.
- `OnTransformChanged` uses its enabled state for signaling. Use an enabled-component query or `IsComponentEnabled<T>()`.
- Transform synchronization skips unnecessary hierarchy, rotation, and scale writes.

### Fixed

- Views follow world space while an ECS parent has no GameObject view, then reparent when its view becomes available.
- View synchronization applies signed and non-uniform scale and `PostTransformMatrix` translation.
- Failed or canceled prefab loads clean up their requests and handles.
- World disposal destroys owned views and keeps Addressables dependencies alive through instance destruction.

[2.0.0]: https://github.com/nakuru-labs/nakuru.entities.hybrid.presentation/releases/tag/v2.0.0
