using System.Runtime.InteropServices;
using Lasp;
using MyBox;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using UnityEngine;

namespace Aniki.PlayerInput {
	[RequireComponent(typeof(AudioLevelTracker))]
	public class PYinPitchDetector : MonoBehaviour, IPitchDetector {
		[SerializeField, DefinedValues(512, 1024, 2048), InitializationField]
		private int		blockSize = 1024;
		[SerializeField, DefinedValues(128, 256, 512, 1024, 2048), InitializationField]
		private int		stepSize = 512;
		[SerializeField, Range(0f, 1f), InitializationField]
		private float	cutOff = 0.99f;
		[SerializeField, Range(40f, 80f)]
		private float	minFrequency = 40f;
		[SerializeField, Range(600f, 10000f)]
		private float	maxFrequency = 10000f;

		[StructLayout(LayoutKind.Sequential)]
		private unsafe struct PyincPitchRange {
			public float	*begin;
			public float	*end;
		}

		[DllImport("LibPyin")]
		static extern void	pyinc_init(int sample_rate, int block_size, int step_size);

		[DllImport("LibPyin")]
		static extern unsafe PyincPitchRange	pyinc_feed(float *data, int size);

		[DllImport("LibPyin")]
		static extern void	pyinc_clear();

		[DllImport("LibPyin")]
		static extern PyincPitchRange	pyinc_get_pitches();

		[DllImport("LibPyin")]
		static extern void	pyinc_set_cut_off(float cut_off);

		public float	Frequency {get; private set;} = 0f;
		public float	Volume {get; private set;} = -60f;

		private AudioLevelTracker	levelTracker;
		private int					pitchCount = 0;

		private void	Start() {
			levelTracker = GetComponent<AudioLevelTracker>();
			pyinc_init(AudioSettings.outputSampleRate, blockSize, stepSize);
			pyinc_set_cut_off(cutOff);
		}

		private void	Update() {
			Estimate();
		}

		private unsafe void	Estimate() {
			if (levelTracker.normalizedLevel > 0.01f) {
				NativeArray<float> samples = new(levelTracker.audioDataSlice.Length, Allocator.Temp, NativeArrayOptions.UninitializedMemory);
				samples.Slice().CopyFrom(levelTracker.audioDataSlice);
				PyincPitchRange result = pyinc_feed((float*)samples.GetUnsafeReadOnlyPtr(), samples.Length);
				PyincPitchRange allPitches = pyinc_get_pitches();
				if (result.begin != result.end && *result.begin > minFrequency && *result.begin < maxFrequency) {
					Frequency = *result.begin;
					Volume = levelTracker.inputLevel;
				}
				pitchCount += (int)(result.end - result.begin);
				if (pitchCount > 50) {
					pyinc_clear();
					pitchCount = 0;
				}
			} else {
				Frequency = 0;
				Volume = -60f;
			}
		}

		private void	OnDestroy() {
			pyinc_clear();
		}
	}
}
