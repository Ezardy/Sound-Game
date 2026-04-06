using Lattice.StandardLibrary;
using Lattice.Base;
using Unity.Mathematics;

namespace Aniki.Lattice {
	[LatticeNodes]
	public static class Debug {
		public static void	DrawLine(float3 start, float3 end, [Prop] UnityEngine.Color color) {
			UnityEngine.Debug.DrawLine(start, end, color, 0);
		}

		public static void	DrawRay(float3 start, float3 direction, [Prop] UnityEngine.Color color, [Prop] float scale = 1f) {
			UnityEngine.Debug.DrawRay(start, direction * scale, color, 0);
		}
	}
}
