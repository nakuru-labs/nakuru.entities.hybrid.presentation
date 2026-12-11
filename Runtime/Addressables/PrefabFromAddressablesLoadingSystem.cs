using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace Nakuru.Entities.Hybrid.Presentation
{

	[UpdateInGroup(typeof(PrefabLoadingSystemGroup))]
	internal partial class PrefabFromAddressablesLoadingSystem : SystemBase
	{
		private readonly Dictionary<Entity, AsyncOperationHandle<GameObject>> _handles = new();

		protected override void OnUpdate()
		{
			using var ecb = new EntityCommandBuffer(Allocator.Temp);

			// This group runs before view destruction, so a scheduled destroy is
			// processed by Unity before the asset is released on the next update.
			foreach (var (_, entity) in SystemAPI.Query<PrefabOriginAddressables>()
			                                    .WithNone<ViewElement.Tag, GameObjectRef>()
			                                    .WithOptions(EntityQueryOptions.IncludeDisabledEntities)
			                                    .WithEntityAccess()) {
				Release(entity);
				ecb.RemoveComponent<PrefabFromAddressablesLoadingOperation>(entity);
				ecb.RemoveComponent<PrefabRef>(entity);
				ecb.RemoveComponent<PrefabOriginAddressables>(entity);
			}

			foreach (var (_, entity) in SystemAPI.Query<PrefabFromAddressablesLoadingOperation>()
			                                    .WithAll<ViewElement.Tag, PrefabOriginAddressables>()
			                                    .WithNone<GameObjectRef, PrefabRef>()
			                                    .WithEntityAccess()) {
				var handle = _handles[entity];
				if (!handle.IsDone)
					continue;

				StoreResult(ecb, entity, handle);
				ecb.RemoveComponent<PrefabFromAddressablesLoadingOperation>(entity);
				ecb.RemoveComponent<RequestPrefabAsync>(entity);
			}

			foreach (var (prefabPath, entity) in SystemAPI.Query<RefRO<PrefabPath>>()
			                                             .WithAll<ViewElement.Tag, PrefabOriginAddressables>()
			                                             .WithNone<PrefabRef, GameObjectRef, PrefabFromAddressablesLoadingOperation>()
			                                             .WithEntityAccess()) {
				var path = prefabPath.ValueRO.Value.ToString();
				var handle = Addressables.LoadAssetAsync<GameObject>(path);
				_handles.Add(entity, handle);

				if (EntityManager.HasComponent<RequestPrefabAsync>(entity)) {
					ecb.AddComponent<PrefabFromAddressablesLoadingOperation>(entity);
				} else {
					// Web builds cannot block on an Addressables load.
#if UNITY_WEBGL && !UNITY_EDITOR
					ecb.AddComponent<PrefabFromAddressablesLoadingOperation>(entity);
#else
					try {
						handle.WaitForCompletion();
					} catch (Exception exception) {
						Debug.LogException(exception);
						Release(entity);
						ecb.RemoveComponent<PrefabPath>(entity);
						continue;
					}

					StoreResult(ecb, entity, handle);
#endif
				}
			}

			ecb.Playback(EntityManager);
		}

		private void Release(Entity entity)
		{
			if (_handles.Remove(entity, out var handle))
				Addressables.Release(handle);
		}

		protected override void OnDestroy()
		{
			foreach (var (entity, handle) in _handles) {
				if (Application.isPlaying && handle.Status == AsyncOperationStatus.Succeeded) {
					var view = EntityManager.HasComponent<GameObjectRef>(entity)
						? EntityManager.GetComponentData<GameObjectRef>(entity).Value.Value
						: null;
					ReleaseAfterViewDestruction(view, handle);
				} else {
					Addressables.Release(handle);
				}
			}

			_handles.Clear();
		}

		private static async void ReleaseAfterViewDestruction(GameObject view, AsyncOperationHandle<GameObject> handle)
		{
			try {
				// A despawn earlier in this frame may have removed GameObjectRef
				// before Unity processes the scheduled destruction.
				do {
					await Awaitable.NextFrameAsync(Application.exitCancellationToken);
				} while (view != null);
			} catch (OperationCanceledException) {
				// Player shutdown can stop the frame loop before the view is destroyed.
			} finally {
				if (handle.IsValid())
					Addressables.Release(handle);
			}
		}

		private void StoreResult(EntityCommandBuffer ecb, Entity entity, AsyncOperationHandle<GameObject> handle)
		{
			if (handle.Status == AsyncOperationStatus.Succeeded && handle.Result != null) {
				ecb.AddComponent(entity, new PrefabRef { Value = handle.Result });
				return;
			}

			var path = EntityManager.GetComponentData<PrefabPath>(entity).Value;
			Debug.LogError($"Could not load Addressable GameObject prefab at '{path}'.");
			Release(entity);
			ecb.RemoveComponent<PrefabPath>(entity);
		}
	}

}
