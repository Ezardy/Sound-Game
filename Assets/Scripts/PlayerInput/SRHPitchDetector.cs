using Lasp;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

namespace Aniki.PlayerInput {
	[RequireComponent(typeof(SpectrumAnalyzer))]
	public class SRHPitchDetector : MonoBehaviour, IPitchDetector {
		[Tooltip("Lowest frequency that can estimate [Hz]")]
		[Range(20, 150)]
		public int frequencyMin = 40;
		[Tooltip("Highest frequency that can estimate [Hz]")]
		[Range(300, 10000)]
		public int frequencyMax = 600;
		[Range(50, 1000)]
		public int	outputResolution = 200;
		[Tooltip("Number of overtones to use for estimation")]
		[Range(1, 8)]
		public int harmonicsToUse = 5;
		[Tooltip("Frequency bandwidth of spectral smoothing filter [Hz]\nWider bandwidth smoothes the estimation, however the accuracy decreases.")]
		public float smoothingWidth = 500;
		[Tooltip("Threshold to judge silence or not\nLarger the value, stricter the judgment.")]
		public float thresholdSRH = 7;

		private SpectrumAnalyzer		spectrumAnalyzer;
		private JobHandle				pitchDetectorHandle;
		private NativeReference<float>	frequency;
		private NativeArray<float>		spectrum;
		private NativeArray<float>		specCum;
		private NativeArray<float>		specRes;

		public float	Frequency {get; private set;}

		private void	Start() {
			spectrumAnalyzer = GetComponent<SpectrumAnalyzer>();
			frequency = new(0.0f, Allocator.Persistent);
			spectrum = new(spectrumAnalyzer.resolution, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
			specCum = new(spectrumAnalyzer.resolution, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
			specRes = new(spectrumAnalyzer.resolution, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
			InvokeRepeating(nameof(Estimate), 0.1f, 0.1f);
		}

		private void	Estimate() {
			pitchDetectorHandle.Complete();
			Frequency = frequency.Value;
			spectrumAnalyzer.spectrumArray.CopyTo(spectrum);
			pitchDetectorHandle = new Job() {
				frequency = frequency,
				specRaw = spectrum,
				specCum = specCum,
				specRes = specRes,
				thresholdSRH = thresholdSRH,
				frequencyMin = frequencyMin,
				frequencyMax = frequencyMax,
				smoothingWidth = smoothingWidth,
				harmonicsToUse = harmonicsToUse,
				outputResolution = outputResolution,
				nyquistFreq = AudioSettings.outputSampleRate / 2
			}.Schedule();
		}

		private void	OnDestroy() {
			pitchDetectorHandle.Complete();
			frequency.Dispose();
			spectrum.Dispose();
			specCum.Dispose();
			specRes.Dispose();
		}

		[BurstCompile]
		private partial struct Job : IJob {
			public NativeReference<float>			frequency;
			public NativeArray<float>				specRaw;
			public NativeArray<float>				specCum;
			public NativeArray<float>				specRes;
			public float							thresholdSRH;
			public int								frequencyMin;
			public int								frequencyMax;
			public float							smoothingWidth;
			public int								harmonicsToUse;
			public int								outputResolution;
			public float							nyquistFreq;

			public void	Execute() {
				specCum[0] = 0;
				for (int i = 1; i < specRaw.Length; i += 1)
					specCum[i] = specCum[i - 1] + specRaw[i];

				int halfRange = (int)math.round(smoothingWidth / 2 / nyquistFreq * specCum.Length);
				for (int i = 0; i < specCum.Length; i += 1) {
					int		indexUpper = math.min(i + halfRange, specCum.Length - 1);
					int		indexLower = math.max(i - halfRange + 1, 0);
					float	upper = specCum[indexUpper];
					float	lower = specCum[indexLower];
					float	smoothed = (upper - lower) / (indexUpper - indexLower);

					specRes[i] = specRaw[i] - smoothed;
				}

				float	bestSRH = 0;

				for (int i = 0; i < outputResolution; i += 1) {
					float	currentFreq = (float)i / (outputResolution - 1) * (frequencyMax - frequencyMin) + frequencyMin;

					float	currentSRH = GetSpectrumAmplitude(specRes, currentFreq, nyquistFreq);
					for (int h = 2; h <= harmonicsToUse; h += 1) {
						currentSRH += GetSpectrumAmplitude(specRes, currentFreq * h, nyquistFreq);
						currentSRH -= GetSpectrumAmplitude(specRes, currentFreq * (h - 0.5f), nyquistFreq);
					}

					if (currentSRH > bestSRH) {
						frequency.Value = currentFreq;
						bestSRH = currentSRH;
					}
				}

				if (bestSRH < thresholdSRH)
					frequency.Value = 0;
			}

			readonly float	GetSpectrumAmplitude(NativeArray<float> spec, float frequency, float nyquistFreq) {
				var position = frequency / nyquistFreq * spec.Length;
				var index0 = (int)position;
				var index1 = index0 + 1;
				var delta = position - index0;
				return (1 - delta) * spec[index0] + delta * spec[index1];
			}
		}
	}
}
