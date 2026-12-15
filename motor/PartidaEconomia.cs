using System.Linq;

namespace OpenArsenal.Motor
{
	/// <summary>Estado de la investigación por campamento: investigable (DAT_004d40f8 + dueño·16) e investigado (DAT_004d4178 + dueño·16),
	/// bits = tecnología (Datos.Investigacion, 39).</summary>
	public sealed partial class Partida
	{
		/// <summary>Lo investigable por campamento, bits; lo guarda la partida guardada (FUN_004610cf).</summary>
		internal ulong[] InvestigableBits => investigable;

		/// <summary>Los conjuntos vivos por campamento (8 × bits): investigable (DAT_004d40f8) o investigado (DAT_004d4178).</summary>
		public ulong[] Conjunto(bool investigado) => investigado ? this.investigado : investigable;

		/// <summary>FUN_004576e0(dueño, tecnología): la vuelve investigable y, recursivamente, todos sus prerrequisitos (el conjunto
		/// 0x4c3840 + tecnología·0x14, Datos.Investigacion.Prerrequisitos), en orden 0–38. El editor la llama sobre el HQ elegido.</summary>
		public void HacerInvestigable(int dueno, int tecnologia)
		{
			investigable[dueno & 0xff & 7] |= 1UL << tecnologia;
			for (var b = 0; b < Datos.Investigacion.Total; b++)
				if ((Datos.Investigacion.Prerrequisitos[tecnologia] >> b & 1) != 0)
					HacerInvestigable(dueno, b);
		}

		/// <summary>FUN_0046115e (al terminar el generador de mapas): las 39 tecnologías investigadas e investigables para el campamento 0, y
		/// los campamentos 1–7 suman (∪, FUN_0045455e) las del 0 a las suyas.</summary>
		public void InvestigarTodo()
		{
			for (var t = 0; t < Datos.Investigacion.Total; t++)
			{
				investigado[0] |= 1UL << t;
				investigable[0] |= 1UL << t;
			}

			for (var j = 1; j < 8; j++)
			{
				investigado[j] |= investigado[0];
				investigable[j] |= investigable[0];
			}
		}

		/// <summary>FUN_004432ef (al cargar, FUN_0044f0e2): rearma la bolsa de nombres de cada nacionalidad (FUN_00443292: la vacía y mete
		/// los índices 1…n−1 en orden; el 0 = sin nombre nunca sale).</summary>
		void RearmarBolsasNombres() => Nombres?.RestaurarBolsas(Enumerable.Range(0, Nombres.Cantidad)
			.ToDictionary(i => i, i => Enumerable.Range(1, System.Math.Max(0, Nombres.Total(i) - 1)).ToArray()));

		/// <summary>FUN_0046113d (al cerrar una partida, antes de la siguiente): vacía (FUN_004543ed, dos veces el mismo) lo investigable de
		/// los 8 campamentos; lo investigado queda.</summary>
		public void VaciarInvestigacion() => System.Array.Clear(investigable);
	}
}
