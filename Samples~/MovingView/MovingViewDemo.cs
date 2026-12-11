using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;

namespace Nakuru.Entities.Hybrid.Presentation.Samples
{
	/// <summary>Requests a prefab view when enabled and despawns it when disabled.</summary>
	public sealed class MovingViewDemo : MonoBehaviour
	{
		private const string PrefabPath = "NakuruHybridPresentationSampleView";

		private World _world;
		private Entity _view;

		private void OnEnable()
		{
			_world = World.DefaultGameObjectInjectionWorld;
			if (_world is not { IsCreated: true }) {
				Debug.LogWarning("Moving View needs a default ECS World.", this);
				return;
			}

			using var commands = new EntityCommandBuffer(Allocator.Temp);
			_view = new ViewElement.Factory().Create(commands)
				.WithName("Moving ECS View")
				.WithScale(new float3(1f, 1.4f, 1f))
				.WithComponent<MovingViewMotion>()
				.WithGameObjectFromResources(PrefabPath)
				.Entity;
			commands.Playback(_world.EntityManager);
		}

		private void OnDisable()
		{
			if (_world is { IsCreated: true } && _world.EntityManager.Exists(_view))
				_world.EntityManager.DestroyEntity(_view);

			_world = null;
			_view = Entity.Null;
		}
	}

	internal struct MovingViewMotion : IComponentData { }

	[RequireMatchingQueriesForUpdate]
	internal partial struct MovingViewMotionSystem : ISystem
	{
		public void OnUpdate(ref SystemState state)
		{
			var time = (float)SystemAPI.Time.ElapsedTime;

			foreach (var transform in SystemAPI.Query<RefRW<LocalTransform>>().WithAll<MovingViewMotion>()) {
				transform.ValueRW = LocalTransform.FromPositionRotationScale(
					new float3(math.sin(time) * 1.8f, 0f, 0f),
					quaternion.RotateY(time), 1f + math.sin(time * 2f) * 0.2f);
			}
		}
	}
}
