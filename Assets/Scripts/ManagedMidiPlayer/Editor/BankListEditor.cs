using UnityEngine;
using AudioSynthesis.Bank.Patches;
using System.IO;
using UnityEditor;
using System.Collections.Generic;
using AudioSynthesis.Bank;

namespace Aniki.Midi {
	[CustomEditor(typeof(BankList))]
	public class BankListEditor : Editor {
		BankList																banksList;
		readonly Dictionary<PatchBank, bool>									rootFoldouts = new();
		readonly Dictionary<PatchBank, Dictionary<int, bool>>					foldouts = new();
		Vector2																	scrollPosition = Vector2.zero;
		string																	lastDirectory = string.Empty;

		private void	OnEnable() {
			banksList = (BankList)target;
		}

		public override void OnInspectorGUI() {
			banksList.UpdateBanks();

			if (banksList.bankPaths.Count > 0) {
				List<PatchBank>	banks = banksList.Banks;
				EditorGUILayout.BeginHorizontal();
				scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);
				EditorGUILayout.BeginHorizontal();
				EditorGUILayout.Space(10);
				EditorGUILayout.BeginVertical();
				for (int i = 0; i < banksList.bankPaths.Count; i += 1) {
					PatchBank	patchBank = banks[i];
					bool	rootFoldout = rootFoldouts.ContainsKey(patchBank) && rootFoldouts[patchBank];
					rootFoldouts[patchBank] = EditorGUILayout.BeginFoldoutHeaderGroup(rootFoldout, string.Format("{0}. {1}", i, patchBank.Name));
					if (rootFoldouts[patchBank]) {
						GUILayout.BeginHorizontal();
						GUILayout.Space(10);
						GUILayout.BeginVertical();
						EditorGUILayout.LabelField(patchBank.Comments);
						GUILayout.Space(20);
						foreach (KeyValuePair<int, Patch[]> bank in patchBank.Bank) {
							bool	foldout = foldouts.ContainsKey(patchBank) && foldouts[patchBank].ContainsKey(bank.Key) && foldouts[patchBank][bank.Key];
							if (!foldouts.ContainsKey(patchBank))
								foldouts[patchBank] = new Dictionary<int, bool>();
							foldouts[patchBank][bank.Key] = EditorGUILayout.Foldout(foldout, string.Format("{0}", bank.Key), true);
							if (foldouts[patchBank][bank.Key]) {
								GUILayout.BeginHorizontal();
								GUILayout.Space(10);
								Patch[]	patches = bank.Value;
								GUILayout.BeginVertical();
								for (int j = 0; j < patches.Length; j += 1) {
									EditorGUILayout.LabelField(string.Format("{0}. {1}", j, patches[j].Name));
								}
								GUILayout.EndVertical();
								GUILayout.EndHorizontal();
							}
							EditorGUILayout.EndFoldoutHeaderGroup();
						}
						GUILayout.EndVertical();
						GUILayout.EndHorizontal();
						GUILayout.BeginHorizontal();

						GUILayout.FlexibleSpace();
						if (GUILayout.Button("Delete Bank"))
							DeleteBank(i);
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
				GUILayout.Label("The bank list is Empty.");

			EditorGUILayout.Space(10);

			EditorGUILayout.BeginHorizontal();

			if (GUILayout.Button("Add Bank")) {
				AddBank();
			}

			EditorGUILayout.EndHorizontal();
		}

		void	AddBank() {
			string	absPath = EditorUtility.OpenFilePanel("Select Sound Bank", lastDirectory, "bank,sf2");
			if (!string.IsNullOrEmpty(absPath)) {
				lastDirectory = Path.GetDirectoryName(absPath);
				if (absPath.Contains(Application.streamingAssetsPath)) {
					banksList.Add(absPath);
					EditorUtility.SetDirty(banksList);
				} else
					EditorUtility.DisplayDialog("Adding Bank List", "A bank list file must be inside StreamingAssets folder", "OK");
			}
			GUIUtility.ExitGUI();
		}

		void	DeleteBank(int index) {
			List<PatchBank>	banks = banksList.Banks;
			rootFoldouts.Remove(banks[index]);
			foldouts.Remove(banks[index]);
			banksList.RemoveAt(index);
			EditorUtility.SetDirty(banksList);
		}
	}
}
