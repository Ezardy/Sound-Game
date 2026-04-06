using Latios.Myri;
using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

namespace Aniki.XSynth {
	[DisallowMultipleComponent]
	public class XSynthPlayerAuthoring : MonoBehaviour {
		public byte							soundfont;
		public List<XsynthMessageAuthoring>	messages;
		public bool							loop;
		public float						fadeTime;
		public bool							playOnAwake;
		public bool							destroyOnEnd;

		[Tooltip("The raw volume applied to the audio source, before spatial falloff is applied")]
		public float volume = 1f;
		[Tooltip("When the listener is within this distance to the source, no falloff attenuation is applied")]
		public float innerRange = 5f;
		[Tooltip("When the listener is outside this distance to the source, no audio is heard")]
		public float outerRange = 25f;
		[Tooltip("A distance from the outerRange is which the falloff attenuation is dampened towards 0 where it otherwise wouldn't")]
		public float rangeFadeMargin = 1f;
	}

	[Serializable]
	public class XsynthMessageAuthoring {
		public enum AudioEvent : byte {
			NOTEON,
			NOTEOFF,
			ALLNOTESOFF,
			ALLNOTESKILLED,
			RESETCONTROL,
			CONTROL,
			PROGRAMCHANGE,
			PITCH,
			FINETUNE,
			COARSETUNE
		}

		[Range(0.0f, 60f)]
		public float		delta;
		public byte			channel;
		public AudioEvent	command;
		[Range(0, 127)]
		public byte			data1;
		[Range(0, 127)]
		public byte			data2;
	}

	public class XSynthAuthoringBaker : Baker<XSynthPlayerAuthoring> {
		public override void Bake(XSynthPlayerAuthoring authoring) {
			if (authoring.messages.Count > 1) {
				Entity	entity = GetEntity(TransformUsageFlags.Renderable);
				AddComponent(entity, new XSynthPlayer {
					key = new() {
						hash = 0,
						paused = false,
						currentMessage = -1,
						rtCurrentMessage = -1,
						looped = authoring.loop,
						samplesSinceLastMessage = 0,
						rtSamplesSinceLastMessage = 0,
						soundfont = authoring.soundfont,
					},
					channelCount = (byte)(authoring.messages.Max(message => message.channel) + 1),
					state = authoring.playOnAwake ? (byte)XSynthPlayerState.PLAYING : (byte)XSynthPlayerState.STOPPED,
				});
				AddComponent(entity, new AudioSourceVolume {volume = authoring.volume});
				AddComponent(entity, new AudioSourceDistanceFalloff {
					innerRange = (half)authoring.innerRange,
					outerRange = (half)authoring.outerRange,
					rangeFadeMargin = (half)authoring.rangeFadeMargin
				});
				if (authoring.destroyOnEnd)
					AddComponent(entity, new AudioSourceDestroyOneShotWhenFinished());
				AddComponent(entity, new AudioSourceClip {
					Looping = true,
					OffsetIsBasedOnSpawn = false
				});
				DynamicBuffer<XSynthMessage>	messageBuffer = AddBuffer<XSynthMessage>(entity);
				foreach (XsynthMessageAuthoring auth in authoring.messages)
					messageBuffer.Add(new() {
						delta = (int)(UnityEngine.AudioSettings.outputSampleRate * auth.delta),
						channel = auth.channel,
						command = (byte)auth.command,
						data1 = auth.data1,
						data2 = auth.data2
					});
				if (!authoring.loop)
					messageBuffer.Add(new() {
						delta = (int)(UnityEngine.AudioSettings.outputSampleRate * authoring.fadeTime),
						channel = byte.MaxValue,
						command = (byte)XSynth.XSYNTH_AUDIO_EVENT_ALLNOTESKILLED,
						data1 = 0,
						data2 = 0
					});
			}
		}
	}
}