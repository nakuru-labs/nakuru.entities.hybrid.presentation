using Unity.Collections;
using Unity.Entities;

namespace Nakuru.Entities.Hybrid.Presentation
{

	public struct PrefabOriginAddressables : ICleanupComponentData { }

	internal struct PrefabFromAddressablesLoadingOperation : IComponentData { }

	public static class AddressableViewRequests
	{
		public static ViewElement.Configurator WithGameObjectFromAddressables(
			this ViewElement.Configurator cfg, FixedString128Bytes path, bool async = true)
		{
			if (async)
				cfg.WithComponent<RequestPrefabAsync>();

			return cfg.WithComponent<PrefabOriginAddressables>()
			          .WithComponent(new PrefabPath { Value = path });
		}
	}

}
