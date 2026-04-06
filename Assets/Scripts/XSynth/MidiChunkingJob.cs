using Unity.Burst;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

namespace Aniki.XSynth {
	[BurstCompile]
	internal partial struct MidiChunkingJob : IJobParallelForDefer {
		[ReadOnly] public NativeParallelHashMap<XSynthKey, XSynthBuffer>.ReadOnly	buffers;
		[ReadOnly] public NativeArray<KeyEntityPair>								keys;
		public NativeParallelHashMap<XSynthKey, MessageChunk>.ParallelWriter		messageChunks;
		[ReadOnly] public BufferLookup<XSynthMessage>								messagesLookup;
		public XSynthSettings														settings;
		public int																	frameLength;

		public void	Execute(int i) {
			XSynthKey							key = keys[i].key;
			XSynthBuffer						xSynthBuffer = buffers[key];
			UnsafeList<float>					buffer = xSynthBuffer.buffer;
			NativeArray<XSynthMessage>.ReadOnly	messages = messagesLookup[keys[i].entity]
				.AsNativeArray().AsReadOnly();
			byte								framesToSynthesize = (byte)math.min(
				settings.bufferPoolSize - xSynthBuffer.pooledFrames,
				settings.framesPerSynthesis
			);
			if (!(framesToSynthesize == 0 || key.paused || !buffer.IsCreated || (!key.looped && key.currentMessage + 1 == messages.Length))) {
				int				samplesToSynthesize = frameLength * framesToSynthesize;
				int				m = math.select(
					key.currentMessage + 1, (key.currentMessage + 1) % messages.Length, key.looped
				);
				int				samplesToBeSynthesized = 0;
				int				mi = m;
				byte			messageCount = 0;
				MessageChunk	messageChunk = new() {
					prevSamplesSinceLastMessage = key.samplesSinceLastMessage,
					samplesSinceLastMessage = key.samplesSinceLastMessage,
					length = messages.Length,
				};
				while (samplesToSynthesize > 0 && mi < messages.Length) {
					int	remFramesBetwMes = messages[mi].delta
						- messageChunk.samplesSinceLastMessage;
					if (samplesToSynthesize >= remFramesBetwMes) {
						messageChunk.samplesSinceLastMessage = 0;
						messageCount += 1;
						mi += 1;
						if (key.looped)
							mi %= messages.Length;
						samplesToSynthesize -= remFramesBetwMes;
						samplesToBeSynthesized += remFramesBetwMes;
					} else {
						messageChunk.samplesSinceLastMessage += samplesToSynthesize;
						samplesToBeSynthesized += samplesToSynthesize;
						samplesToSynthesize = 0;
					}
				}
				FixedList128Bytes<XSynthMessage>	chunkMessages = new();
				//  if the messageCount will be greater than 16, an exception will be arised
				for (; messageCount > 0; messageCount -= 1, m = (m + 1) % messages.Length)
					chunkMessages.Add(messages[m]);
				messageChunk.messages = chunkMessages;
				messageChunk.pooledFrames = (byte)((samplesToBeSynthesized + frameLength - 1) / frameLength);
				messageChunks.TryAdd(key, messageChunk);
			}
		}
	}
}
