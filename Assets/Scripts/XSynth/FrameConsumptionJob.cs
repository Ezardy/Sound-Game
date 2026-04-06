using Unity.Burst;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;

namespace Aniki.XSynth {
	[BurstCompile]
	internal partial struct FrameConsumption1Job : IJobEntity {
		[ReadOnly] public NativeParallelHashMap<XSynthKey, XSynthBuffer>.ReadOnly	buffers;
		[ReadOnly] public NativeReference<byte>.ReadOnly							consumed;
		public NativeParallelHashMap<XSynthKey, XSynthKey>.ParallelWriter			oldToNew;
		public NativeParallelHashSet<XSynthKey>.ParallelWriter						uniqueOldKeys;
		public int																	samplesPerFrame;

		public void	Execute(in XSynthPlayer player, in DynamicBuffer<XSynthMessage> messageBuffer) {
			if (consumed.Value > 0 && player.state != (byte)XSynthPlayerState.STOPPED
				&& player.key is XSynthKey oldKey
				&& buffers.TryGetValue(oldKey, out XSynthBuffer xSynthBuffer)
				&& uniqueOldKeys.Add(oldKey)) {
				XSynthKey	newKey = oldKey;
				byte		framesConsumed = (byte)math.select(consumed.Value, math.min((int)consumed.Value, xSynthBuffer.pooledFrames), xSynthBuffer.buffer.IsCreated);
				NativeArray<XSynthMessage>.ReadOnly	messages = messageBuffer.AsNativeArray().AsReadOnly();
				int	samplesConsumed = framesConsumed * samplesPerFrame;
				for (int mi = (newKey.rtCurrentMessage + 1) % messages.Length; samplesConsumed > 0;) {
					int	remSamples = messages[mi].delta - newKey.rtSamplesSinceLastMessage;
					if (samplesConsumed >= remSamples) {
						mi += (mi + 1) % messages.Length;
						newKey.rtCurrentMessage += (newKey.rtCurrentMessage + 1) % messages.Length;
						newKey.rtSamplesSinceLastMessage = 0;
						samplesConsumed -= remSamples;
					} else {
						newKey.rtSamplesSinceLastMessage += remSamples;
						samplesConsumed = 0;
					}
				}
				oldToNew.TryAdd(oldKey, newKey);
			}
		}
	}

	[BurstCompile]
	internal partial struct FrameConsumption2Job : IJobEntity {
		[ReadOnly] public NativeParallelHashMap<XSynthKey, XSynthKey>.ReadOnly	oldToNew;

		public readonly void	Execute(ref XSynthPlayer player, in DynamicBuffer<XSynthMessage> messageBuffer) {
			if (oldToNew.TryGetValue(player.key, out XSynthKey newKey)) {
				player.key = newKey;
				if (!newKey.looped && newKey.rtCurrentMessage + 1 == messageBuffer.Length)
					player.Stop();
			}
		}
	}

	[BurstCompile]
	internal partial struct FrameConsumption3Job : IJob {
		[ReadOnly] public NativeParallelHashMap<XSynthKey, XSynthKey>.ReadOnly	oldToNew;
		[ReadOnly] public NativeReference<byte>.ReadOnly						consumed;
		public NativeParallelHashMap<XSynthKey, XSynthBuffer>					buffers;
		public int																samplesPerFrame;

		public void	Execute() {
			foreach (KeyValue<XSynthKey, XSynthKey> oldNew in oldToNew) {
				XSynthBuffer	xSynthBuffer = buffers[oldNew.Key];
				buffers.Remove(oldNew.Key);
				byte	framesConsumed = (byte)math.min((int)consumed.Value, xSynthBuffer.pooledFrames);
				xSynthBuffer.bufferStart += (xSynthBuffer.bufferStart + framesConsumed * samplesPerFrame) % xSynthBuffer.buffer.Length;
				xSynthBuffer.pooledFrames -= framesConsumed;
				buffers[oldNew.Value] = xSynthBuffer;
			}
		}
	}
}
