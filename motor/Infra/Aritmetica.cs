namespace OpenArsenal.Motor.Infra
{
	public static class Aritmetica
	{
		/// <summary>FUN_0047b10e: el mayor de los valores absolutos (FUN_0048882e: <c>x &lt; 0 ? −x : x</c>, sin error con el mínimo de 32 bits).</summary>
		public static int MaxAbs(int a, int b)
		{
			var x = Abs(a);
			var y = Abs(b);
			return y < x ? x : y;
		}

		/// <summary>FUN_0048882e.</summary>
		public static int Abs(int v) => v < 0 ? unchecked(-v) : v;
	}
}
