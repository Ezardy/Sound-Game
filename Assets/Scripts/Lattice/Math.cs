using Lattice.Base;
using Lattice.StandardLibrary;
using Unity.Entities;
using Unity.Mathematics;

namespace Aniki.Lattice {
	[LatticeNodes("Aniki.Lattice/Math")]
	public static class Math {
		#region Trigonometry
		public static float	Asin(float x) {
			return math.asin(x);
		}

		public static float	Acos(float x) {
			return math.acos(x);
		}

		public static float	Atan2(float y, float x) {
			return math.atan2(y, x);
		}

		public static float	Atan(float x) {
			return math.atan(x);
		}
		#endregion
		#region ArithmeticOperations
		public static float	Sum([Prop] float x = 0f, [Prop] float y = 0f) {
			return x + y;
		}

		public static float	Difference([Prop] float x = 0f, [Prop] float y = 0f) {
			return x - y;
		}

		public static float	Multiplication([Prop] float x = 0f, [Prop] float y = 0f) {
			return x * y;
		}

		public static float	Division([Prop] float x = 0f, [Prop] float y = 1f) {
			return x / y;
		}

		public static float	Minus(float x) {
			return -x;
		}
		#endregion

		#region VectorOperations
		public static float3	Float3Difference(float3 v1, float3 v2) {
			return v1 - v2;
		}

		public static float3	Float3Sum(float3 v1, float3 v2) {
			return v1 + v2;
		}

		public static float3	ScalarMultiplication([Prop] float coeff, float3 v) {
			return coeff * v;
		}

		public static float3	Float3Lerp(float3 from, float3 to, float s) {
			return math.lerp(from, to, s);
		}

		public static float	Float3Dot(float3 a, float3 b) {
			return math.dot(a, b);
		}

		public static float3	Float3Cross(float3 a, float3 b) {
			return math.cross(a, b);
		}

		public static float	Float3Magnitude(float3 v) {
			return math.length(v);
		}

		public static float3	Float3Division(float3 v, float d) {
			return v / d;
		}

		public static float3	Float3Minus(float3 v) {
			return -v;
		}
		#endregion

		#region Conversions
		public static float3	MakeFloat3([Prop] float x = 0f, [Prop] float y = 0f, [Prop] float z = 0f) {
			return new float3(x, y, z);
		}

		public static float3	NormalizeFloat3(float3 v) {
			return math.normalize(v);
		}
		#endregion

		#region Quaternions
		public static quaternion	AxisAngle(float3 axis, float angle) {
			return quaternion.AxisAngle(axis, angle);
		}

		public static quaternion	Euler(float3 rot, [Prop] math.RotationOrder order) {
			return quaternion.Euler(rot, order);
		}

		public static quaternion	LookRotation(float3 forward, float3 up) {
			return quaternion.LookRotation(forward, up);
		}

		public static quaternion	RotateX(float angle) {
			return quaternion.RotateX(angle);
		}

		public static quaternion	RotateY(float angle) {
			return quaternion.RotateY(angle);
		}

		public static quaternion	RotateZ(float angle) {
			return quaternion.RotateZ(angle);
		}

		public static quaternion	QuaternionMultiplication(quaternion a, quaternion b) {
			return math.mul(a, b);
		}

		public static quaternion	QSLerp(quaternion from, quaternion to, float s) {
			return math.slerp(from, to, s);
		}
		#endregion
		public static float	Absf(float x) {
			return math.abs(x);
		}

		public static float	Clamp(float x, [Prop] float min, [Prop] float max) {
			return math.clamp(x, min, max);
		}

		public static float	Lerp(float from, float to, float s) {
			return math.lerp(from, to, s);
		}

		public static float	Integral(this ref float s, float f, EntityManager em, Entity entity) {
			s += f * em.World.Time.DeltaTime;
			return s;
		}
	}
}
