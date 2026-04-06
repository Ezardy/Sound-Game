using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;

namespace Aniki.XSynth {
	[BurstCompile]
	internal partial struct BufferUpdaterJob : IJob {
		[ReadOnly] public NativeParallelHashMap<XSynthKey, MessageChunk>.ReadOnly	chunks;
		public NativeReference<byte>												consumedFrames;

		public NativeParallelHashMap<XSynthKey, XSynthBuffer>	buffers;

		public void	Execute() {
			consumedFrames.Value = 0;
			NativeKeyValueArrays<XSynthKey, MessageChunk> keyVal = chunks.GetKeyValueArrays(Allocator.Temp);
			for (int i = 0; i < keyVal.Length; i += 1) {
				XSynthKey		key = keyVal.Keys[i];
				MessageChunk	chunk = keyVal.Values[i];
				XSynthKey		newKey = key;
				XSynthBuffer	xSynthBuffer = buffers[key];
				newKey.samplesSinceLastMessage = chunk.samplesSinceLastMessage;
				newKey.currentMessage = (newKey.currentMessage + chunk.messages.Length)
					% chunk.length;
				xSynthBuffer.pooledFrames += chunk.pooledFrames;
				buffers.Remove(key);
				buffers[newKey] = xSynthBuffer;
			}
		}
	}
}
