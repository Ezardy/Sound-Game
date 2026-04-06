using Unity.Entities;
using UnityEngine;

namespace Aniki.Motion.Authorings
{
	public class PlayerAuthoring : MonoBehaviour { }

	public class PlayerAuthoringBaker : Baker<PlayerAuthoring>
	{
		public override void Bake(PlayerAuthoring authoring)
		{
			Entity	entity = GetEntity(TransformUsageFlags.Renderable);
			AddComponent(entity, new Player());
		}
	}

	public struct Player : IComponentData {}
}