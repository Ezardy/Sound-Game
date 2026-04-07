using System.Collections.Generic;
using AudioSynthesis.Bank;
using UnityEngine;

namespace Aniki.Midi {
	[CreateAssetMenu(fileName = "Bank List", menuName = "Scriptable Objects/Bank List")]
	public class BankList : ScriptableObject {
		public List<string>	bankPaths = new();

		private readonly List<PatchBank>	banks = new();
		public List<PatchBank>				Banks {
			get {
				UpdateBanks();
				return banks;
			}
		}

		public void	Add(string path) {
			banks.Add(new(new TemporaryResource() {path = path}));
			bankPaths.Add(path);
		}

		public void	RemoveAt(int i) {
			bankPaths.RemoveAt(i);
			banks.RemoveAt(i);
		}

		public void	UpdateBanks() {
			if (banks.Count != bankPaths.Count) {
				banks.Clear();
				foreach (string path in bankPaths)
					banks.Add(new(new TemporaryResource() {path = path}));
			}
		}
	}
}
