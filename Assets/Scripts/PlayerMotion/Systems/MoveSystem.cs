using Unity.Entities;
using Unity.Burst;
using Latios.Transforms;
using Aniki.Motion.Authorings;
using Aniki.Physics;

namespace Aniki.Motion.Systems
{
	//[UpdateBefore(typeof(Latios.Anna.Systems.IntegrateRigidBodiesSystem))]
	public partial struct MoveSystem : ISystem
	{
		private Entity entity;

		public void OnStart(ref SystemState state)
		{
			var query = SystemAPI.QueryBuilder().WithAll<PlayerAuthoring>().Build();
			entity = query.GetSingletonEntity();
		}

		[BurstCompile]
		public void OnUpdate(ref SystemState state)
		{
			foreach(var (transform, entity) in
				 SystemAPI.Query<RefRO<LocalTransform>>()
					 .WithAll<FieldSource>()
					 .WithEntityAccess())
			{

			}
		}
	}
}

