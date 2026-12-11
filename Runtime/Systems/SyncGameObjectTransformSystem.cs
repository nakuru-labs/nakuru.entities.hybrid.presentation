using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace Nakuru.Entities.Hybrid.Presentation
{

	[DisableAutoCreation]
	[RequireMatchingQueriesForUpdate]
	public partial struct SyncGameObjectTransformSystem : ISystem
	{
		public void OnUpdate(ref SystemState state)
		{
			var transforms = SystemAPI.GetComponentLookup<LocalTransform>(true);
			var postTransforms = SystemAPI.GetComponentLookup<PostTransformMatrix>(true);
			state.Dependency.Complete();

			foreach (var (viewRef, pose, entity) in SystemAPI.Query<RefRO<GameObjectRef>, RefRW<ViewTransformState>>()
				         .WithAll<ViewElement.Tag>()
				         .WithAny<ViewElement.Event.OnBorn, ViewElement.Event.OnTransformChanged>()
				         .WithEntityAccess()) {
				if (!pose.ValueRO.NeedsPose)
					continue;

				var target = viewRef.ValueRO.Transform.Value;
				if (target == null)
					continue;

				if (pose.ValueRO.NeedsParent)
					target.SetParent(pose.ValueRO.Parent.Value, false);

				var matrix = pose.ValueRO.Matrix;
				if (pose.ValueRO.NeedsBasis) {
					var post = postTransforms.TryGetComponent(entity, out var postTransform)
						? postTransform.Value : float4x4.identity;

					quaternion rotation;
					float3 scale;
					if (pose.ValueRO.MatchesLocalTransform && transforms.TryGetComponent(entity, out var local)
					    && IsAxisAligned(post) && matrix.Equals(math.mul(local.ToMatrix(), post))) {
						rotation = local.Rotation;
						scale = local.Scale * new float3(post.c0.x, post.c1.y, post.c2.z);
					} else {
						DecomposeBasis(matrix, out rotation, out scale);
					}

					target.SetLocalPositionAndRotation(matrix.c3.xyz, rotation);
					target.localScale = scale;
				} else {
					target.localPosition = matrix.c3.xyz;
				}

				if (SystemAPI.HasComponent<ViewElement.Event.OnBorn>(entity))
					target.gameObject.name = state.EntityManager.GetName(entity);

				ref var viewPose = ref pose.ValueRW;
				viewPose.NeedsPose = false;
				viewPose.NeedsBasis = false;
				viewPose.NeedsParent = false;
			}
		}

		private static bool IsAxisAligned(float4x4 matrix)
		{
			return math.all(matrix.c0.yz == 0f) && math.all(matrix.c1.xz == 0f)
				&& math.all(matrix.c2.xy == 0f);
		}

		private static void DecomposeBasis(float4x4 matrix, out quaternion rotation, out float3 scale)
		{
			var x = math.normalizesafe(matrix.c0.xyz);
			var y = math.normalizesafe(matrix.c1.xyz);
			var z = math.normalizesafe(matrix.c2.xyz);

			// A zero scale removes the corresponding axis from the matrix.
			if (!math.any(x != 0f)) {
				var remainingAxis = math.any(y != 0f) ? y : z;
				x = math.normalizesafe(math.cross(y, z),
					math.any(remainingAxis != 0f) ? Perpendicular(remainingAxis) : new float3(1f, 0f, 0f));
			}

			y = math.normalizesafe(y - x * math.dot(x, y), math.normalizesafe(math.cross(z, x), Perpendicular(x)));
			z = math.cross(x, y);
			rotation = new quaternion(new float3x3(x, y, z));
			scale = new float3(math.dot(x, matrix.c0.xyz), math.dot(y, matrix.c1.xyz), math.dot(z, matrix.c2.xyz));
		}

		private static float3 Perpendicular(float3 axis)
		{
			var other = math.abs(axis.y) < 0.9f ? new float3(0f, 1f, 0f) : new float3(1f, 0f, 0f);
			return math.normalize(math.cross(axis, other));
		}
	}

}
