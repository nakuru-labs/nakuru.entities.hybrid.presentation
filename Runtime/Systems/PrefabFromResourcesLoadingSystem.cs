using System.Collections.Generic;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;

namespace Nakuru.Entities.Hybrid.Presentation
{

	[DisableAutoCreation]
	internal partial class PrefabFromResourcesLoadingSystem : SystemBase
	{
		private readonly Dictionary<Entity, ResourceRequest> _requests = new();

		protected override void OnUpdate()
		{
			using var ecb = new EntityCommandBuffer(Allocator.Temp);

			foreach (var (_, entity) in SystemAPI.Query<PrefabFromResourcesLoadingOperation>()
			                                    .WithAll<ViewElement.Tag, PrefabOriginResources>()
			                                    .WithNone<GameObjectRef, PrefabRef>()
			                                    .WithEntityAccess()) {
				var request = _requests[entity];
				if (!request.isDone)
					continue;

				StoreResult(ecb, entity, (GameObject)request.asset);
				ecb.RemoveComponent<PrefabFromResourcesLoadingOperation>(entity);
				ecb.RemoveComponent<RequestPrefabAsync>(entity);
				_requests.Remove(entity);
			}

			foreach (var (prefabPath, entity) in SystemAPI.Query<RefRO<PrefabPath>>()
			                                             .WithAll<ViewElement.Tag, PrefabOriginResources>()
			                                             .WithNone<PrefabRef, GameObjectRef, PrefabFromResourcesLoadingOperation>()
			                                             .WithEntityAccess()) {
				var path = prefabPath.ValueRO.Value.ToString();
				if (EntityManager.HasComponent<RequestPrefabAsync>(entity)) {
					_requests.Add(entity, Resources.LoadAsync<GameObject>(path));
					ecb.AddComponent<PrefabFromResourcesLoadingOperation>(entity);
				} else {
					StoreResult(ecb, entity, Resources.Load<GameObject>(path));
				}
			}

			ecb.Playback(EntityManager);
		}

		internal void ForgetRequest(Entity entity)
		{
			_requests.Remove(entity);
		}

		protected override void OnDestroy()
		{
			_requests.Clear();
		}

		private void StoreResult(EntityCommandBuffer ecb, Entity entity, GameObject prefab)
		{
			if (prefab != null) {
				ecb.AddComponent(entity, new PrefabRef { Value = prefab });
				return;
			}

			var path = EntityManager.GetComponentData<PrefabPath>(entity).Value;
			Debug.LogError($"Could not load GameObject prefab from Resources at '{path}'.");
			ecb.RemoveComponent<PrefabPath>(entity);
		}
	}

}
