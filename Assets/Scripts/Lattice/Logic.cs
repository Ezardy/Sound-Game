using Lattice.StandardLibrary;
using System.Security.Cryptography;

namespace Aniki.Lattice
{
	[LatticeNodes("Aniki.Lattice/Logic")]
	public static class Logic
	{
		public static bool Equal(float x, float y)
		{
			float epsilon = 0.0000000001f;
			return Math.Absf(x - y) < epsilon;
		}

		public static bool LeftGreaterThan(float x, float y)
		{
			if (x > y)
				return true;
			return false;
		}

		public static bool LeftLessThan(float x, float y) 
		{
			if (!(LeftGreaterThan(x, y) && Equal(x, y)))
				return true;
			return false;
		}
	}
}