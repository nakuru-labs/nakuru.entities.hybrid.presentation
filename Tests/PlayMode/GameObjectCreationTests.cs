using System.Collections;
using Nakuru.Entities.Hybrid.Presentation;
using Nakuru.Entities.Hybrid.Presentation.Tests;
using NUnit.Framework;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;
using UnityEngine.TestTools;

namespace Tests.PlayMode
{

	public class GameObjectCreationTests : EcsTestFixture
	{
		[UnityTest]
		public IEnumerator CreateNewGameObjectFromCommandBufferRequest()
		{
			Entity entity;
			using (var commands = new EntityCommandBuffer(Allocator.Temp)) {
				entity = ViewFactory.Create(commands)
					.WithName("TestGameObject")
					.WithGameObjectNew()
					.Entity;
				commands.Playback(EntityManager);
			}

			Assert.That(EntityManager.HasComponent<RequestNewGameObject>(entity), Is.True);
			Assert.That(EntityManager.HasComponent<GameObjectRef>(entity), Is.False);
			Update();
			Assert.That(EntityManager.HasComponent<RequestNewGameObject>(entity), Is.False);
			var instance = GetView(entity);
			Assert.That(instance.name, Is.EqualTo("TestGameObject"));
			Assert.That(EntityManager.HasComponent<ViewElement.Event.OnBorn>(entity), Is.True);

			Update();
			Assert.That(EntityManager.HasComponent<ViewElement.Event.OnBorn>(entity), Is.False);
			Assert.That(GetView(entity), Is.SameAs(instance));
			yield return DestroyView(entity, instance);
		}

		[UnityTest]
		public IEnumerator ResourcesRequestCreatesEntityInSimulationAndViewInPresentation()
		{
			using var requests = EntityManager.CreateEntityQuery(typeof(ViewElement.Tag));
			var simulation = World.GetExistingSystemManaged<SimulationSystemGroup>();
			var endSimulation = World.GetExistingSystemManaged<EndSimulationEntityCommandBufferSystem>();
			var presentation = World.GetExistingSystemManaged<PresentationSystemGroup>();

			var commands = endSimulation.CreateCommandBuffer();
			ViewFactory.Create(commands).WithGameObjectFromResources("TestPrefab", async: false);
			Assert.That(requests.IsEmpty, Is.True, "The entity should be deferred until ECB playback.");

			simulation.Update();
			Assert.That(requests.CalculateEntityCount(), Is.EqualTo(1), "Simulation should play back the request.");
			var entity = requests.GetSingletonEntity();
			Assert.That(EntityManager.HasComponent<PrefabOriginResources>(entity), Is.True);
			Assert.That(EntityManager.HasComponent<GameObjectRef>(entity), Is.False,
				"ECB playback should create the entity without instantiating the view.");

			presentation.Update();
			var instance = GetView(entity);
			var prefab = EntityManager.GetComponentData<PrefabRef>(entity).Value.Value;
			Assert.That(prefab != null, Is.True);
			Assert.That(instance, Is.Not.SameAs(prefab));

			yield return DestroyView(entity, instance);
		}

		[UnityTest]
		public IEnumerator LoadGameObjectFromResourcesSynchronously()
		{
			var entity = ViewFactory.Create(EntityManager)
				.WithGameObjectFromResources("TestPrefab", false)
				.Entity;

			Update();
			yield return DestroyView(entity, GetView(entity));
		}

		[UnityTest]
		public IEnumerator LoadGameObjectFromResourcesAsynchronously()
		{
			var entity = ViewFactory.Create(EntityManager)
				.WithGameObjectFromResources("TestPrefab")
				.Entity;

			var deadline = Time.realtimeSinceStartup + 10f;
			while (!EntityManager.HasComponent<GameObjectRef>(entity) && Time.realtimeSinceStartup < deadline) {
				Update();
				yield return null;
			}

			yield return DestroyView(entity, GetView(entity));
		}

		[UnityTest]
		public IEnumerator DestroyEntityWhileResourcesLoadIsPending()
		{
			var entity = ViewFactory.Create(EntityManager)
				.WithGameObjectFromResources("TestPrefab")
				.Entity;
			Update();
			Assert.That(EntityManager.HasComponent<GameObjectRef>(entity), Is.False);

			EntityManager.DestroyEntity(entity);
			Update();
			yield return null;

			Assert.That(EntityManager.Exists(entity), Is.False);
		}

		[Test]
		public void MissingResourcesPrefabDoesNotCreateView()
		{
			var entity = ViewFactory.Create(EntityManager)
				.WithGameObjectFromResources("MissingHybridPresentationPrefab", false)
				.Entity;

			LogAssert.Expect(LogType.Error, "Could not load GameObject prefab from Resources at 'MissingHybridPresentationPrefab'.");
			Update();
			Update();

			Assert.That(EntityManager.HasComponent<GameObjectRef>(entity), Is.False);
			Assert.That(EntityManager.HasComponent<PrefabPath>(entity), Is.False);
		}

		[UnityTest]
		public IEnumerator DisposingWorldDestroysView()
		{
			var entity = ViewFactory.Create(EntityManager).WithGameObjectNew().Entity;
			Update();
			var instance = GetView(entity);

			TearDown();
			yield return null;
			Assert.That(instance == null, Is.True);
		}

		[UnityTest]
		public IEnumerator DisposingOneWorldKeepsOtherWorldsViewAlive()
		{
			using var otherWorld = new World("Second View World", WorldFlags.Game);
			DefaultWorldInitialization.AddSystemsToRootLevelSystemGroups(otherWorld,
				DefaultWorldInitialization.GetAllSystems(WorldSystemFilterFlags.Default));
			var otherEntity = ViewFactory.Create(otherWorld.EntityManager).WithGameObjectNew().Entity;
			otherWorld.Update();
			var otherView = otherWorld.EntityManager.GetComponentData<GameObjectRef>(otherEntity).Value.Value;
			Assert.That(otherView != null, Is.True);

			var entity = ViewFactory.Create(EntityManager).WithGameObjectNew().Entity;
			Update();
			var view = GetView(entity);
			TearDown();
			yield return null;

			Assert.That(view == null, Is.True);
			Assert.That(otherView != null, Is.True);
			Assert.That(otherWorld.EntityManager.Exists(otherEntity), Is.True);
		}

		private GameObject GetView(Entity entity)
		{
			Assert.That(EntityManager.HasComponent<GameObjectRef>(entity), Is.True);
			var instance = EntityManager.GetComponentData<GameObjectRef>(entity).Value.Value;
			Assert.That(instance != null, Is.True);
			return instance;
		}

		private IEnumerator DestroyView(Entity entity, GameObject instance)
		{
			EntityManager.DestroyEntity(entity);
			Update();
			yield return null;

			Assert.That(instance == null, Is.True);
			Assert.That(EntityManager.Exists(entity), Is.False);
		}
	}

}
