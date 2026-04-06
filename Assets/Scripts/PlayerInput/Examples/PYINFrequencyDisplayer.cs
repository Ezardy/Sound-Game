using TMPro;
using UnityEngine;

namespace Aniki.PlayerInput {
	public class PYINFrequencyDisplayer : MonoBehaviour {
		[SerializeField]
		PYinPitchDetector	pitchDetector;
		[SerializeField]
		TMP_Text			display;

		private void	Update() {
			display.text = pitchDetector.Frequency.ToString();
		}
	}
}
