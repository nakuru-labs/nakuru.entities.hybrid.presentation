using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Unity.Entities;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.AddressableAssets.ResourceLocators;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.TestTools;

namespace Nakuru.Entities.Hybrid.Presentation.Tests
{
#if UNITY_EDITOR
	[PrebuildSetupWithTestData(typeof(AddressablePlayerTestContent))]
	[PostBuildCleanupWithTestData(typeof(AddressablePlayerTestContent))]
#endif
	public class AddressablePlayerTeardownTests : EcsTestFixture
	{
		internal const string ContentFolder = "NakuruHybridPresentationPlayerTest";
		internal const string PrefabAddress = "nakuru-teardown-test-view";

		[UnityTest]
		[UnityPlatform(RuntimePlatform.OSXPlayer, RuntimePlatform.WindowsPlayer, RuntimePlatform.LinuxPlayer)]
		public IEnumerator WorldDisposalKeepsBundleAliveUntilTheLastViewIsDestroyed()
		{
			var fixturePath = Path.Combine(Application.streamingAssetsPath, ContentFolder);
			Assert.That(File.Exists(Path.Combine(fixturePath, "view.bundle")), Is.True,
				"The prebuild step must include the test AssetBundle in the Player.");

			var previousTransform = Addressables.InternalIdTransformFunc;
			IResourceLocator addedLocator = null;

			try {
				if (!Addressables.ResourceLocators.Any()) {
					var settingsPath = Addressables.RuntimePath + "/settings.json";
					Addressables.InternalIdTransformFunc = location => location.InternalId == settingsPath
						? Path.Combine(fixturePath, "settings.json")
						: previousTransform?.Invoke(location) ?? location.InternalId;
					var catalog = Addressables.InitializeAsync(false);
					yield return catalog;
					Assert.That(catalog.Status, Is.EqualTo(AsyncOperationStatus.Succeeded), catalog.OperationException?.ToString());
					Addressables.Release(catalog);
				} else {
					var catalog = Addressables.LoadContentCatalogAsync(Path.Combine(fixturePath, "catalog.json"), false);
					yield return catalog;
					Assert.That(catalog.Status, Is.EqualTo(AsyncOperationStatus.Succeeded), catalog.OperationException?.ToString());
					addedLocator = catalog.Result;
					Addressables.Release(catalog);
				}

				var entity = ViewFactory.Create(EntityManager)
					.WithGameObjectFromAddressables(PrefabAddress).Entity;
				var deadline = Time.realtimeSinceStartup + 15f;
				do {
					Update();
					yield return null;
				} while (!EntityManager.HasComponent<GameObjectRef>(entity) && Time.realtimeSinceStartup < deadline);

				Assert.That(EntityManager.HasComponent<GameObjectRef>(entity), Is.True, "The view was never created.");
				var view = EntityManager.GetComponentData<GameObjectRef>(entity).Value.Value;
				var material = view.GetComponent<Renderer>().sharedMaterial;
				var texture = material.mainTexture;
				Assert.That(texture != null, Is.True);

				var probe = Addressables.LoadAssetAsync<GameObject>(PrefabAddress);
				try {
					yield return probe;
					Assert.That(probe.Status, Is.EqualTo(AsyncOperationStatus.Succeeded));
					Assert.That(probe.ReferenceCount, Is.GreaterThanOrEqualTo(2), "The view and the probe must share an operation.");
				} finally {
					if (probe.IsValid())
						Addressables.Release(probe);
				}

				TearDown();

				Assert.That(view != null, Is.True, "Unity defers Destroy until after the update.");
				Assert.That(probe.IsValid(), Is.True, "The bundle handle was released while the view was still alive.");
				Assert.That(material != null && texture != null, Is.True);

				deadline = Time.realtimeSinceStartup + 5f;
				while ((view != null || probe.IsValid()) && Time.realtimeSinceStartup < deadline)
					yield return null;

				Assert.That(view == null, Is.True, "The view survived World.Dispose().");
				Assert.That(probe.IsValid(), Is.False, "The last view's bundle handle leaked.");
			} finally {
				if (addedLocator != null)
					Addressables.RemoveResourceLocator(addedLocator);
				Addressables.InternalIdTransformFunc = previousTransform;
			}
		}
	}
}
