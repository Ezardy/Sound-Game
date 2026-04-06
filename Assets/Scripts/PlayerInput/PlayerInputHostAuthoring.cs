using Latios;
using Unity.Entities;
using UnityEngine;

namespace Aniki.PlayerInput {
	[DisallowMultipleComponent]
	[RequireComponent(typeof(PYinPitchDetector))]
	public class PlayerInputHostAuthoring : MonoBehaviour {
		private void	Start() {
			((LatiosWorld)World.DefaultGameObjectInjectionWorld)
				.worldBlackboardEntity
				.AddComponentData(new PlayerInputHost {
					pitchDetector = GetComponent<PYinPitchDetector>()
				});
		}
	}

	public struct PlayerInputHost : IComponentData {
		public UnityObjectRef<PYinPitchDetector>	pitchDetector;
	}
}