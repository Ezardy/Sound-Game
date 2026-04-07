using System;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

namespace Aniki.XSynth {
	[BurstCompile]
	internal partial struct HashingJob : IJobEntity {
		[ReadOnly] public NativeParallelHashMap<XSynthKey, XSynthBuffer>.ReadOnly	buffers;
		[ReadOnly] public NativeHashMap<int, XSynth.XSynth_Soundfont>.ReadOnly		soundfonts;
		public NativeList<KeyEntityPair>.ParallelWriter								subscribers;
		public NativeParallelHashMap<XSynthKey, double>.ParallelWriter				activeWeights;
		public NativeParallelHashMap<XSynthKey, double>.ParallelWriter				pausedWeights;

		public void	Execute(ref XSynthPlayer player, in DynamicBuffer<XSynthMessage> messages,
						Entity entity) {
			if ((player.state != (byte)XSynthPlayerState.STOPPED)
				 && (player.Looped && messages.Length > 1 || !player.Looped && messages.Length > 2)
				 && soundfonts.ContainsKey(player.Soundfont)) {
				NativeArray<XSynthMessage>	messagesArray = messages.AsNativeArray();
				if (player.key.hash == 0) {
					int	hash = messagesArray[0].GetHashCode();
					int	len = messagesArray.Length - math.select(1, 0, player.key.looped);
					for (int i = 1; i < len; i += 1)
						hash = HashCode.Combine(hash, messagesArray[i]);
					player.key.hash = hash;
					player.Paused = player.state == (byte)XSynthPlayerState.PAUSED;
				}
				if (player.Paused && pausedWeights.TryAdd(player.key, 0) || !player.Paused && activeWeights.TryAdd(player.key, 0)) {
					subscribers.AddNoResize(new() {
						key = player.key,
						entity = entity
					});
				}
			}
		}
	}
}
