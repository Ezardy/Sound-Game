using System.Collections.Generic;
using AudioSynthesis.Midi;
using UnityEngine;

namespace Aniki.Midi {
	[CreateAssetMenu(fileName = "Midi File List", menuName = "Scriptable Objects/Midi File List")]
	public class MidiFiles : ScriptableObject {
		public List<string>	filePaths = new();

		private readonly List<MidiFile>	files = new();
		public List<MidiFile>			Files {
			get {
				UpdateMidiFiles();
				return files;
			}
		}

		public void	Add(string path) {
			files.Add(new(new TemporaryResource() {path = path}));
			filePaths.Add(path);
		}

		public void	RemoveAt(int i) {
			filePaths.RemoveAt(i);
			files.RemoveAt(i);
		}

		public void	UpdateMidiFiles() {
			if (files.Count != filePaths.Count) {
				files.Clear();
				foreach (string path in filePaths)
					files.Add(new(new TemporaryResource() {path = path}));
			}
		}
	}
}
