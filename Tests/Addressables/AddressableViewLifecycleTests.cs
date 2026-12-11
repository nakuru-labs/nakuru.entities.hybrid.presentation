#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using Nakuru.Entities.Hybrid.Presentation.Tests;
using NUnit.Framework;
using Unity.Entities;
using UnityEditor;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.AddressableAssets.Initialization;
using UnityEngine.AddressableAssets.ResourceLocators;
using UnityEngine.AddressableAssets.ResourceProviders;
using UnityEngine.ResourceManagement;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceLocations;
using UnityEngine.ResourceManagement.ResourceProviders;
using UnityEngine.TestTools;

namespace Nakuru.Entities.Hybrid.Presentation.Tests
{
	public class AddressableViewLifecycleTests : EcsTestFixture
	{
		private ResourceLocationMap _locator;
		private TestPrefabProvider _provider;
		private string _key;
		private GameObject _prefab;

		[UnitySetUp]
		public IEnumerator RegisterProvider()
		{
			if (!Addressables.ResourceLocators.Any()) {
				var settingsKey = Addressables.kAddressablesRuntimeDataPath;
				var previousPath = SessionState.GetString(settingsKey, string.Empty);
				var temporaryFolder = Path.Combine(Path.GetTempPath(), $"nakuru-addressables-{Guid.NewGuid():N}");
				AsyncOperationHandle<IResourceLocator> initialization = default;

				try {
					if (string.IsNullOrEmpty(previousPath))
						SessionState.SetString(settingsKey, CreateEmptyRuntimeSettings(temporaryFolder));

					initialization = Addressables.InitializeAsync(false);
					yield return initialization;
					Assert.That(initialization.Status, Is.EqualTo(AsyncOperationStatus.Succeeded),
						initialization.OperationException?.ToString());
				} finally {
					if (initialization.IsValid())
						Addressables.Release(initialization);
					if (string.IsNullOrEmpty(previousPath))
						SessionState.EraseString(settingsKey);
					if (Directory.Exists(temporaryFolder))
						Directory.Delete(temporaryFolder, true);
				}
			}

			_key = $"nakuru-addressable-view-{Guid.NewGuid():N}";
			_prefab = new GameObject("Addressables test prefab");
			_provider = new TestPrefabProvider(_key, _prefab);
			_locator = new ResourceLocationMap(_key);
			_locator.Add(_key, new ResourceLocationBase(_key, _key, _provider.ProviderId, typeof(GameObject)));
			Addressables.ResourceManager.ResourceProviders.Add(_provider);
			Addressables.AddResourceLocator(_locator);
		}

		[UnityTearDown]
		public IEnumerator UnregisterProvider()
		{
			if (_provider != null) {
				_provider.CompletePendingLoad();
				TearDown();
				yield return null;
				Addressables.RemoveResourceLocator(_locator);
				Addressables.ResourceManager.ResourceProviders.Remove(_provider);
			}

			if (_prefab != null)
				UnityEngine.Object.Destroy(_prefab);
		}

		[UnityTest]
		public IEnumerator SharedAssetIsReleasedOnlyAfterTheLastViewIsDestroyed()
		{
			var first = RequestView();
			var second = RequestView();
			Update();
			_provider.CompletePendingLoad();
			yield return null;
			Update();

			var firstView = GetView(first);
			var secondView = GetView(second);
			Assert.That(firstView, Is.Not.SameAs(secondView));
			Assert.That(_provider.LoadCount, Is.EqualTo(1));

			EntityManager.DestroyEntity(first);
			Update();
			yield return null;
			Update();

			Assert.That(firstView == null, Is.True);
			Assert.That(secondView != null, Is.True);
			Assert.That(_provider.ReleaseCount, Is.Zero);

			EntityManager.DestroyEntity(second);
			Update();
			Assert.That(_provider.ReleaseCount, Is.Zero);
			yield return null;
			Update();

			Assert.That(secondView == null, Is.True);
			Assert.That(_provider.ReleaseCount, Is.EqualTo(1));
			Assert.That(EntityManager.Exists(second), Is.False);
		}

		[UnityTest]
		public IEnumerator DestroyingEntityDuringLoadReleasesTheResultWithoutCreatingAView()
		{
			var entity = RequestView();
			Update();
			Assert.That(_provider.LoadCount, Is.EqualTo(1));
			Assert.That(EntityManager.HasComponent<GameObjectRef>(entity), Is.False);

			EntityManager.DestroyEntity(entity);
			Update();
			_provider.CompletePendingLoad();
			yield return null;
			Update();

			Assert.That(EntityManager.Exists(entity), Is.False);
			Assert.That(_provider.ReleaseCount, Is.EqualTo(1));
		}

		[UnityTest]
		public IEnumerator SynchronousRequestCreatesViewInTheProcessingUpdate()
		{
			var entity = ViewFactory.Create(EntityManager)
				.WithGameObjectFromAddressables(_key, false).Entity;

			Update();

			Assert.That(GetView(entity) != null, Is.True);
			Assert.That(_provider.LoadCount, Is.EqualTo(1));
			yield return null;
		}

		[UnityTest]
		public IEnumerator FailedLoadCreatesNoViewAndDoesNotRetryEachUpdate()
		{
			var entity = RequestView();
			Update();
			var exceptionHandler = ResourceManager.ExceptionHandler;
			try {
				// The package reports this failure with the address in its own error.
				ResourceManager.ExceptionHandler = null;
				_provider.CompletePendingLoad(false);
				LogAssert.Expect(LogType.Error, $"Could not load Addressable GameObject prefab at '{_key}'.");
				yield return null;
				Update();
				Update();

				Assert.That(EntityManager.HasComponent<GameObjectRef>(entity), Is.False);
				Assert.That(EntityManager.HasComponent<PrefabPath>(entity), Is.False);
				Assert.That(_provider.LoadCount, Is.EqualTo(1));
			} finally {
				ResourceManager.ExceptionHandler = exceptionHandler;
			}
		}

		[UnityTest]
		public IEnumerator DisposingWorldReleasesHandlesForLiveViews()
		{
			var entity = RequestView();
			Update();
			_provider.CompletePendingLoad();
			yield return null;
			Update();
			var view = GetView(entity);

			TearDown();
			var deadline = Time.realtimeSinceStartup + 5f;
			while ((view != null || _provider.ReleaseCount == 0) && Time.realtimeSinceStartup < deadline)
				yield return null;

			Assert.That(view == null, Is.True);
			Assert.That(_provider.ReleaseCount, Is.EqualTo(1));
		}

		private Entity RequestView() => ViewFactory.Create(EntityManager)
			.WithGameObjectFromAddressables(_key).Entity;

		private GameObject GetView(Entity entity)
		{
			Assert.That(EntityManager.HasComponent<GameObjectRef>(entity), Is.True);
			return EntityManager.GetComponentData<GameObjectRef>(entity).Value.Value;
		}

		private static string CreateEmptyRuntimeSettings(string folder)
		{
			Directory.CreateDirectory(folder);
			var catalogPath = Path.Combine(folder, "catalog.json");
			var catalog = new JsonContentCatalogData("Nakuru integration tests");
			catalog.SetData(Array.Empty<ContentCatalogDataEntry>());
			File.WriteAllBytes(catalogPath, catalog.SerializeToByteArray());

			var settings = new ResourceManagerRuntimeData { BuildTarget = EditorUserBuildSettings.activeBuildTarget.ToString() };
			settings.CatalogLocations.Add(new ResourceLocationData(
				new[] { ResourceManagerRuntimeData.kCatalogAddress }, catalogPath,
				typeof(JsonCatalogProvider), typeof(JsonContentCatalogData)));
			var settingsPath = Path.Combine(folder, "settings.json");
			File.WriteAllText(settingsPath, JsonUtility.ToJson(settings));
			return settingsPath;
		}

		private sealed class TestPrefabProvider : ResourceProviderBase
		{
			private readonly GameObject _prefab;
			private ProvideHandle? _pending;

			public int LoadCount { get; private set; }
			public int ReleaseCount { get; private set; }

			public TestPrefabProvider(string id, GameObject prefab)
			{
				m_ProviderId = id;
				_prefab = prefab;
			}

			public override Type GetDefaultType(IResourceLocation location) => typeof(GameObject);

			public override void Provide(ProvideHandle handle)
			{
				LoadCount++;
				_pending = handle;
				handle.SetWaitForCompletionCallback(() => {
					CompletePendingLoad();
					return true;
				});
			}

			public void CompletePendingLoad(bool succeeded = true)
			{
				if (_pending is not { } handle)
					return;

				_pending = null;
				handle.Complete(succeeded ? _prefab : null, succeeded,
					succeeded ? null : new InvalidOperationException("Test prefab load failed."));
			}

			public override void Release(IResourceLocation location, object asset) => ReleaseCount++;
		}
	}
}
#endif
