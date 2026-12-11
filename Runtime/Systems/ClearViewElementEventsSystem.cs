using Unity.Burst;
using Unity.Collections;
using Unity.Entities;

namespace Nakuru.Entities.Hybrid.Presentation
{

	[DisableAutoCreation]
	[RequireMatchingQueriesForUpdate]
	public partial struct ClearViewElementEventsSystem : ISystem
	{
		[BurstCompile]
		public void OnUpdate(ref SystemState state)
		{
			var born = SystemAPI.QueryBuilder().WithAll<ViewElement.Event.OnBorn>().Build();
			if (!born.IsEmptyIgnoreFilter) {
				using var ecb = new EntityCommandBuffer(Allocator.Temp);
				foreach (var (_, entity) in SystemAPI.Query<ViewElement.Event.OnBorn>().WithEntityAccess())
					ecb.RemoveComponent<ViewElement.Event.OnBorn>(entity);

				ecb.Playback(state.EntityManager);
			}

			foreach (var changed in SystemAPI.Query<EnabledRefRW<ViewElement.Event.OnTransformChanged>>())
				changed.ValueRW = false;
		}
	}

}
