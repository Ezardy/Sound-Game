using System;
using System.IO;
using Latios;
using Latios.Myri;
using Latios.Myri.Systems;
using Latios.Transforms;
using Latios.Transforms.Abstract;
using Unity.Burst;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;

namespace Aniki.XSynth {
	[DisableAutoCreation]
	[RequireMatchingQueriesForUpdate]
	[UpdateInGroup(typeof(Latios.Systems.PreSyncPointGroup))]
	[UpdateBefore(typeof(AudioSystem))]
	[BurstCompile]
	public partial struct XSynthSystem : ISystem, ISystemShouldUpdate {
		private bool	initialized;

		private NativeHashMap<int, XSynth.XSynth_Soundfont>	soundfonts;
		private NativeList<XSynthBuffer>					bufferPool;
		private NativeList<JobHandle>						jobHandles;
		
		private LatiosWorldUnmanaged	latiosWorld;

		private EntityQuery	playerQuery;
		private EntityQuery	listenerQuery;

		private JobHandle	lastJH;

		private int			dspBufferSize;
		private uint		sampleRate;

		//[BurstCompile]
		public void OnCreate(ref SystemState state) {
			initialized = false;
			latiosWorld = state.GetLatiosWorldUnmanaged();
			UnityEngine.AudioSettings.GetDSPBufferSize(out dspBufferSize, out _);
			sampleRate = (uint)UnityEngine.AudioSettings.outputSampleRate;
			jobHandles = new(9, Allocator.Persistent);
			listenerQuery = state
				.Fluent().With<AudioListener>().WithWorldTransformReadOnly().Build();
			playerQuery = state
				.Fluent()
				.With<XSynthPlayer>()
				.With<AudioSourceVolume>()
				.With<AudioSourceDistanceFalloff>()
				.With<XSynthMessage>(true).WithWorldTransformReadOnly().Build();
		}

		public bool ShouldUpdateSystem(ref SystemState state) {
			if (!initialized
				&& latiosWorld.worldBlackboardEntity.HasComponent<SoundfontPathsBlobReference>()
				&& latiosWorld.worldBlackboardEntity.HasComponent<AudioSettings>()) {
				ref BlobArray<SoundfontPath>	soundfontPaths = ref latiosWorld
					.worldBlackboardEntity
					.GetComponentData<SoundfontPathsBlobReference>().blob.Value.paths;
				if (soundfontPaths.Length > 0) {
					soundfonts = new(soundfontPaths.Length, Allocator.Persistent);
					for (int i = 0; i < soundfontPaths.Length; i += 1) {
						XSynth.XSynth_Soundfont	soundfont = XSynth.XSynth_Soundfont_LoadNew(
							Path.Join(
								UnityEngine.Application.streamingAssetsPath,
								"Soundfonts",
								soundfontPaths[i].path.ToString()
							),
							XSynth.XSynth_GenDefault_SoundfontOptions());
						if (soundfont.soundfont != (IntPtr)0)
							soundfonts.Add(soundfontPaths[i].key, soundfont);
					}
					AudioSettings	myriSettings = latiosWorld
						.worldBlackboardEntity
						.GetComponentData<AudioSettings>();
					latiosWorld.worldBlackboardEntity.AddComponentDataIfMissing<XSynthSettings>(
						new() {
							minChannelCount = 4,
							framesPerBuffer = (byte)math.max(
								10,
								myriSettings.audioFramesPerUpdate + myriSettings.safetyAudioFrames
							),
							framesPerSynthesis = (byte)math.min(math.max(
									4,
									myriSettings.audioFramesPerUpdate
								), (byte)math.max(
									10,
									myriSettings.audioFramesPerUpdate
										+ myriSettings.safetyAudioFrames
								)),
							bufferPoolSize = (byte)math.max(20, (byte)math.max(
										10,
										myriSettings.audioFramesPerUpdate
											+ myriSettings.safetyAudioFrames
									))
						}
					);
					XSynthSettings	xSynthSettings = latiosWorld
						.worldBlackboardEntity.GetComponentData<XSynthSettings>();
					latiosWorld.worldBlackboardEntity.AddOrSetCollectionComponentAndDisposeOld(
						new XSynthData()
						{
							jobHandle = new(Allocator.Persistent),
							framesConsumed = new(0, Allocator.Persistent),
							buffers = new(math.max(playerQuery.CalculateEntityCount(), xSynthSettings.bufferPoolSize), Allocator.Persistent)
						}
					);
					bufferPool = new(xSynthSettings.bufferPoolSize, Allocator.Persistent);
					int	bufferSize = dspBufferSize * (xSynthSettings.framesPerBuffer + 1);
					for (ushort i = 0; i < xSynthSettings.bufferPoolSize; i += 1) {
						UnsafeList<float>	buffer = new(
							bufferSize,
							Allocator.Persistent,
							NativeArrayOptions.ClearMemory
						);
						buffer.Resize(bufferSize, NativeArrayOptions.ClearMemory);
						bufferPool.Add(new() {
							buffer = buffer,
							channelGroup = new() {group = IntPtr.Zero},
							bufferStart = 0,
							pooledFrames = 0
						});
					}
					initialized = true;
				} else
					state.Enabled = false;
			}
			return initialized && !playerQuery.IsEmptyIgnoreFilter;
		}

		[BurstCompile]
		public void OnDestroy(ref SystemState state) {
			if (jobHandles.IsCreated)
				jobHandles.Dispose();
			if (bufferPool.IsCreated) {
				foreach (XSynthBuffer buffer in bufferPool)
					buffer.buffer.Dispose();
				bufferPool.Dispose();
			}
			if (soundfonts.IsCreated) {
				NativeArray<XSynth.XSynth_Soundfont>	keyVal = soundfonts
					.GetValueArray(Allocator.Temp);
				for (int i = 0; i < keyVal.Length; i += 1)
					XSynth.XSynth_Soundfont_Remove(keyVal[i]);
				soundfonts.Dispose();
			}
		}

		[BurstCompile]
		public void OnUpdate(ref SystemState state){
			JobHandle	ecsJH = state.Dependency;

			ComponentLookup<XSynthPlayer>	playerLookup = SystemAPI
				.GetComponentLookup<XSynthPlayer>(true);
			BufferLookup<XSynthMessage>		messagesLookup = SystemAPI
				.GetBufferLookup<XSynthMessage>(true);
			
			int	playerCount = playerQuery.CalculateEntityCount();
			NativeList<KeyEntityPair>			requests = new(
				playerCount, Allocator.TempJob);
			NativeParallelHashMap<XSynthKey, double>	weightsInRange = new(
				playerCount, Allocator.TempJob);
			NativeParallelHashMap<XSynthKey, double>	weightsOutRange = new(
				playerCount, Allocator.TempJob);
			NativeParallelHashMap<XSynthKey, double>	weightsPaused = new(
				playerCount, Allocator.TempJob);
			NativeParallelHashMap<XSynthKey, XSynthKey>	oldToNew = new(
				playerCount, Allocator.TempJob);
			NativeParallelHashSet<XSynthKey>			uniqueOldKeys = new(
				playerCount, Allocator.TempJob);
			NativeArray<WorldTransform>	listenerTransforms = listenerQuery
					.ToComponentDataArray<WorldTransform>(Allocator.TempJob);

			XSynthData										xSynthData = latiosWorld
				.worldBlackboardEntity.GetCollectionComponent<XSynthData>();
			NativeParallelHashMap<XSynthKey, XSynthBuffer>	buffers = xSynthData.buffers;

			AudioSettings	myriSettings = latiosWorld
				.worldBlackboardEntity.GetComponentData<AudioSettings>();
			XSynthSettings	xsynthSettings = latiosWorld
				.worldBlackboardEntity.GetComponentData<XSynthSettings>();
			byte			framesPerBuffer = (byte)math.max(
				xsynthSettings.framesPerBuffer,
				myriSettings.audioFramesPerUpdate + myriSettings.safetyAudioFrames
			);
			latiosWorld.worldBlackboardEntity.SetComponentData<XSynthSettings>(new() {
				minChannelCount = xsynthSettings.minChannelCount,
				framesPerBuffer = framesPerBuffer,
				framesPerSynthesis = (byte)math.min(math.max(
						xsynthSettings.framesPerSynthesis,
						myriSettings.audioFramesPerUpdate),
						framesPerBuffer
					),
				bufferPoolSize = (byte)math.max((int)xsynthSettings.bufferPoolSize, framesPerBuffer)
			});
			NativeParallelHashMap<XSynthKey, MessageChunk>	messages = new(
				xsynthSettings.bufferPoolSize,
				Allocator.TempJob
			);

			jobHandles.Clear();
			lastJH.Complete();

			JobHandle	frameConsumption1JH = new FrameConsumption1Job {
				buffers = buffers.AsReadOnly(),
				consumed = xSynthData.framesConsumed.AsReadOnly(),
				oldToNew = oldToNew.AsParallelWriter(),
				uniqueOldKeys = uniqueOldKeys.AsParallelWriter(),
				samplesPerFrame = dspBufferSize
			}.ScheduleParallel(playerQuery, ecsJH);

			JobHandle	frameConsumption2JH = new FrameConsumption2Job {
				oldToNew = oldToNew.AsReadOnly()
			}.ScheduleParallel(playerQuery, frameConsumption1JH);

			JobHandle	frameConsumption3JH = new FrameConsumption3Job {
				oldToNew = oldToNew.AsReadOnly(),
				consumed = xSynthData.framesConsumed.AsReadOnly(),
				buffers = buffers,
				samplesPerFrame = dspBufferSize
			}.Schedule(frameConsumption1JH);

			JobHandle	frameConsumptionJH = JobHandle.CombineDependencies(frameConsumption2JH, frameConsumption3JH);

			JobHandle	hashingJH = new HashingJob {
				subscribers = requests.AsParallelWriter(),
				activeWeights = weightsOutRange.AsParallelWriter(),
				pausedWeights = weightsPaused.AsParallelWriter(),
				buffers = buffers.AsReadOnly(),
				soundfonts = soundfonts.AsReadOnly(),
			}.ScheduleParallel(playerQuery, frameConsumptionJH);

			JobHandle	weightingJH = new WeightingJob {
				listenerTransforms = listenerTransforms.AsReadOnly(),
				weightsInRange = weightsInRange,
				weightsOutRange = weightsOutRange,
				weightsPaused = weightsPaused
			}.Schedule(playerQuery, hashingJH);

			JobHandle	groupAddingDroppingJH = new GroupAddingDroppingJob {
				playerLookup = playerLookup,
				requests = requests.AsDeferredJobArray(),
				weightsInRange = weightsInRange.AsReadOnly(),
				weightsOutRange = weightsOutRange.AsReadOnly(),
				weightsPaused = weightsPaused.AsReadOnly(),
				soundfonts = soundfonts.AsReadOnly(),
				buffers = buffers,
				bufferPool = bufferPool,
				xsynthSettings = xsynthSettings,
				messagesLookup = messagesLookup,
				frameLength = dspBufferSize,
				sampleRate = sampleRate
			}.Schedule(weightingJH);

			JobHandle	midiChunkingJH = new MidiChunkingJob {
				buffers = buffers.AsReadOnly(),
				keys = requests.AsDeferredJobArray(),
				messagesLookup = messagesLookup,
				settings = xsynthSettings,
				messageChunks = messages.AsParallelWriter(),
				frameLength = dspBufferSize
			}.Schedule(requests, 4, groupAddingDroppingJH);

			JobHandle	playersUpdaterJH = new PlayersUpdaterJob {
				messageChunks = messages.AsReadOnly(),
			}.ScheduleParallel(playerQuery, midiChunkingJH);

			JobHandle	samplingJH = new SamplingJob {
				keys = requests.AsDeferredJobArray(),
				chunks = messages.AsReadOnly(),
				buffers = buffers.AsReadOnly(),
				dspBufferSize = dspBufferSize
			}.Schedule(requests, 1, midiChunkingJH);

			JobHandle	bufferUpdaterJH = new BufferUpdaterJob {
				chunks = messages.AsReadOnly(),
				buffers = buffers,
				consumedFrames = xSynthData.framesConsumed
			}.Schedule(samplingJH);

			state.Dependency = playersUpdaterJH;
			jobHandles.AddNoResize(uniqueOldKeys.Dispose(frameConsumption1JH));
			jobHandles.AddNoResize(oldToNew.Dispose(frameConsumptionJH));
			jobHandles.AddNoResize(listenerTransforms.Dispose(weightingJH));
			jobHandles.AddNoResize(weightsInRange.Dispose(groupAddingDroppingJH));
			jobHandles.AddNoResize(weightsOutRange.Dispose(groupAddingDroppingJH));
			jobHandles.AddNoResize(weightsPaused.Dispose(groupAddingDroppingJH));
			jobHandles.AddNoResize(requests.Dispose(samplingJH));
			jobHandles.AddNoResize(messages.Dispose(JobHandle.CombineDependencies(bufferUpdaterJH, playersUpdaterJH)));
			jobHandles.AddNoResize(bufferUpdaterJH);
			lastJH = JobHandle.CombineDependencies(jobHandles.AsArray());
			xSynthData.jobHandle.Value = lastJH;

			latiosWorld.UpdateCollectionComponentDependency<XSynthData>(
				latiosWorld.worldBlackboardEntity,
				lastJH,
				false
			);
		}
	}
}
