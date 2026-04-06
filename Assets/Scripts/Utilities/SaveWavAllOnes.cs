using System.IO;
using System.Linq;
using UnityEngine;

namespace Aniki.Utilites {
	public class SaveWavAllOnes : MonoBehaviour {
		[SerializeField]
		private uint	multiplier;

		void Start() {
			AudioSettings.GetDSPBufferSize(out int len, out int _);
			AudioClip	ones = AudioClip.Create("Ones", len * (int)multiplier, 1, AudioSettings.outputSampleRate, false, OnAudioRead);
			SavWav.Save(Path.Join(Application.streamingAssetsPath, "ones.wav"), ones, false);
		}

		void	OnAudioRead(float[] data) {
			for (int i = 0; i < data.Length; i += 1)
				data[i] = 1f;
		}
	}
}
