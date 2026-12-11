# GameObject Presentation for Unity DOTS

Moving gameplay to Unity ECS can turn a simple prefab spawn into a rendering migration. Entities Graphics is built for drawing ECS meshes. If your character already has an Animator controller, child particle effects, and custom MonoBehaviours, recreating that view in an ECS rendering pipeline can take time before you can even see it in play.

**Keep authoring GameObject prefabs the way you do today and spawn their views from Unity ECS.** Nakuru Entities Hybrid Presentation loads and instantiates your prefab, keeps its transform in sync with the entity, and cleans it up on despawn. It works without Entities Graphics and loads prefabs from Resources or optional Addressables.

**The view request API is unmanaged.** Record a spawn request in an `EntityCommandBuffer` directly from your gameplay `ISystem`. The package handles GameObject creation on the presentation side, so your gameplay code can stay in `ISystem` without a `SystemBase` or managed ECS components.

[Installation](#installation) · [View lifecycle](#view-lifecycle) · [Moving View sample](#moving-view-sample) · [ECS request example](#request-a-gameobject-view) · [Changelog](CHANGELOG.md) · [Contributing](CONTRIBUTING.md)

## View lifecycle

![View lifecycle in the default Unity ECS loop. Simulation records the request, end-of-simulation playback creates the ECS entity, and presentation creates and later removes the GameObject view.](Documentation~/images/view-lifecycle.png)

With the ECB used in the [example below](#request-a-gameobject-view), the default Unity ECS Player Loop runs these steps in order.

1. **Simulation (`Update`).** Your unmanaged `ISystem` records the entity creation and view request components in an ECB. The factory returns a deferred entity handle for use in that same buffer.
2. **End of simulation.** `EndSimulationEntityCommandBufferSystem` plays back the buffer. The ECS entity now exists and carries the view request. Its GameObject is still pending.
3. **Presentation (`PreLateUpdate`).** `HybridPresentationSystemGroup` runs inside `PresentationSystemGroup`. It loads the prefab, instantiates the GameObject when the prefab is available, and adds `GameObjectRef` to the same entity. A successful synchronous Resources load can spawn the view in the same frame as ECB playback. With the default asynchronous Resources or Addressables path, the group starts loading on the first update that sees the request and spawns the view on a later presentation update after the load completes. The group also synchronizes the view's position, rotation, scale, and parent.
4. **Cleanup.** Once the ECS entity is despawned, the presentation group destroys its GameObject during cleanup. Disposing the ECS World also cleans up its views.

Use `GameObjectRef` on a live view entity to check whether the GameObject has been created. To react once at creation, query `ViewElement.Event.OnBorn`. The presentation group adds it with `GameObjectRef` and clears it at the start of its next update.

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

Call this from `OnUpdate` in a simulation `ISystem` when you want a new view entity. The example uses the Resources prefab installed by the sample.

```csharp
using Nakuru.Entities.Hybrid.Presentation;
using Unity.Entities;

// Inside ISystem.OnUpdate(ref SystemState state)
var ecb = SystemAPI.GetSingleton<EndSimulationEntityCommandBufferSystem.Singleton>()
    .CreateCommandBuffer(state.WorldUnmanaged);
var viewEntity = new ViewElement.Factory().Create(ecb)
    .WithGameObjectFromResources("NakuruHybridPresentationSampleView")
    .Entity;
```

Use the same ECB to record the entity's initial `LocalTransform`. Use `WithGameObjectNew()` to request an empty GameObject, which the group creates on its first presentation update that sees the request.

The `Create(EntityManager)` overload creates the ECS entity immediately. Its GameObject still goes through the presentation group.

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
