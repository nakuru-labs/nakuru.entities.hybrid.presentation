using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;
using View;

namespace Nakuru.Entities.Hybrid.Presentation
{

	[DisableAutoCreation]
	[RequireMatchingQueriesForUpdate]
	public partial struct InstantiatePrefabSystem : ISystem
	{
		[BurstCompile]
		public void OnCreate(ref SystemState state) { }

		public void OnUpdate(ref SystemState state)
		{
			using var ecb = new EntityCommandBuffer(Allocator.Temp);

			foreach (var (prefabRef, entity) in SystemAPI.Query<RefRO<PrefabRef>>()
			                                             .WithAll<ViewElement.Tag>()
			                                             .WithNone<GameObjectRef>()
			                                             .WithEntityAccess()) {
				var prefab = prefabRef.ValueRO.Value.Value;
				if (prefab == null)
					continue;

				var instance = Object.Instantiate(prefab);
				GameObjectRef.RecordBirth(ecb, entity, instance);

				// link the entity to GameObject instance
				var entityRef = instance.AddComponent<EntityRef>();
				entityRef.Value = entity;
			}

			ecb.Playback(state.EntityManager);
		}
	}

}
