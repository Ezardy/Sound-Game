using System;
using Latios;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;
using static Aniki.XSynth.XSynth;

namespace Aniki.XSynth {
	public partial struct XSynthData : ICollectionComponent {
		public NativeReference<JobHandle>						jobHandle;
		public NativeReference<byte>							framesConsumed;
		public NativeParallelHashMap<XSynthKey, XSynthBuffer>	buffers;

		public JobHandle TryDispose(JobHandle inputDeps) {
			JobHandle	combination = JobHandle.CombineDependencies(jobHandle.Value, inputDeps);
			if (buffers.IsCreated) {
				NativeArray<XSynthBuffer> buffersToDispose = buffers.GetValueArray(Allocator.TempJob);
				NativeList<JobHandle> buffersJobHandles = new(buffersToDispose.Length + 2, Allocator.TempJob) {
					jobHandle.Dispose(combination),
					framesConsumed.Dispose(combination)
				};
				foreach (XSynthBuffer buffer in buffersToDispose) {
					if (buffer.buffer.IsCreated) {
						buffersJobHandles.Add(buffer.buffer.Dispose(combination));
						XSynth_ChannelGroup_ClearSoundfonts(buffer.channelGroup);
						XSynth_ChannelGroup_Drop(buffer.channelGroup);
					}
				}
				combination = JobHandle.CombineDependencies(buffersJobHandles.AsArray());
				combination = buffersJobHandles.Dispose(buffersToDispose.Dispose(buffers.Dispose(combination)));
			}
			return combination;
		}
	}

	public struct XSynthKey : IEquatable<XSynthKey> {
		internal int	hash;
		internal byte	soundfont;
		internal int	samplesSinceLastMessage;  // for merging paused and unpaused buffers and MidiControlJob
		internal int	rtSamplesSinceLastMessage;
		internal int	currentMessage;
		internal int	rtCurrentMessage;
		internal bool	paused;
		internal bool	looped;

		public readonly bool	Equals(XSynthKey other) {
			return hash == other.hash && paused == other.paused
				&& rtCurrentMessage == other.rtCurrentMessage
				&& rtSamplesSinceLastMessage == other.rtSamplesSinceLastMessage;
		}

		public override readonly int	GetHashCode() {
			return HashCode.Combine(hash, paused, rtCurrentMessage, rtSamplesSinceLastMessage);
		}
	}

	internal struct MessageChunk {
		public int								prevSamplesSinceLastMessage;
		public int								samplesSinceLastMessage;
		public int								length;
		public byte								pooledFrames;
		public FixedList128Bytes<XSynthMessage>	messages;
	}

	public struct XSynthBuffer {
		internal XSynth_ChannelGroup	channelGroup;

		public UnsafeList<float>	buffer;
		public int					bufferStart;
		public byte					pooledFrames;
	}

	[Serializable]
	[InternalBufferCapacity(0)]
	public struct XSynthMessage : IBufferElementData {
		public int	delta;
		public byte	channel;
		public byte	command;
		public byte	data1;
		public byte	data2;

		public override readonly int	GetHashCode() {
			return (int)math.hash(new int2(delta, channel << 24 | command << 16 | data1 << 8 | data2));
		}
	}

	public struct XSynthPlayer : IComponentData {
		internal byte	channelCount;

		public XSynthKey	key;
		public byte			state;

		public byte	Soundfont {
			readonly get => key.soundfont;
			set => key.soundfont = value;
		}

		public bool	Paused {
			readonly get => key.paused;
			set {
				key.paused = value;
				state = value ? (byte)XSynthPlayerState.PAUSED : (byte)XSynthPlayerState.PLAYING;
			}
		}

		public bool	Looped {
			readonly get => key.looped;
			set => key.looped = value;
		}

		public void	Stop() {
			state = (byte)XSynthPlayerState.STOPPED;
			key.hash = 0;
			key.currentMessage = -1;
			key.rtCurrentMessage = -1;
			key.samplesSinceLastMessage = 0;
			key.rtSamplesSinceLastMessage = 0;
		}

		public readonly int	SamplesSinceLastMessage => key.samplesSinceLastMessage;

		public readonly int	CurrentMessage => key.currentMessage;
	}

	public struct XSynthSettings : IComponentData {
		public byte	minChannelCount;
		public byte	framesPerBuffer;
		public byte	framesPerSynthesis;
		public byte	bufferPoolSize;
	}

	public enum XSynthPlayerState : byte {
		PLAYING,
		STOPPED,
		PAUSED
	}

	internal struct KeyEntityPair {
		public XSynthKey	key;
		public Entity		entity;
	}
}
