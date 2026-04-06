//using Unity.Burst;
using System;
using Unity.Burst;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Entities;
using Unity.Jobs;
using static Aniki.XSynth.XSynth;

namespace Aniki.XSynth {
	[BurstCompile]
	internal partial struct GroupAddingDroppingJob : IJob {
		[ReadOnly] public ComponentLookup<XSynthPlayer>					playerLookup;
		[ReadOnly] public BufferLookup<XSynthMessage>					messagesLookup;
		[ReadOnly] public NativeArray<KeyEntityPair>					requests;  // There may be useless requests, which are not presented in the buffers
		public NativeParallelHashMap<XSynthKey, double>.ReadOnly		weightsInRange;
		public NativeParallelHashMap<XSynthKey, double>.ReadOnly		weightsOutRange;
		public NativeParallelHashMap<XSynthKey, double>.ReadOnly		weightsPaused;
		[ReadOnly] public NativeHashMap<int, XSynth_Soundfont>.ReadOnly	soundfonts;
		public NativeList<XSynthBuffer>									bufferPool;
		public NativeParallelHashMap<XSynthKey, XSynthBuffer>			buffers;
		public XSynthSettings											xsynthSettings;
		public int														frameLength;
		public uint														sampleRate;

		public void Execute() {
			NativeParallelHashMap<XSynthKey, double>	activeWeightsInRange = new(
				weightsInRange.Count(), Allocator.Temp);
			NativeParallelHashMap<XSynthKey, double>	activeWeightsOutRange = new(
				weightsOutRange.Count(), Allocator.Temp);
			NativeParallelHashMap<XSynthKey, double>	activeWeightsPaused = new(
				weightsPaused.Count(), Allocator.Temp);
			NativeArray<XSynthKey> oldKeys = buffers.GetKeyArray(Allocator.Temp);
			for (int i = 0; i < oldKeys.Length; i += 1) {
				XSynthKey	key = oldKeys[i];
				// Remove keys that are not in the requests
				if ((key.paused && !weightsPaused.ContainsKey(key))
					|| !(key.paused || weightsInRange.ContainsKey(key) || weightsOutRange.ContainsKey(key))) {
					XSynthKey	newKey = key;
					newKey.paused = !newKey.paused;
					XSynthBuffer	buffer = buffers[key];
					buffers.Remove(key);
					// If the key is presented, but is stored in another group, it will be switched
					if (newKey.paused && weightsPaused.ContainsKey(newKey)
						|| (!newKey.paused && weightsInRange.ContainsKey(newKey) || weightsOutRange.ContainsKey(key))) {
						if (buffer.buffer.IsCreated) {
							if (newKey.paused && weightsInRange.ContainsKey(key))
								activeWeightsPaused[newKey] = weightsInRange[key];
							else if (newKey.paused && weightsOutRange.ContainsKey(key))
								activeWeightsPaused[newKey] = weightsOutRange[key];
							else if (weightsInRange.ContainsKey(newKey))
								activeWeightsInRange[newKey] = weightsPaused[key];
							else
								activeWeightsOutRange[newKey] = weightsPaused[key];
						}
						buffers[newKey] = buffer;
					// if the key is not presented, but the buffer is created, it will be dropped
					} else if (buffer.buffer.IsCreated) {
						XSynth_ChannelGroup_ClearSoundfonts(buffer.channelGroup);
						XSynth_ChannelGroup_Drop(buffer.channelGroup);
						bufferPool.Add(buffer);
					}
				} else if (buffers[key].buffer.IsCreated) {
					if (key.paused)
						activeWeightsPaused[key] = weightsPaused[key];
					else if (weightsInRange.TryGetValue(key, out double weight))
						activeWeightsInRange[key] = weight;
					else
						activeWeightsOutRange[key] = weightsOutRange[key];
				}
			}
			for (int i = 0; i < requests.Length; i += 1) {
				int			newBufferSize = frameLength * (xsynthSettings.framesPerBuffer + 1);
				XSynthKey	hash = requests[i].key;
				XSynthKey	unpausedHash = new() {hash = hash.hash, paused = false};
				if (buffers.TryGetValue(hash, out XSynthBuffer xsynthBuffer)) {
					if (xsynthBuffer.buffer.IsCreated) {
						if (xsynthBuffer.pooledFrames > 0 || !hash.paused && weightsInRange.ContainsKey(hash)) {
							UnsafeList<float>	buffer = xsynthBuffer.buffer;
							int					oldBufferSize = buffer.Length;
							if (xsynthBuffer.pooledFrames == 0 && oldBufferSize != newBufferSize) {
								xsynthBuffer.bufferStart = 0;
								buffer.Resize(newBufferSize, NativeArrayOptions.ClearMemory);
								xsynthBuffer.buffer = buffer;
								buffers[hash] = xsynthBuffer;
							}
						} else {
							XSynth_ChannelGroup_ClearSoundfonts(xsynthBuffer.channelGroup);
							XSynth_ChannelGroup_Drop(xsynthBuffer.channelGroup);
							if (hash.paused)
								buffers.Remove(hash);
							else
								buffers[hash] = new();
							bufferPool.Add(xsynthBuffer);
						}
					} else if (weightsInRange.ContainsKey(hash))
						RestoreBuffer(ref hash, requests[i].entity, activeWeightsInRange, activeWeightsOutRange, activeWeightsPaused);
				} else if (hash.paused) {
					if (buffers.ContainsKey(unpausedHash) && bufferPool.Length > 0) {
						XSynthBuffer	oldBuffer = buffers[unpausedHash];
						XSynthBuffer	buffer = TakeBuffer(in hash, requests[i].entity, oldBuffer.bufferStart, oldBuffer.pooledFrames);
						activeWeightsPaused[hash] = weightsPaused[hash];
						buffer.buffer.Clear();
						buffer.buffer.CopyFrom(oldBuffer.buffer);
						buffers[hash] = buffer;
					}
				} else if (weightsInRange.ContainsKey(hash)) {
					if (bufferPool.Length > 0) {
						buffers[hash] = TakeBuffer(in hash, requests[i].entity, 0, 0);
						activeWeightsInRange[hash] = weightsInRange[hash];
					} else {
						XSynthBuffer	stolen = StealBuffer(in hash, requests[i].entity, activeWeightsInRange, activeWeightsOutRange, activeWeightsPaused);
						if (stolen.buffer.IsCreated)
							activeWeightsInRange[hash] = weightsInRange[hash];
						buffers[hash] = stolen;
					}
				} else
					buffers[hash] = new();
			}
		}

		private XSynthBuffer	TakeBuffer(in XSynthKey key, Entity entity, int bufferStart, byte pooledFrames) {
			XSynthBuffer	buffer = bufferPool[^1];
			bufferPool.RemoveAt(bufferPool.Length - 1);
			buffer.channelGroup = CreateChannelGroup(
				playerLookup[entity].channelCount, key.soundfont
			);
			buffer.bufferStart = bufferStart;
			buffer.pooledFrames = pooledFrames;
			return buffer;
		}

		private XSynthBuffer	StealBuffer(in XSynthKey key, Entity entity,
			NativeParallelHashMap<XSynthKey, double> activeWeightsInRange,
			NativeParallelHashMap<XSynthKey, double> activeWeightsOutRange,
			NativeParallelHashMap<XSynthKey, double> activeWeightsPaused) {
			XSynthKey		minKey;
			XSynthBuffer	stolenBuffer;
			if (!activeWeightsPaused.IsEmpty) {
				minKey = GetKeyByLowestWeight(activeWeightsPaused);
				activeWeightsPaused.Remove(minKey);
			} else if (!activeWeightsOutRange.IsEmpty) {
				minKey = GetKeyByLowestWeight(activeWeightsOutRange);
				activeWeightsOutRange.Remove(minKey);
			} else if (!activeWeightsInRange.IsEmpty) {
				minKey = GetKeyByLowestWeight(activeWeightsInRange);
				if (activeWeightsInRange[minKey] < weightsInRange[key])
					activeWeightsInRange.Remove(minKey);
				else
					minKey = new();
			} else
				minKey = new();
			if (minKey.hash > 0) {
				stolenBuffer = buffers[minKey];
				buffers[minKey] = new();
				XSynth_ChannelGroup_ClearSoundfonts(stolenBuffer.channelGroup);
				XSynth_ChannelGroup_Drop(stolenBuffer.channelGroup);
				stolenBuffer.bufferStart = 0;
				stolenBuffer.pooledFrames = 0;
				stolenBuffer.channelGroup = CreateChannelGroup(
					playerLookup[entity].channelCount, key.soundfont
			);
			} else
				stolenBuffer = new();
			return stolenBuffer;
		}

		private static XSynthKey	GetKeyByLowestWeight(NativeParallelHashMap<XSynthKey, double> weights) {
			double	w = double.PositiveInfinity;
			XSynthKey	min = new();
			foreach (KeyValue<XSynthKey, double> e in weights) {
				if (w > e.Value) {
					w = e.Value;
					min = e.Key;
				}
			}
			return min;
		}

		private void	RestoreBuffer(ref XSynthKey key, Entity entity,
			NativeParallelHashMap<XSynthKey, double> activeWeightsInRange,
			NativeParallelHashMap<XSynthKey, double> activeWeightsOutRange,
			NativeParallelHashMap<XSynthKey, double> activeWeightsPaused) {
			buffers.Remove(key);
			XSynthBuffer	buffer;
			if (bufferPool.Length > 0)
				buffer = TakeBuffer(in key, entity, 0, 0);
			else
				buffer = StealBuffer(in key, entity, activeWeightsInRange, activeWeightsOutRange,
					activeWeightsPaused);
			if (buffer.buffer.IsCreated) {
				activeWeightsInRange[key] = weightsInRange[key];
				NativeArray<XSynthMessage>.ReadOnly	messages = messagesLookup[entity].AsNativeArray().AsReadOnly();
				for (int i = 0; i < key.rtCurrentMessage; i += 1) {
					XSynthMessage	message = messages[i];
					if (message.channel == byte.MaxValue)
						XSynth_ChannelGroup_SendAudioEventAll(
							buffer.channelGroup, message.command, (ushort)(message.data1 | (message.data2 << 8))
						);
					else
						XSynth_ChannelGroup_SendAudioEvent(
							buffer.channelGroup, message.channel, message.command,
							(ushort)(message.data1 | (message.data2 << 8))
						);
				}
				key.currentMessage = key.rtCurrentMessage;
				key.samplesSinceLastMessage = key.rtSamplesSinceLastMessage;
			}
			buffers[key] = buffer;
		}

		private unsafe readonly XSynth_ChannelGroup	CreateChannelGroup(byte channelCount, byte soundfonti) {
			XSynth_ChannelGroup	group = XSynth_ChannelGroup_Create_Raw(
				sampleRate,
				XSYNTH_AUDIO_CHANNELS_MONO,
				channelCount,
				true,
				0,
				0
			);
			XSynth_Soundfont	soundfont = soundfonts[soundfonti];
			XSynth_ChannelGroup_SetSoundfonts(group, new IntPtr(&soundfont), 1);
			return group;
		}
	}
}
