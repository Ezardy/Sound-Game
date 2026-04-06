using Latios.Authoring;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

namespace Aniki.PlayerInput {
	[DisallowMultipleComponent]
	public class PlayerInputAuthoring : MonoBehaviour {
	}

	public class PlayerInputAuthoringBaker : Baker<PlayerInputAuthoring> {
		public override void Bake(PlayerInputAuthoring authoring) {
			AddComponent(GetEntity(TransformUsageFlags.None),
				new PlayerInput {freq = 0f, volume = 0f});
		}
	}

	public struct PlayerInput : IComponentData {
		public float	freq;
		public float	volume;
	}
}