using System.Collections.Generic;
using UnityEngine;

namespace Aniki.Midi.Examples {

	[RequireComponent(typeof(MidiPlayer), typeof(Renderer))]
	public class VoiceReativeTransform : MonoBehaviour {
		[SerializeField]
		private float	floor = 0.0f;
		[SerializeField]
		private float	ceil = 15.0f;
		[SerializeField, Range(1.0f, 5.0f)]
		private float	scaleCeil = 2.0f;

		private MidiPlayer	player;
		private Renderer	rend;

		private Color		defaultColor;
		private Vector3		defaultScale;

		private float	scaleVelocity = 0.0f;
		private float	positionVelocity = 0.0f;
		private float	currentScaleMultiplier = 1.0f;

		private void	Start() {
			player = GetComponent<MidiPlayer>();
			rend = GetComponent<Renderer>();
			defaultScale = transform.localScale;
			defaultColor = rend.material.color;
		}

		private void	Update() {
			IReadOnlyCollection<MidiPlayer.Voice>	voices = player.PlayingVoices;
			if (!player.IsPlaying || voices.Count == 0) {
					rend.material.color = defaultColor;
					transform.localScale = defaultScale;
					Vector3 pos = transform.position;
					pos.y = floor;
					transform.position = pos;
			} else {
				float	instrumentMean = 0;
				float	noteMean = 0;
				float	volumeMean = 0;
				foreach (MidiPlayer.Voice voice in voices) {
					instrumentMean += (float)voice.instrument / voices.Count;
					noteMean += (float)voice.note / voices.Count;
					volumeMean += (float)(voice.coarseVolume * 128 + voice.fineVolume) / voices.Count;
				}
				rend.material.color = Color.HSVToRGB(Mathf.InverseLerp(0, 127, instrumentMean), 1, 1);
				Vector3	pos = transform.position;
				pos.y = Mathf.SmoothDamp(pos.y, Mathf.Lerp(floor, ceil, Mathf.InverseLerp(0, 127, noteMean)), ref positionVelocity, 0.3f);
				transform.position = pos;
				currentScaleMultiplier = Mathf.SmoothDamp(currentScaleMultiplier, Mathf.Lerp(1, scaleCeil, Mathf.InverseLerp(0, 128 * 128 - 1, volumeMean)), ref scaleVelocity, 0.3f);
				transform.localScale = defaultScale * currentScaleMultiplier;
			}
		}
	}
}
