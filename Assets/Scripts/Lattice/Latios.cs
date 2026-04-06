using Lattice.StandardLibrary;
using Latios.Psyshock;
using Unity.Mathematics;
using Latios.Transforms;
using Unity.Entities;
using Latios.Anna;

namespace Aniki.Lattice {
	[LatticeNodes("Aniki.Lattice/Latios")]
	public static class Latios {
		#region Splitters
		public static (float3 linear, float3 angular)	SplitVelocity(UnitySim.Velocity velocity) {
			return (velocity.linear, velocity.angular);
		}

		public static (quaternion rotation, float3 position, float3 stretch, float scale, float3 forwardDirection, float3 rigidDirection, float3 upDirection)	SplitTransformQvvs(TransformQvvs transform) {
			return (transform.rotation, transform.position, transform.stretch, transform.scale, transform.forwardDirection, transform.rightDirection, transform.upDirection);
		}
		#endregion
		#region Makers
		public static UnitySim.Velocity	MakeVelocity(float3 linear = default, float3 angular = default) {
			return new UnitySim.Velocity{linear = linear, angular = angular};
		}
		#endregion
		#region DynamicBuffer
		public static void AddFieldImpulse(EntityManager em, Entity entity, float3 impulse) {
			em.GetBuffer<AddImpulse>(entity).Add(new (impulse));
		}

		public static void AddPointImpulse(EntityManager em, Entity entity, float3 worldPoint, float3 impulse) {
			em.GetBuffer<AddImpulse>(entity).Add(new (worldPoint, impulse));
		}

		public static void AddAngularImpulse(EntityManager em, Entity entity, float3 worldAxis, float impulse) {
			if (impulse != 0f && math.any(worldAxis > 0f) && math.all(math.isfinite(worldAxis)))
				em.GetBuffer<AddImpulse>(entity).Add(new (worldAxis, impulse));
		}
		#endregion
		#region Qvvs
		public static TransformQvvs	QvvsMultiplication(TransformQvvs a, TransformQvvs b) {
			return qvvs.mul(a, b);
		}

		public static TransformQvvs	QvvsInverseMultiplication(TransformQvvs a, TransformQvvs b) {
			return qvvs.inversemulqvvs(a, b);
		}

		public static TransformQvs	QvsInverseMultiplication(TransformQvvs a, TransformQvvs b) {
			return qvvs.inversemul(a, b);
		}

		public static float3	WorldAngularVelocity(Entity entity, EntityManager entityManager) {
			TransformQvvs	transform = entityManager.GetComponentData<WorldTransform>(entity).worldTransform;
			Collider		collider = entityManager.GetComponentData<Collider>(entity);
			RigidBody		rigidbody = entityManager.GetComponentData<RigidBody>(entity);
			UnitySim.ConvertToWorldMassInertia(in transform, UnitySim.LocalInertiaTensorFrom(in collider, transform.stretch), UnitySim.LocalCenterOfMassFrom(in collider), rigidbody.inverseMass, out _, out RigidTransform rigidTransform);
			return math.rotate(rigidTransform.rot, rigidbody.velocity.angular);
		}
		#endregion
	}
}
