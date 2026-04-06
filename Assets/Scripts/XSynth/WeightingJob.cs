using System.Linq;
using Latios.Myri;
using Latios.Transforms;
using Latios.Transforms.Abstract;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

namespace Aniki.XSynth {
	[BurstCompile]
	internal partial struct WeightingJob : IJobEntity {
		[ReadOnly] public NativeArray<WorldTransform>.ReadOnly	listenerTransforms;

		public NativeParallelHashMap<XSynthKey, double>	weightsInRange;
		public NativeParallelHashMap<XSynthKey, double>	weightsOutRange;
		public NativeParallelHashMap<XSynthKey, double>	weightsPaused;

		public void Execute(in XSynthPlayer player, in AudioSourceVolume volume, in AudioSourceDistanceFalloff falloff, WorldTransformReadOnlyAspect transform) {
			if (player.state != (byte)XSynthPlayerState.STOPPED) {
				if (player.Paused) {
					if (weightsPaused.TryGetValue(player.key, out double weight)) {
						GetWeightForPlayer(ref weight, volume.volume, transform.position);
						weightsPaused[player.key] = weight;
					}
				} else {
					if (weightsInRange.TryGetValue(player.key, out double weight)) {
						GetWeightForPlayer(ref weight, volume.volume, transform.position);
						weightsInRange[player.key] = weight;
					} else if (weightsOutRange.TryGetValue(player.key, out weight)) {
						bool inRange = false;
						for (int i = 0; i < listenerTransforms.Length; i += 1) {
							double distance = math.distancesq(transform.position, listenerTransforms[i].position);
							inRange = inRange || distance <= falloff.outerRange * falloff.outerRange;
							weight += (1 + math.log10(volume.volume)) / distance;
						}
						if (inRange) {
							weightsOutRange.Remove(player.key);
							weightsInRange[player.key] = weight;
						} else
							weightsOutRange[player.key] = weight;
					}
				}
			}
		}

		private readonly void	GetWeightForPlayer(ref double weight, float volume, in float3 position) {
			for (int i = 0; i < listenerTransforms.Length; i += 1, weight += (1 + math.log10(volume)) / math.distancesq(position, listenerTransforms[i].position));
		}
	}
}
