namespace OpenArsenal.Logica.Unidades
{
	// Pila de trabajos y variables de un objeto (vslots 0x1b8/0x1bc y 0x1d4/0x1e0/0x1e4; docs/vslots-unidad.tsv).
	public interface IPilaTrabajos
	{
		int Leer(int variable);                   // vslot 0x1d4 (0 si no existe)
		void Poner(int variable, int valor);      // vslot 0x1e0
		void Borrar(int variable);                // vslot 0x1e4
		void Empujar(int trabajo);                // vslot 0x1b8
		void Sacar();                             // vslot 0x1bc
		bool EsUnidad { get; }                    // vslot 0x24
		byte Banderas33 { get; set; }             // +0x33
	}

	// TRABAJO 4 "Wait": esperar N ticks.
	// · Ordenar (FUN_00455cef, vslot 0x238 de todos los objetos): variable 0x14 = ticks y empuja el trabajo 4.
	// · Paso (FUN_00455d10, vslot 0x234): con la cuenta en 0 borra la variable y saca el trabajo; si no, la descuenta. En una unidad,
	//   +0x33 & 2 queda encendido mientras espera y se apaga al terminar.
	public static class Espera
	{
		public const int Trabajo = 4, Variable = 0x14, BanderaEsperando = 2;

		public static void Ordenar(IPilaTrabajos o, int ticks)
		{
			o.Poner(Variable, ticks);
			o.Empujar(Trabajo);
		}

		public static void Paso(IPilaTrabajos o)
		{
			var n = (short)o.Leer(Variable);
			if (n == 0)
			{
				o.Borrar(Variable);
				o.Sacar();
				if (o.EsUnidad)
					o.Banderas33 &= unchecked((byte)~BanderaEsperando);
			}
			else
			{
				o.Poner(Variable, n - 1);
				if (o.EsUnidad)
					o.Banderas33 |= BanderaEsperando;
			}
		}
	}
}
