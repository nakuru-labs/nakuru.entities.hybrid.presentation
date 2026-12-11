# GameObject Presentation for Unity DOTS

**Keep gameplay in Unity ECS and render it with the GameObject prefabs you already use.** Nakuru Entities Hybrid Presentation creates a view from an ECS request, synchronizes its position, rotation, scale, and parenting, and destroys it when its entity is despawned or its World is disposed.

Use it for characters with an Animator, 2D views with SpriteRenderer, particles, or prefabs with your own MonoBehaviours. The package works without Entities Graphics. Prefabs can come from Resources or optional Addressables.

[Installation](#installation) · [Moving View sample](#moving-view-sample) · [ECS request example](#request-a-gameobject-view) · [Changelog](CHANGELOG.md)

## View lifecycle

```mermaid
flowchart LR
    Request["ECS view request"] -->|Load and instantiate| View["GameObject view"]
    View -->|Entity despawns| Cleanup["Destroy view"]
```

While the view is alive, it follows the entity's position, rotation, scale, and parent.

## Installation

Requires **Unity 6.7 LTS** (`6000.7.0f1` or later) and **Entities 6.7.0**, supplied by Unity 6.7.

In Unity, open **Window → Package Management → Package Manager**. Select **Install package from git URL** and paste the pinned URL.

```text
https://github.com/nakuru-labs/nakuru.entities.hybrid.presentation.git#v2.0.0
```

## Moving View sample

1. In the package's **Samples** tab, import **Moving View**.
2. Open `MovingView.unity` and enter Play Mode. The GameObject cube follows the ECS system as it moves, rotates, and scales.
3. Disable **Moving View Demo** in the Hierarchy to despawn the view. Enable it again to request a fresh instance.

See the [sample source](Samples~/MovingView/MovingViewDemo.cs) for the request, transform system, and teardown.

## Request a GameObject view

From your gameplay World, record an unmanaged view request in an `EntityCommandBuffer`. This example uses the Resources prefab installed by the sample.

```csharp
using Nakuru.Entities.Hybrid.Presentation;
using Unity.Collections;
using Unity.Entities;

using var ecb = new EntityCommandBuffer(Allocator.Temp);
var viewEntity = new ViewElement.Factory().Create(ecb)
    .WithGameObjectFromResources("NakuruHybridPresentationSampleView")
    .Entity;
ecb.Playback(entityManager);
```

The presentation group adds `GameObjectRef` when the view is ready. Set the entity's `LocalTransform` from your ECS systems. Destroy the entity to remove its view. Use `WithGameObjectNew()` to create an empty GameObject.

## Transform synchronization

The view root follows the ECS pose, including the translation and scale in `PostTransformMatrix`. When the direct ECS parent has a view, the package mirrors the hierarchy and applies the child's ECS local pose. When the parent view is absent, the root follows `LocalToWorld` in world space. A single GameObject Transform can represent position, rotation, and scale. Flattening a hierarchy that contains shear preserves position and approximates the linear transform.

`ViewElement.Event.OnTransformChanged` stays on the entity while its view exists. The presentation group enables it when the world pose or the view's placement changes and clears it at the start of the next update. Use an enabled-component query or `IsComponentEnabled<T>()` to consume it.

## Optional Addressables support

Install `com.unity.addressables` in the project to enable the adapter. The supported versions are 4.2.0 through 4.x. If the calling code has its own assembly definition, add a reference to `Nakuru.Entities.Hybrid.Presentation.Addressables`.

```csharp
var entity = new ViewElement.Factory().Create(ecb)
    .WithGameObjectFromAddressables("characters/hero")
    .Entity;
```

The method records unmanaged ECS data and loads asynchronously by default. Unity's default World setup registers the adapter in the prefab-loading phase. A custom World that constructs its own system groups can include the adapter by using Unity's system discovery and group registration for that phase.

## Tests

Add `com.nakuru.entities.hybrid.presentation` to the project's `testables` in `Packages/manifest.json`, then run EditMode and PlayMode in the Unity Test Runner. Run the core suite in a project without Addressables. Install Addressables 4.2.x for the optional PlayMode suite, which uses a controlled provider to test pending loads, failures, and asset release in the Editor.

Run `AddressablePlayerTeardownTests` as a Standalone Player test to verify teardown with a real local AssetBundle. The test runner builds a temporary prefab, material, texture, and catalog, then removes the generated content from the project after the Player build. For example, on macOS pass `-runTests -testPlatform StandaloneOSX -testFilter AddressablePlayerTeardownTests` to the Unity Editor executable. The fixture runs only on Standalone Players with the optional Addressables test assembly.

## Upgrading from 1.x

`GameObjectRef` and `PrefabRef` are now unmanaged cleanup components. Read them with `EntityManager.GetComponentData<T>()` or `SystemAPI.Query<RefRO<T>>()`. Their `Value` is a `UnityObjectRef<GameObject>`. Resolve the GameObject on the main thread.

```csharp
var view = entityManager.GetComponentData<GameObjectRef>(entity).Value.Value;
```

Convert custom managed ECS components to unmanaged structs and replace `WithManagedComponent(...)` with `WithComponent(...)`. For Unity object fields, use `UnityObjectRef<T>`. Load operations are now owned by the presentation systems.

## Support and license

For bugs and usage questions, [open an issue](https://github.com/nakuru-labs/nakuru.entities.hybrid.presentation/issues) with your Unity version, render pipeline, and a minimal reproduction if available.

[MIT license](LICENSE).
