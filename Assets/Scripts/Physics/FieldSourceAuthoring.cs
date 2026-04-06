using Unity.Entities;
using UnityEngine;

namespace Aniki.Physics {
	public class FieldSourceAuthoring : MonoBehaviour {
		public byte note = 69;
		public float volume = 1f;
	}

	public class FieldSourceAuthoringBaker : Baker<FieldSourceAuthoring> {
		public override void Bake(FieldSourceAuthoring authoring) {
			Entity	entity = GetEntity(TransformUsageFlags.Renderable);
			AddComponent(entity, new FieldSource {
				note = authoring.note,
				volume = authoring.volume
			});
		}
	}

	public struct FieldSource : IComponentData {
		public byte		note;
		public float	volume;
	}
}