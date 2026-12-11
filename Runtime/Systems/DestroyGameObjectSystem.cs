using Unity.Collections;
using Unity.Entities;
using UnityEngine;

namespace Nakuru.Entities.Hybrid.Presentation
{

	[DisableAutoCreation]
	public partial struct DestroyGameObjectSystem : ISystem
	{
		private EntityQuery _ownedViews;

		public void OnCreate(ref SystemState state)
		{
			_ownedViews = new EntityQueryBuilder(Allocator.Temp)
				.WithAll<GameObjectRef>()
				.WithOptions(EntityQueryOptions.IncludeDisabledEntities)
				.Build(ref state);
		}
		
		public void OnUpdate(ref SystemState state)
		{
			using var ecb = new EntityCommandBuffer(Allocator.Temp);
			
			foreach (var (gameObjectRef, entity) in SystemAPI.Query<RefRO<GameObjectRef>>()
			                                         .WithNone<ViewElement.Tag>()
			                                         .WithOptions(EntityQueryOptions.IncludeDisabledEntities)
			                                         .WithEntityAccess()) {
				DestroyView(gameObjectRef.ValueRO.Value.Value);
				ecb.RemoveComponent<GameObjectRef>(entity);
			}
			
			ecb.Playback(state.EntityManager);
		}

		public void OnDestroy(ref SystemState state)
		{
			using var views = _ownedViews.ToComponentDataArray<GameObjectRef>(Allocator.Temp);
			foreach (var view in views)
				DestroyView(view.Value.Value);
		}

		private static void DestroyView(GameObject view)
		{
			if (Application.isPlaying)
				Object.Destroy(view);
			else
				Object.DestroyImmediate(view);
		}
	}

}
