using UnityEngine;
//using UniRx;
using System;
using Cysharp.Threading.Tasks;
using System.Linq;
using System.Collections.Generic;
using AYellowpaper.SerializedCollections;
using System.IO;
using Unity.Collections;
using MyBox;

namespace Aniki.PlayerInput {
	[RequireComponent(typeof(Lasp.AudioLevelTracker))]
	public class VoogleAndBeatDetector : MonoBehaviour {
		private SpectralFluxAnalyzer							fluxAnalyzer;
		private Lasp.AudioLevelTracker							audioInput;
		private Lasp.SpectrumAnalyzer							analyzer;
		private NativeArray<float>								fullBuffer;
		private int												sampleRate;
		private uint											inactivitySamplesCount;
		private uint											currentInactivitySamplesCount = 0;
		private int												writeHead = 0;
		private int												sendHead = 0;
		private int												samplesPerSegment;
		private string											savedSegmentsPath;
		private NativeSlice<float>								slice;

		[Separator("Beat Detector", true)]
		//[SerializeField]
		//[InitializationField]
		//private bool											printBeats = false;
		[SerializeField, Range(1.0f, 5.0f)]
		private float											peakThresholdMultiplier = 1.5f;
		[SerializeField, Range(3, 100)]
		private int												thresholdWindow = 30;
		[SerializeField]
		[DefinedValues(128, 256, 512, 1024, 2048)]
		private int												resolution = 512;
		[Separator("Voice activity detector")]
		[SerializeField]
		private float											inactiveActivityDurationSeconds = 0.3f;
		[SerializeField, Range(0.0f, 1.0f)]
		private float											normActiveLevel = 0.1f;
		[Separator("Voogle")]
		//[SerializeField]
		//[InitializationField]
		//private bool											debugSegments = false;
		//[SerializeField]
		//[ConditionalField(nameof(debugSegments))]
		//private bool											saveSegments = false;
		[SerializeField, Range(0.1f, 1.0f)]
		private float											minQueryDurationSeconds = 0.5f;
		[SerializeField, Range(1.0f, 10.0f)]
		private float											maxQueryDurationSeconds = 4.0f;
/*
		[SerializeField]
		private uint											matchesCount = 4;
		[SerializeField]
		private SerializedDictionary<GroupSpecification, bool>	voogleGroups;
*/

		public bool												IsVoiceActive {get; private set;} = false;
		public SpectralFluxInfo									LastFluxInfo {get => fluxAnalyzer?.LastFluxInfo;}
		public SpectralFluxInfo									LastAnalyzedFluxInfo {get => fluxAnalyzer?.LastAnalyzedFluxInfo;}

/*
		[Serializable]
		public struct GroupSpecification {
			public Voogle.proto.VoogleGroup	group;
			public string					description;
		}
*/

		private void	Start() {
			audioInput = GetComponent<Lasp.AudioLevelTracker>();
			analyzer = gameObject.AddComponent<Lasp.SpectrumAnalyzer>();
			analyzer.useDefaultDevice = audioInput.useDefaultDevice;
			analyzer.deviceID = audioInput.deviceID;
			analyzer.channel = audioInput.channel;
			analyzer.resolution = resolution;
			analyzer.dynamicRange = audioInput.dynamicRange;
			analyzer.autoGain = audioInput.autoGain;
			analyzer.gain = audioInput.gain;
			fluxAnalyzer = new() {
				Resolution = resolution,
				ThresholdMultiplier = peakThresholdMultiplier,
				ThresholdWindowSize = thresholdWindow
			};
			savedSegmentsPath = Path.Join(Application.persistentDataPath, "voogle", "saved_segments");
			Directory.CreateDirectory(savedSegmentsPath);
			//if (printBeats)
			//	CountingMessageBroker.Subscribe<SpectralFluxInfo>(i => OnBeat(i)).AddTo(this);
			//if (debugSegments)
			//	CountingMessageBroker.Subscribe<VoiceQuery>(v => OnVoiceQueryReceived(v)).AddTo(this);
			sampleRate = Lasp.AudioSystem.GetInputDevice(audioInput.deviceID).SampleRate;
			inactivitySamplesCount = (uint)(sampleRate * inactiveActivityDurationSeconds);
			samplesPerSegment = (int)(sampleRate * minQueryDurationSeconds);
			fullBuffer = new((int)(sampleRate * maxQueryDurationSeconds), Allocator.Persistent);
		}

		private void	Update() {
			slice = audioInput.audioDataSlice;
			DetectVoice();
			//PackMicroInput();
			AnalizeVoice();
		}
/*
		private void	PackMicroInput() {
			if (CountingMessageBroker.SubscribersCount(typeof(VoiceQuery)) > 0) {
				if (IsVoiceActive) {
					int	fullBufferCount = slice.Length / fullBuffer.Length;
					int	sliceI = 0;
					for (int i = -1; i < fullBufferCount; i += 1) {
						int	len = slice.Length - sliceI < fullBuffer.Length - writeHead
							? slice.Length - sliceI : fullBuffer.Length - writeHead;
						for (; sliceI < len; sliceI += 1, writeHead += 1)
							fullBuffer[writeHead] = slice[sliceI];
						SendMicroInput();
						if (writeHead == fullBuffer.Length && writeHead - sendHead < samplesPerSegment)
							ShiftRemainder();
					}
				} else
					writeHead = 0;
			}
		}
*/

		private void ShiftRemainder() {
			int	newHead = 0;
			for (; sendHead < writeHead; sendHead += 1, newHead += 1)
				fullBuffer[newHead] = fullBuffer[sendHead];
			writeHead = newHead;
		}
/*
		private void	SendMicroInput() {
			int	sends = (writeHead - sendHead) / samplesPerSegment + 1;
			for (int i = 1; i < sends; i += 1) {
				Voogle.proto.VoiceQuery	query = new () {
						Count = matchesCount,
						Freq = sampleRate
					};
				int	samples = sendHead + i * samplesPerSegment;
				query.Data.AddRange(fullBuffer.GetSubArray(0, samples));
				foreach (KeyValuePair<GroupSpecification, bool> gs in voogleGroups) {
					if (gs.Value) {
						query.Specifications.Add(new Voogle.proto.GroupSpecification() {
								Group = gs.Key.group,
								Description = gs.Key.description
							});
					}
				}
				CountingMessageBroker.Publish(VoiceQuery.Create(query,
					(float)samples / fullBuffer.Length));
			}
			sendHead = writeHead / samplesPerSegment * samplesPerSegment;
		}
*/

		private void	AnalizeVoice() {
			if (CountingMessageBroker.SubscribersCount(typeof(SpectralFluxInfo)) > 0) {
				if (IsVoiceActive) {
					fluxAnalyzer.AnalyzeSpectrum(analyzer.spectrumSpan, 0);
					SpectralFluxInfo	info = LastAnalyzedFluxInfo;
					if (info != null && info.isPeak)
						CountingMessageBroker.Publish(info);
				} else
					fluxAnalyzer.Reset();
			}
		}

		private async UniTaskVoid	SaveWav(string path, float[] data, uint freq) {
			await UniTask.SwitchToThreadPool();
			SavWav.Save(path, data, 1, freq);
		}

		private void	DetectVoice() {
			if (audioInput.normalizedLevel > normActiveLevel) {
				if (IsVoiceActive == false) {
					IsVoiceActive = true;
					Debug.Log("Voice Active");
				}
				currentInactivitySamplesCount = 0;
			} else {
				if (IsVoiceActive) {
					currentInactivitySamplesCount += (uint)slice.Length;
					if (currentInactivitySamplesCount > inactivitySamplesCount) {
						IsVoiceActive = false;
						Debug.Log("Voice silenced");
					}
				}
			}
		}

		private void	OnDestroy() {
			fullBuffer.Dispose();
		}
/*
		private void	OnVoiceQueryReceived(VoiceQuery voiceQuery) {
			Debug.LogFormat("{0}: {1} samples received", voiceQuery.normalizedDuration,
				voiceQuery.query.Data.Count);
			//if (saveSegments)
			//	SaveWav(Path.Join(savedSegmentsPath, new DateTimeOffset(DateTime.UtcNow)
			//				.ToUnixTimeMilliseconds().ToString()),
			//			voiceQuery.query.Data.ToArray(), (uint)voiceQuery.query.Freq).Forget();
		}
*/
		private void	OnBeat(SpectralFluxInfo info) {
			Debug.LogFormat("Beat! threshold: {0}; flux: {1}", info.threshold, info.spectralFlux);
		}
	}
}
