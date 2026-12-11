using Unity.Collections;
using Unity.Entities;

namespace Nakuru.Entities.Hybrid.Presentation
{

	[DisableAutoCreation]
	[RequireMatchingQueriesForUpdate]
	public partial struct ReleasePrefabFromResourcesSystem : ISystem
	{
		public void OnUpdate(ref SystemState state)
		{
			var loader = state.World.GetExistingSystemManaged<PrefabFromResourcesLoadingSystem>();
			using var ecb = new EntityCommandBuffer(Allocator.Temp);

			foreach (var (_, entity) in SystemAPI.Query<PrefabOriginResources>()
			                                    .WithNone<ViewElement.Tag>()
			                                    .WithOptions(EntityQueryOptions.IncludeDisabledEntities)
			                                    .WithEntityAccess()) {
				loader.ForgetRequest(entity);
				ecb.RemoveComponent<PrefabFromResourcesLoadingOperation>(entity);
				ecb.RemoveComponent<PrefabRef>(entity);
				ecb.RemoveComponent<PrefabOriginResources>(entity);
			}

			ecb.Playback(state.EntityManager);
		}
	}

}
