using System.Collections;
using Nakuru.Entities.Hybrid.Presentation;
using Nakuru.Entities.Hybrid.Presentation.Tests;
using NUnit.Framework;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;
using UnityEngine.TestTools;

namespace Tests.PlayMode
{

	public class GameObjectTransformTests : EcsTestFixture
	{
		[Test]
		public void RootViewUsesPositionRotationAndSignedScaleOnBirth()
		{
			var rotation = quaternion.RotateY(0.7f);
			var entity = ViewFactory.Create(EntityManager)
				.WithPosition(new float3(5, 6, 7))
				.WithRotation(rotation)
				.WithScale(2f)
				.WithScale(new float3(-2, 0, 3))
				.WithGameObjectNew().Entity;

			Update();

			var view = GetView(entity);
			Assert.That(view.localScale, Is.EqualTo(new Vector3(-4, 0, 6)));
			Assert.That(Quaternion.Angle(view.localRotation, rotation), Is.LessThan(0.01f));
			AssertWorldMatrix(entity);
		}

		[Test]
		public void MovingParentWithoutViewUpdatesChildInWorldSpace()
		{
			var parent = ViewFactory.Create(EntityManager)
				.WithPosition(new float3(100, 0, 0)).Entity;
			var child = ViewFactory.Create(EntityManager)
				.WithParent(parent).WithPosition(new float3(1, 0, 0)).WithGameObjectNew().Entity;

			Update();
			Assert.That(GetView(child).position.x, Is.EqualTo(101f));
			Assert.That(GetView(child).parent, Is.Null);

			EntityManager.SetComponentData(parent, LocalTransform.FromPosition(new float3(50, 0, 0)));
			Update();
			Assert.That(GetView(child).position.x, Is.EqualTo(51f));
			AssertWorldMatrix(child);
		}

		[Test]
		public void WorldSpaceFallbackPreservesMirroredAndCollapsedAxes()
		{
			var parent = ViewFactory.Create(EntityManager)
				.WithRotation(quaternion.RotateZ(0.6f))
				.WithScale(2f).Entity;
			var child = ViewFactory.Create(EntityManager)
				.WithParent(parent)
				.WithScale(new float3(0, -2, 3))
				.WithGameObjectNew().Entity;

			Update();

			Assert.That(GetView(child).parent, Is.Null);
			AssertWorldMatrix(child);
		}

		[Test]
		public void LateParentViewPreservesWorldPoseAndMirrorsNonUniformHierarchy()
		{
			var parent = ViewFactory.Create(EntityManager)
				.WithRotation(quaternion.RotateZ(0.6f))
				.WithScale(new float3(2, 3, 4)).Entity;
			var child = ViewFactory.Create(EntityManager)
				.WithParent(parent)
				.WithPosition(new float3(1, 2, 3))
				.WithRotation(quaternion.RotateY(0.5f))
				.WithGameObjectNew().Entity;
			Update();

			EntityManager.AddComponent<RequestNewGameObject>(parent);
			Update();

			Assert.That(GetView(child).parent, Is.EqualTo(GetView(parent)));
			Assert.That(GetView(child).localPosition, Is.EqualTo(new Vector3(1, 2, 3)));
			AssertWorldMatrix(child);
		}

		[Test]
		public void SwitchingAndRemovingParentUpdatesView()
		{
			var first = ViewFactory.Create(EntityManager).WithGameObjectNew().Entity;
			var second = ViewFactory.Create(EntityManager)
				.WithPosition(new float3(10, 0, 0)).WithGameObjectNew().Entity;
			var child = ViewFactory.Create(EntityManager)
				.WithPosition(new float3(1, 0, 0)).WithGameObjectNew().Entity;
			EntityManager.AddComponentData(child, new Parent { Value = first });
			Update();

			EntityManager.SetComponentData(child, new Parent { Value = second });
			Update();
			Assert.That(GetView(child).parent, Is.EqualTo(GetView(second)));
			AssertWorldMatrix(child);

			EntityManager.RemoveComponent<Parent>(child);
			Update();
			Assert.That(GetView(child).parent, Is.Null);
			AssertWorldMatrix(child);
		}

		[UnityTest]
		public IEnumerator ChildSurvivesItsParentsViewBeingDestroyed()
		{
			var parent = ViewFactory.Create(EntityManager)
				.WithPosition(new float3(10, 0, 0)).WithGameObjectNew().Entity;
			var child = ViewFactory.Create(EntityManager)
				.WithPosition(new float3(1, 0, 0)).WithGameObjectNew().Entity;
			EntityManager.AddComponentData(child, new Parent { Value = parent });
			Update();
			var childView = GetView(child);
			Assert.That(childView.parent, Is.EqualTo(GetView(parent)));

			EntityManager.RemoveComponent<ViewElement.Tag>(parent);
			Update();
			yield return null;

			Assert.That(childView != null, Is.True);
			Assert.That(childView.parent, Is.Null);
			AssertWorldMatrix(child);
		}

		[Test]
		public void PostTransformTranslationAndScaleReachPrefab()
		{
			var entity = ViewFactory.Create(EntityManager)
				.WithPosition(new float3(3, 2, 1))
				.WithRotation(quaternion.RotateZ(0.8f))
				.WithGameObjectFromResources("TestPrefab", false).Entity;
			EntityManager.SetComponentData(entity, new PostTransformMatrix
			{
				Value = float4x4.TRS(new float3(1, 2, 3), quaternion.RotateY(0.2f), new float3(2, 3, 4))
			});

			Update();
			AssertWorldMatrix(entity);
		}

		[Test]
		public void MotionEventIsDisabledAfterAFrameWithoutEcsChanges()
		{
			var entity = ViewFactory.Create(EntityManager).WithGameObjectNew().Entity;
			Update();
			Update();
			Assert.That(EntityManager.IsComponentEnabled<ViewElement.Event.OnTransformChanged>(entity), Is.False);

			EntityManager.SetComponentData(entity, LocalTransform.FromPosition(new float3(5, 2, 0)));
			Update();
			Assert.That(EntityManager.IsComponentEnabled<ViewElement.Event.OnTransformChanged>(entity), Is.True);
			AssertWorldMatrix(entity);

			Update();
			Assert.That(EntityManager.HasComponent<ViewElement.Event.OnTransformChanged>(entity), Is.True);
			Assert.That(EntityManager.IsComponentEnabled<ViewElement.Event.OnTransformChanged>(entity), Is.False);
		}

		private Transform GetView(Entity entity) =>
			EntityManager.GetComponentData<GameObjectRef>(entity).Value.Value.transform;

		private void AssertWorldMatrix(Entity entity)
		{
			var expected = EntityManager.GetComponentData<LocalToWorld>(entity).Value;
			var actual = GetView(entity).localToWorldMatrix;
			Assert.That(math.distance((float4)actual.GetColumn(0), expected.c0), Is.LessThan(0.001f));
			Assert.That(math.distance((float4)actual.GetColumn(1), expected.c1), Is.LessThan(0.001f));
			Assert.That(math.distance((float4)actual.GetColumn(2), expected.c2), Is.LessThan(0.001f));
			Assert.That(math.distance((float4)actual.GetColumn(3), expected.c3), Is.LessThan(0.001f));
		}
	}

}
