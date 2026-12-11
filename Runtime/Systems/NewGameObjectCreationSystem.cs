using Unity.Collections;
using Unity.Entities;
using UnityEngine;

namespace Nakuru.Entities.Hybrid.Presentation
{

	[DisableAutoCreation]
	[RequireMatchingQueriesForUpdate]
	public partial struct NewGameObjectCreationSystem : ISystem
	{
		public void OnUpdate(ref SystemState state)
		{
			using var ecb = new EntityCommandBuffer(Allocator.Temp);
			
			foreach (var (_, entity) in SystemAPI.Query<RequestNewGameObject>()
			                                         .WithNone<GameObjectRef>()
			                                         .WithEntityAccess()) {
				GameObjectRef.RecordBirth(ecb, entity, new GameObject());
				ecb.RemoveComponent<RequestNewGameObject>(entity);
			}
			
			ecb.Playback(state.EntityManager);
		}
	}

}
