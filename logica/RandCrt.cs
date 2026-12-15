namespace OpenArsenal.Logica
{
	/// <summary>El segundo generador del exe: rand() del CRT (<see cref="Rand"/>, semilla DAT_004c6764: s = s·0x343fd + 0x269ec3, devuelve
	/// (s &gt;&gt; 16) &amp; 0x7fff) visto como FUN_00471bd9: con max &lt; 2 devuelve 0 sin avanzar; si no, rand() % max.</summary>
	public sealed class RandCrt : IAzar
	{
		public uint Semilla;

		public RandCrt(uint semilla = 1) => Semilla = semilla;

		/// <summary>FUN_00488b85.</summary>
		public int Rand()
		{
			Semilla = unchecked(Semilla * 0x343fd + 0x269ec3);
			return (int)(Semilla >> 16 & 0x7fff);
		}

		public int Siguiente(int max) => max < 2 ? 0 : Rand() % max;
	}
}
