using System.Collections.Generic;
using Latios;
using Latios.Authoring;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;

namespace Aniki.XSynth {
	[DisallowMultipleComponent]
	public class SoundfontsAuthoring : MonoBehaviour {
		public List<string>	soundfonts;
	}

	[TemporaryBakingType]
	internal struct SoundfontPathsBakeItem : ISmartBakeItem<SoundfontsAuthoring> {
		SmartBlobberHandle<SoundfontPaths>	blob;

		public bool	Bake(SoundfontsAuthoring authoring, IBaker baker) {
			bool	success = authoring.soundfonts.Count > 0;
			if (success) {
				baker.AddComponent<SoundfontPathsBlobReference>(baker.GetEntity(TransformUsageFlags.None));
				blob = baker.RequestCreateBlobAsset(authoring.soundfonts);
			}
			return success;
		}

		public readonly void	PostProcessBlobRequests(EntityManager entityManager, Entity entity) {
			entityManager.SetComponentData(entity, new SoundfontPathsBlobReference() {blob = blob.Resolve(entityManager)});
		}
	}

	internal static class SoundfontPathsSmartBlobberBakerExtensions {
		public static SmartBlobberHandle<SoundfontPaths>	RequestCreateBlobAsset(this IBaker baker, List<string> paths) {
			return baker.RequestCreateBlobAsset<SoundfontPaths, SoundfontPathsSmartBlobberRequestFilter>(new SoundfontPathsSmartBlobberRequestFilter { paths = paths });
		}
	}

	internal struct SoundfontPathsSmartBlobberRequestFilter : ISmartBlobberRequestFilter<SoundfontPaths> {
		public List<string>	paths;

		public bool	Filter(IBaker baker, Entity blobBakingEntity) {
			HashSet<string>	uniquePaths = new();
			DynamicBuffer<SoundfontPath>	buffer = baker.AddBuffer<SoundfontPath>(blobBakingEntity);
			for (int i = 0; i < paths.Count; i += 1) {
				if (uniquePaths.Add(paths[i]))
					buffer.Add(new() {key = i, path = paths[i]});
			}
			return true;
		}
	}

	[WorldSystemFilter(WorldSystemFilterFlags.BakingSystem)]
	[UpdateInGroup(typeof(Latios.Authoring.Systems.SmartBlobberBakingGroup))]
	[BurstCompile]
	internal partial struct SoundfontPathsSmartBlobberSystem : ISystem {
		public readonly void	OnCreate(ref SystemState state) {
			new SmartBlobberTools<SoundfontPaths>().Register(state.World);
		}

		[BurstCompile]
		public readonly void	OnDestroy(ref SystemState state) {
		}

		[BurstCompile]
		public void	OnUpdate(ref SystemState state) {
			new Job().ScheduleParallel();
		}

		[WithOptions(EntityQueryOptions.IncludeDisabledEntities | EntityQueryOptions.IncludePrefab)]
		[BurstCompile]
		partial struct Job : IJobEntity {
			public readonly void	Execute(ref SmartBlobberResult result, in DynamicBuffer<SoundfontPath> buffer) {
				BlobBuilder			builder = new(Allocator.Temp);
				ref SoundfontPaths	root = ref builder.ConstructRoot<SoundfontPaths>();
				builder.ConstructFromNativeArray(ref root.paths, buffer.AsNativeArray());
				BlobAssetReference<SoundfontPaths>	typedBlob = builder.CreateBlobAssetReference<SoundfontPaths>(Allocator.Persistent);
				result.blob = Unity.Entities.LowLevel.Unsafe.UnsafeUntypedBlobAssetReference.Create(typedBlob);
			}
		}
	}

	internal class SoundfontPathsBaker : SmartBaker<SoundfontsAuthoring, SoundfontPathsBakeItem> {
	}

	internal struct SoundfontPathsBlobReference : IComponentData {
		public BlobAssetReference<SoundfontPaths>	blob;
	}

	internal struct SoundfontPaths {
		public BlobArray<SoundfontPath>	paths;
	}

	[TemporaryBakingType]
	internal struct SoundfontPath : IBufferElementData {
		public int					key;
		public FixedString32Bytes	path;
	}
}