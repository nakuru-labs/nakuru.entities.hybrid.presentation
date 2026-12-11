using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

namespace Nakuru.Entities.Hybrid.Presentation
{
	
	public partial struct ViewElement
	{
		public struct Tag : IComponentData
		{ }
	}
	
	public struct PreviousWorldMatrix : IComponentData
	{
		public float4x4 Value;
	}
	
	public struct PrefabOriginResources : ICleanupComponentData
	{ }
	
	public struct RequestNewGameObject : IComponentData
	{ }
	
	public struct PrefabPath : IComponentData
	{
		public FixedString128Bytes Value;
	}

	public struct RequestPrefabAsync : IComponentData
	{ }
	
	internal struct PrefabFromResourcesLoadingOperation : IComponentData { }
	
	public struct PrefabRef : ICleanupComponentData
	{
		public UnityObjectRef<GameObject> Value;
	}
	
	public struct GameObjectRef : ICleanupComponentData
	{
		public UnityObjectRef<GameObject> Value;
		internal UnityObjectRef<Transform> Transform;

		internal static void RecordBirth(EntityCommandBuffer ecb, Entity entity, GameObject instance)
		{
			ecb.AddComponent(entity, new GameObjectRef { Value = instance, Transform = instance.transform });
			ecb.AddComponent(entity, new ViewTransformState { NeedsPose = true, NeedsBasis = true });
			ecb.AddComponent<PreviousWorldMatrix>(entity);
			ecb.AddComponent<ViewElement.Event.OnTransformChanged>(entity);
			ecb.SetComponentEnabled<ViewElement.Event.OnTransformChanged>(entity, false);
			ecb.AddComponent<ViewElement.Event.OnBorn>(entity);
		}
	}

	internal struct ViewTransformState : IComponentData
	{
		public float4x4 Matrix;
		public UnityObjectRef<Transform> Parent;
		public bool NeedsPose;
		public bool NeedsBasis;
		public bool NeedsParent;
		public bool MatchesLocalTransform;
	}

}
