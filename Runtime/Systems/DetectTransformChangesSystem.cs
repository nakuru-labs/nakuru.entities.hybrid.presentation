using Unity.Burst;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;

namespace Nakuru.Entities.Hybrid.Presentation
{

	[DisableAutoCreation]
	[RequireMatchingQueriesForUpdate]
	public partial struct DetectTransformChangesSystem : ISystem
	{
		[BurstCompile]
		public void OnUpdate(ref SystemState state)
		{
			var parents = SystemAPI.GetComponentLookup<Parent>(true);
			var transforms = SystemAPI.GetComponentLookup<LocalTransform>(true);
			var postTransforms = SystemAPI.GetComponentLookup<PostTransformMatrix>(true);
			var views = SystemAPI.GetComponentLookup<GameObjectRef>(true);
			var liveViews = SystemAPI.GetComponentLookup<ViewElement.Tag>(true);
			var disabled = SystemAPI.GetComponentLookup<Disabled>(true);
			state.Dependency.Complete();

			foreach (var (world, previous, pose, changed, entity) in SystemAPI
				         .Query<RefRO<LocalToWorld>, RefRW<PreviousWorldMatrix>, RefRW<ViewTransformState>,
					         EnabledRefRW<ViewElement.Event.OnTransformChanged>>()
				         .WithAll<ViewElement.Tag, GameObjectRef>()
				         .WithOptions(EntityQueryOptions.IgnoreComponentEnabledState)
				         .WithEntityAccess()) {
				var worldMatrix = world.ValueRO.Value;
				var matrix = worldMatrix;
				var parentView = default(UnityObjectRef<Transform>);
				var isRoot = !parents.TryGetComponent(entity, out var parent);
				var mirrorsLocalTransform = isRoot;

				if (!isRoot && liveViews.HasComponent(parent.Value) && !disabled.HasComponent(parent.Value)
				    && views.TryGetComponent(parent.Value, out var view)
				    && view.Transform != default && transforms.TryGetComponent(entity, out var local)) {
					parentView = view.Transform;
					mirrorsLocalTransform = true;
					matrix = local.ToMatrix();
					if (postTransforms.TryGetComponent(entity, out var post))
						matrix = math.mul(matrix, post.Value);
				}

				var parentChanged = pose.ValueRO.Parent != parentView;
				var spaceChanged = pose.ValueRO.MatchesLocalTransform != mirrorsLocalTransform;
				var poseChanged = parentChanged || spaceChanged || !pose.ValueRO.Matrix.Equals(matrix);
				if (poseChanged) {
					ref var viewPose = ref pose.ValueRW;
					viewPose.NeedsBasis |= spaceChanged || !viewPose.Matrix.c0.Equals(matrix.c0)
						|| !viewPose.Matrix.c1.Equals(matrix.c1) || !viewPose.Matrix.c2.Equals(matrix.c2);
					viewPose.NeedsParent |= parentChanged;
					viewPose.NeedsPose = true;
					viewPose.Matrix = matrix;
					viewPose.Parent = parentView;
					viewPose.MatchesLocalTransform = mirrorsLocalTransform;
				}

				var worldChanged = !previous.ValueRO.Value.Equals(worldMatrix);
				if (worldChanged)
					previous.ValueRW.Value = worldMatrix;

				if (poseChanged || worldChanged)
					changed.ValueRW = true;
			}
		}
	}

}
