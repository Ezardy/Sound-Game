using System;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;

namespace Aniki.XSynth {
	[BurstCompile]
	internal partial struct SamplingJob : IJobParallelForDefer {
		[ReadOnly] public NativeArray<KeyEntityPair>								keys;
		[ReadOnly] public NativeParallelHashMap<XSynthKey, MessageChunk>.ReadOnly	chunks;
		[ReadOnly] public NativeParallelHashMap<XSynthKey, XSynthBuffer>.ReadOnly	buffers;
		public int																	dspBufferSize;

		unsafe public void	Execute(int index) {
			XSynthKey		key = keys[index].key;
			if (chunks.TryGetValue(key, out MessageChunk chunk)) {
				XSynthBuffer			xSynthBuffer = buffers[key];
				IntPtr					bufferPtr = (IntPtr)xSynthBuffer.buffer.Ptr;
				int						bufferLen = xSynthBuffer.buffer.Length;
				int						samplesToRead = chunk.messages.Length > 0
					? chunk.messages[0].delta - chunk.prevSamplesSinceLastMessage
					: chunk.samplesSinceLastMessage - chunk.prevSamplesSinceLastMessage;
				int						start = (xSynthBuffer.bufferStart + xSynthBuffer.pooledFrames * dspBufferSize) % bufferLen;
				int						samplesRead = 0;
				ReadSamples(xSynthBuffer.channelGroup, bufferPtr, ref start, ref samplesRead, bufferLen, samplesToRead);
				if (chunk.messages.Length > 0)
					SendAudioEvent(xSynthBuffer.channelGroup, chunk.messages[0]);
				for (int mi = 1; mi < chunk.messages.Length; mi += 1) {
					XSynthMessage	message = chunk.messages[mi];
					ReadSamples(xSynthBuffer.channelGroup, bufferPtr, ref start, ref samplesRead, bufferLen, message.delta);
					SendAudioEvent(xSynthBuffer.channelGroup, in message);
				}
				// Read samples after the last message
				if (chunk.messages.Length > 0)
					ReadSamples(xSynthBuffer.channelGroup, bufferPtr, ref start, ref samplesRead, bufferLen, chunk.samplesSinceLastMessage);
			}
		}

		private static void	ReadSamples(XSynth.XSynth_ChannelGroup group, IntPtr buff,
								ref int start, ref int samplesRead, int len, int sampleCount) {
			int	samplesToRead = math.min(sampleCount, len - start);
			samplesRead += sampleCount;
			XSynth.XSynth_ChannelGroup_ReadSamples(group, buff + start, (ulong)samplesToRead);
			sampleCount -= samplesToRead;
			start = (start + samplesToRead) % len;
			XSynth.XSynth_ChannelGroup_ReadSamples(group, buff + start, (ulong)sampleCount);
		}

		private static void	SendAudioEvent(XSynth.XSynth_ChannelGroup group, in XSynthMessage message) {
			if (message.channel == byte.MaxValue)
				XSynth.XSynth_ChannelGroup_SendAudioEventAll(
					group, message.command, (ushort)(message.data1 | (message.data2 << 8))
				);
			else
				XSynth.XSynth_ChannelGroup_SendAudioEvent(
					group, message.channel, message.command,
					(ushort)(message.data1 | (message.data2 << 8))
				);
		}
	}
}
