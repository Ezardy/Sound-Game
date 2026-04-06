using Unity.Entities;
using UnityEngine;

namespace Aniki.XSynth {
	[DisallowMultipleComponent]
	public class XSynthSettingsAuthoring : MonoBehaviour {
		[Tooltip("Minimum channel count that will be allocated per synthesizer")]
		public byte	minChannelCount = 4;
		[Tooltip("DSP frames count per buffer")]
		public byte	framesPerBuffer = 10;
		[Tooltip("Synthesize no more than framesPerSynthesis frames per xsynth update")]
		public byte	framesPerSynthesis = 4;
		[Tooltip("is size of buffer pool")]
		public byte	bufferPoolSize = 20;
	}

	public class XSynthSettingsAuthoringBaker : Baker<XSynthSettingsAuthoring> {
		public override void Bake(XSynthSettingsAuthoring authoring) {
			Entity	entity = GetEntity(TransformUsageFlags.None);
			AddComponent(entity, new XSynthSettings() {
				minChannelCount = authoring.minChannelCount,
				framesPerBuffer = authoring.framesPerBuffer,
				framesPerSynthesis = authoring.framesPerSynthesis,
				bufferPoolSize = authoring.bufferPoolSize
			});
		}
	}
}