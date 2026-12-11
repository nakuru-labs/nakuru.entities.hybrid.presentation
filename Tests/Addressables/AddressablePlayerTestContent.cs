#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.AddressableAssets.Initialization;
using UnityEngine.AddressableAssets.ResourceLocators;
using UnityEngine.AddressableAssets.ResourceProviders;
using UnityEngine.ResourceManagement.ResourceProviders;
using UnityEngine.ResourceManagement.Util;
using UnityEngine.TestTools;

namespace Nakuru.Entities.Hybrid.Presentation.Tests
{
	public class AddressablePlayerTestContent : IPrebuildSetupWithTestData, IPostbuildCleanupWithTestData
	{
		private const string StreamingAssetsFolder = "Assets/StreamingAssets";
		private const string Folder = StreamingAssetsFolder + "/" + AddressablePlayerTeardownTests.ContentFolder;
		private const string Marker = Folder + "/.nakuru-test-content";
		private const string CreatedStreamingAssets = "created-streaming-assets";
		private const string BundleName = "view.bundle";

		public void Setup(TestData testData)
		{
			if (!IsStandalonePlayer(testData))
				return;

			if (Directory.Exists(Folder))
				throw new InvalidOperationException($"Test content directory already exists: {Folder}");

			var sourceFolder = "Assets/NakuruPlayerTestSource-" + Guid.NewGuid().ToString("N");
			var bundleOutput = Path.Combine(Path.GetTempPath(), "nakuru-player-test-" + Guid.NewGuid().ToString("N"));
			var target = EditorUserBuildSettings.activeBuildTarget;
			var createdStreamingAssets = !Directory.Exists(StreamingAssetsFolder);
			Directory.CreateDirectory(Folder);
			File.WriteAllText(Marker, createdStreamingAssets ? CreatedStreamingAssets : string.Empty);
			try {
				AssetDatabase.CreateFolder("Assets", Path.GetFileName(sourceFolder));
				var prefabPath = CreatePrefab(sourceFolder);
				Directory.CreateDirectory(bundleOutput);
				var manifest = BuildPipeline.BuildAssetBundles(bundleOutput, new[] {
					new AssetBundleBuild {
						assetBundleName = BundleName,
						assetNames = new[] { prefabPath },
						addressableNames = new[] { AddressablePlayerTeardownTests.PrefabAddress }
					}
				}, BuildAssetBundleOptions.ChunkBasedCompression, target);

				if (manifest == null)
					throw new InvalidOperationException("Failed to build the Addressables test AssetBundle.");

				File.Copy(Path.Combine(bundleOutput, BundleName), Path.Combine(Folder, BundleName));
				WriteCatalog(target);
				AssetDatabase.Refresh();
			} catch {
				Cleanup(testData);
				throw;
			} finally {
				AssetDatabase.DeleteAsset(sourceFolder);
				if (Directory.Exists(bundleOutput))
					Directory.Delete(bundleOutput, true);
			}
		}

		public void Cleanup(TestData testData)
		{
			if (!IsStandalonePlayer(testData) || !File.Exists(Marker))
				return;

			var createdStreamingAssets = File.ReadAllText(Marker) == CreatedStreamingAssets;
			if (!AssetDatabase.DeleteAsset(Folder))
				Directory.Delete(Folder, true);

			if (createdStreamingAssets && Directory.GetFileSystemEntries(StreamingAssetsFolder).Length == 0) {
				if (!AssetDatabase.DeleteAsset(StreamingAssetsFolder))
					Directory.Delete(StreamingAssetsFolder);
			}
		}

		private static bool IsStandalonePlayer(TestData testData) =>
			(testData.TestMode & TestMode.Player) != 0 &&
			testData.TestPlatform is RuntimePlatform.OSXPlayer or RuntimePlatform.WindowsPlayer or RuntimePlatform.LinuxPlayer;

		private static string CreatePrefab(string folder)
		{
			var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
			texture.SetPixels(new[] { Color.white, Color.red, Color.green, Color.blue });
			texture.Apply();
			AssetDatabase.CreateAsset(texture, folder + "/texture.asset");

			var material = new Material(Shader.Find("Unlit/Texture")) { mainTexture = texture };
			AssetDatabase.CreateAsset(material, folder + "/material.mat");

			var view = GameObject.CreatePrimitive(PrimitiveType.Quad);
			try {
				view.GetComponent<Renderer>().sharedMaterial = material;
				var path = folder + "/view.prefab";
				PrefabUtility.SaveAsPrefabAsset(view, path);
				AssetDatabase.SaveAssets();
				return path;
			} finally {
				UnityEngine.Object.DestroyImmediate(view);
			}
		}

		private static void WriteCatalog(BuildTarget target)
		{
			const string runtimeFolder = "{UnityEngine.Application.streamingAssetsPath}/" +
				AddressablePlayerTeardownTests.ContentFolder;
			const string bundleKey = "nakuru-hybrid-test-bundle";
			const string catalogName = "catalog.json";
			const string address = AddressablePlayerTeardownTests.PrefabAddress;

			var catalog = new JsonContentCatalogData("Nakuru Player teardown test");
			catalog.ResourceProviderData.Add(ObjectInitializationData.CreateSerializedInitializationData<AssetBundleProvider>());
			catalog.ResourceProviderData.Add(ObjectInitializationData.CreateSerializedInitializationData<BundledAssetProvider>());
			catalog.SetData(new[] {
				new ContentCatalogDataEntry(typeof(IAssetBundleResource), runtimeFolder + "/" + BundleName,
					typeof(AssetBundleProvider).FullName, new object[] { bundleKey },
					extraData: new AssetBundleRequestOptions { BundleName = bundleKey }),
				new ContentCatalogDataEntry(typeof(GameObject), address, typeof(BundledAssetProvider).FullName,
					new object[] { address }, new object[] { bundleKey })
			});
			File.WriteAllBytes(Path.Combine(Folder, catalogName), catalog.SerializeToByteArray());

			var settings = new ResourceManagerRuntimeData { BuildTarget = target.ToString() };
			settings.CatalogLocations.Add(new ResourceLocationData(
				new[] { ResourceManagerRuntimeData.kCatalogAddress }, runtimeFolder + "/" + catalogName,
				typeof(JsonCatalogProvider), typeof(JsonContentCatalogData)));
			File.WriteAllText(Path.Combine(Folder, "settings.json"), JsonUtility.ToJson(settings));
		}
	}
}
#endif
