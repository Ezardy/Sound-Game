using System;
using System.Collections.Generic;
using AudioSynthesis.Bank;
using AudioSynthesis.Midi;
using AudioSynthesis.Sequencer;
using AudioSynthesis.Synthesis;
using EasyButtons;
using UnityEngine;
using ObservableCollections;
using System.Linq;
using R3;

namespace Aniki.Midi {
	[RequireComponent(typeof(AudioSource))]
	public class MidiPlayer : MonoBehaviour {
		[Serializable]
		private class ReactiveIndex : ReactiveProperty<int>, ISerializationCallbackReceiver {
			[SerializeField]
			private int	index = 0;

			public void	OnBeforeSerialize() {
				index = CurrentValue;
			}

			public void	OnAfterDeserialize() {
				Value = index;
			}
		}

		[Serializable]
		private class ReactiveBool : ReactiveProperty<bool>, ISerializationCallbackReceiver {
			[SerializeField]
			private bool	isTruth = false;

			public void	OnBeforeSerialize() {
				isTruth = CurrentValue;
			}

			public void	OnAfterDeserialize() {
				Value = isTruth;
			}
		}
		
		[Serializable]
		private class ObservableSoundList : ObservableList<Sound>, ISerializationCallbackReceiver {
			[SerializeField]
			private List<Sound> list = new();
		
			public void	OnBeforeSerialize() {
				list = this.ToList();
			}
		
			public void	OnAfterDeserialize() {
				Clear();
				AddRange(list);
			}
		}

		[Serializable]
		internal struct Sound {
			[Range(0, Synthesizer.DefaultChannelCount - 1)]
			public byte		channel;
			[Range(0, 128)]
			public byte		bank;
			public Note[]	notes;
			[Range(0, 127)]
			public byte		instrument;
			[Range(0, 128 * 128 - 1)]
			public ushort	volume;
		}

		[Serializable]
		public struct Note {
			[Range(0, 127)]
			public byte	note;
			[Range(0, 127)]
			public byte	velocity;
		}

		public struct Voice {
			public byte	bank;
			public byte	instrument;
			public byte	note;
			public byte	coarseVolume;
			public byte	fineVolume;
		}

		[Header("Banks")]
		[SerializeField]
		private BankList	banksList;
		[SerializeField]
		private MidiFiles	midiFiles;

		[Space(20)]

		[Header("Sound")]
		[SerializeField]
		private bool				playOnAwake = true;
		[SerializeField]
		private ReactiveBool		isMidiTrack = new();
		[SerializeField]
		private ReactiveIndex		patchBankIndex;
		[SerializeField]
		private ReactiveIndex		midiIndex;
		[SerializeField, Tooltip("Use it in non-miditrack mode")]
		private ObservableSoundList	sounds = new();

		private AudioSource				source;
		private float[]					currentBuffer;
		private int						bufferHead;
		private int						currentPatchBankIndex = -1;
		private Synthesizer				synthesizer;
		private MidiFileSequencer		sequencer;
		private readonly List<Voice>	playingSounds = new(Synthesizer.DefaultPolyphony);

		public bool	IsPlaying {get => source.isPlaying;}
		public IReadOnlyCollection<Voice>	PlayingVoices {
			get {
				playingSounds.Clear();
				IReadOnlyCollection<VoiceParameters>	parameters = synthesizer.ActiveVoiceParameters;
				foreach (VoiceParameters parameter in parameters) {
					playingSounds.Add(new Voice {
						bank = parameter.synthParams.bankSelect,
						instrument = parameter.synthParams.program,
						note = (byte)parameter.note,
						coarseVolume = parameter.synthParams.volume.Coarse,
						fineVolume = parameter.synthParams.volume.Fine
					});
				}
				return playingSounds;
			}
		}
		
		[Button(Mode = ButtonMode.EnabledInPlayMode)]
		public void	Play() {
			sequencer.Play();
			source.Play();
		}

		[Button(Mode = ButtonMode.EnabledInPlayMode)]
		public void	Pause() {
			source.Stop();
		}

		[Button(Mode = ButtonMode.EnabledInPlayMode)]
		public void	Stop() {
			sequencer.Stop();
			source.Stop();
		}

		private void	PlaySound(in Sound sound) {
			ChangeBank(sound.channel, sound.bank);
			ChangeInstrument(sound.channel, sound.instrument);
			ChangeVolume(sound.channel, sound.volume);
			foreach (Note note in sound.notes)
				synthesizer.NoteOn(sound.channel, note.note, note.velocity);
		}

		public void	ChangeBank(byte channel, byte bank) {
			synthesizer.ProcessMidiMessage(channel, 0xB0, 0x00, bank);
		}

		public void	ChangePatchBank(int bank) {
			if (currentPatchBankIndex != bank) {
				List<PatchBank>	banks = banksList.Banks;
				if (bank < banks.Count) {
					currentPatchBankIndex = bank;
					synthesizer.LoadBank(banks[currentPatchBankIndex]);
				} else
					throw new IndexOutOfRangeException(string.Format("Given Bank List has no {0}'th bank", patchBankIndex));
			}
		}

		public void	ChangeInstrument(byte channel, byte instrument) {
			synthesizer.ProcessMidiMessage(channel, 0xC0, instrument, 0);
		}

		public void	ChangeVolume(byte channel, ushort volume) {
			if (volume >= 128 * 128) {
				synthesizer.ProcessMidiMessage(channel, 0xB0, 0x07, 127);
				synthesizer.ProcessMidiMessage(channel, 0xB0, 0x27, 127);
			} else {
				synthesizer.ProcessMidiMessage(channel, 0xB0, 0x07, volume / 128);
				synthesizer.ProcessMidiMessage(channel, 0xB0, 0x27, volume % 128);
			}
		}

		public void	StopNotes(byte channel, Span<byte> notes) {
			foreach (byte note in notes)
				synthesizer.NoteOff(channel, note);
		}

		public void	StopAllNotes(bool immediately) {
			synthesizer.NoteOffAll(immediately);
		}

		[SerializeField]
		private ReactiveBool	soundAutoUpdate = new();
		private IDisposable		autoUpdateSubscriptions = null;
		private IDisposable		soundAutoUpdateDisposable;

		[Button(Mode = ButtonMode.EnabledInPlayMode)]
		public void	UpdateSound() {
			ChangePatchBank(patchBankIndex.CurrentValue);
			if (isMidiTrack.CurrentValue) {
				StopAllNotes(true);
					List<MidiFile>	midis = midiFiles.Files;
					if (midiIndex.CurrentValue < midis.Count) {
						sequencer.Stop();
						sequencer.UnloadMidi();
						sequencer.LoadMidi(midis[midiIndex.CurrentValue]);
					} else
						throw new IndexOutOfRangeException(string.Format("Given MIDI File List has no {0}'th file", midiIndex));
				sequencer.Play();
			} else {
				sequencer.Stop();
				sequencer.UnloadMidi();
				StopAllNotes(false);
				foreach (Sound sound in sounds)
					PlaySound(in sound);
			}
		}

		private void Start() {
			soundAutoUpdateDisposable = soundAutoUpdate.Subscribe(x => {
				if (x)
					SubscribeToChanges();
				else {
					autoUpdateSubscriptions?.Dispose();
					autoUpdateSubscriptions = null;
				}
			});
			source = GetComponent<AudioSource>();
			synthesizer = new(AudioSettings.outputSampleRate, AudioSettings.speakerMode switch {
				AudioSpeakerMode.Mono => 1,
				AudioSpeakerMode.Quad => 4,
				AudioSpeakerMode.Surround => 5,
				AudioSpeakerMode.Mode5point1 => 6,
				AudioSpeakerMode.Mode7point1 => 8,
				_ => 2
			});
			sequencer = new(synthesizer);
			UpdateSound();
			if (playOnAwake)
				Play();
		}

		private void	OnAudioFilterRead(float[] data, int channels) {
			int count = 0;
			while (count < data.Length) {
				if (currentBuffer == null || bufferHead >= currentBuffer.Length) {
					sequencer.FillMidiEventQueue();
					synthesizer.GetNext();
					currentBuffer = synthesizer.WorkingBuffer;
					bufferHead = 0;
				}
				var length = Mathf.Min(currentBuffer.Length - bufferHead, data.Length - count);
				for (int i = 0; i < length; i += 1)
					data[i + count] *= currentBuffer[bufferHead + i];
				bufferHead += length;
				count += length;
			}
		}

		private void	OnDestroy() {
			soundAutoUpdateDisposable.Dispose();
			autoUpdateSubscriptions?.Dispose();
		}

		private void	SubscribeToChanges() {
			IDisposable	isMidiTrackDisposable = isMidiTrack.Skip(1).Subscribe(x => UpdateSound());
			IDisposable	patchBankDisposable = patchBankIndex.Skip(1).Subscribe(x => UpdateSound());
			IDisposable	midiDisposable = midiIndex.Skip(1).Subscribe(x => UpdateSound());
			IDisposable	soundsDisposable = sounds.ObserveChanged().Skip(1).Subscribe(x => UpdateSound());
			autoUpdateSubscriptions = Disposable.Combine(isMidiTrackDisposable, patchBankDisposable, midiDisposable, soundsDisposable);
		}
	}
}
