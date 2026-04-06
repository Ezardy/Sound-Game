using UnityEngine;
using UnityEditor;
using System.IO;
using System.Collections.Generic;
using AudioSynthesis.Midi;

namespace Aniki.Midi {
	[CustomEditor(typeof(MidiFiles))]
	public class MidiFilesEditor : Editor {
		MidiFiles	files;

		readonly Dictionary<MidiFile, bool>	foldouts = new();
		Vector2								scrollPosition = Vector2.zero;
		string								previousSearchDirectory = string.Empty;

		private void	OnEnable() {
			files = (MidiFiles)target;
		}

		public override void	OnInspectorGUI() {
			List<MidiFile>	midis = files.Files;

			if (midis.Count > 0) {
				EditorGUILayout.BeginHorizontal();
				scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);
				EditorGUILayout.BeginHorizontal();
				EditorGUILayout.Space(10);
				EditorGUILayout.BeginVertical();
				for (int i = 0; i < midis.Count; i += 1) {
					bool	foldout = foldouts.ContainsKey(midis[i]) && foldouts[midis[i]];
					foldouts[midis[i]] = EditorGUILayout.BeginFoldoutHeaderGroup(foldout, string.Format("{0}. {1}", i, Path.GetFileName(files.filePaths[i])));
					if (foldouts[midis[i]]) {
						GUILayout.BeginHorizontal();
						GUILayout.FlexibleSpace();
						if (GUILayout.Button("Delete")) {
							foldouts.Remove(midis[i]);
							files.RemoveAt(i);
							EditorUtility.SetDirty(files);
						}
						GUILayout.EndHorizontal();
					}
					EditorGUILayout.EndFoldoutHeaderGroup();
				}
				EditorGUILayout.EndVertical();
				GUILayout.FlexibleSpace();
				EditorGUILayout.EndHorizontal();
				EditorGUILayout.EndScrollView();
				EditorGUILayout.EndHorizontal();
			} else
				GUILayout.Label("The Midi File List is empty");
			GUILayout.Space(15);
			EditorGUILayout.BeginHorizontal();
			if (GUILayout.Button("Add Midi File")) {
				string	absPath = EditorUtility.OpenFilePanel("Open Midi File", previousSearchDirectory, "mid");
				if (!string.IsNullOrEmpty(absPath)) {
					previousSearchDirectory = Path.GetDirectoryName(absPath);
					if (absPath.Contains(Application.streamingAssetsPath)) {
						files.Add(absPath);
						EditorUtility.SetDirty(files);
					} else
						EditorUtility.DisplayDialog("Adding Midi File", "Midi file must be placed inside Streaming assets folder", "OK");
				}
				GUIUtility.ExitGUI();
			}
			EditorGUILayout.EndHorizontal();
		}
	}
}
