using Unity.Burst;
using Unity.Collections;
using Unity.Entities;

namespace Aniki.XSynth {
	[BurstCompile]
	internal partial struct PlayersUpdaterJob : IJobEntity {  // maybe redudant job
		[ReadOnly] public NativeParallelHashMap<XSynthKey, MessageChunk>.ReadOnly	messageChunks;

		public readonly void	Execute(ref XSynthPlayer player) {
			if (messageChunks.TryGetValue(player.key, out MessageChunk chunk)) {
				player.key.currentMessage = (player.key.currentMessage + chunk.messages.Length) % chunk.length;
				player.key.samplesSinceLastMessage = chunk.samplesSinceLastMessage;
			}
		}
	}
}
