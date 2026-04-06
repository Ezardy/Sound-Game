using TMPro;
using UnityEngine;

namespace Aniki.PlayerInput {
	public class SRHFrequencyDisplayer : MonoBehaviour {
		[SerializeField]
		private SRHPitchDetector	pitchDetector;
		[SerializeField]
		private TMP_Text			display;

		private void Update() {
			display.text = pitchDetector.Frequency.ToString();
		}
	}
}
