using Unity.Entities;

namespace Nakuru.Entities.Hybrid.Presentation
{

	[UpdateInGroup(typeof(PresentationSystemGroup), OrderFirst = true)]
	public partial class HybridPresentationSystemGroup : ComponentSystemGroup
	{
		public HybridPresentationSystemGroup() { EnableSystemSorting = false; }

		protected override void OnCreate()
		{
			base.OnCreate();
			
			AddSystemToUpdateList(World.CreateSystem<ClearViewElementEventsSystem>());
			
			AddSystemToUpdateList(World.CreateSystem<NewGameObjectCreationSystem>());
			AddSystemToUpdateList(World.GetOrCreateSystemManaged<PrefabLoadingSystemGroup>());
			AddSystemToUpdateList(World.CreateSystem<InstantiatePrefabSystem>());
			
			AddSystemToUpdateList(World.CreateSystem<DetectTransformChangesSystem>());
			AddSystemToUpdateList(World.CreateSystem<SyncGameObjectTransformSystem>());
			
			AddSystemToUpdateList(World.CreateSystem<DestroyGameObjectSystem>());
			AddSystemToUpdateList(World.CreateSystem<ReleasePrefabFromResourcesSystem>());
		}
	}

	[DisableAutoCreation]
	public partial class PrefabLoadingSystemGroup : ComponentSystemGroup
	{
		public PrefabLoadingSystemGroup() { EnableSystemSorting = false; }

		protected override void OnCreate()
		{
			base.OnCreate();
			AddSystemToUpdateList(World.CreateSystemManaged<PrefabFromResourcesLoadingSystem>());
		}
	}

}
