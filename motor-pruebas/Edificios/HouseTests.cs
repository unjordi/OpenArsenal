using System.Linq;
using OpenArsenal.Motor.Unidades;
using Xunit;

namespace OpenArsenal.Motor.Tests.Edificios
{
	/// <summary>Banco edificio/house (docs/tabla-edificios.csv idx 0). Casa 1162 del humano (dueño 2) sin fuerzas propias ni aliadas en el anillo 6
	/// (FUN_00461377 → 0x144 = FUN_00454ccf, 0x2c0 = FUN_00461244), con un jeep del dueño 4 en (80,101) contra un Heavy Tank del 3 en (82,101); el 3
	/// está en guerra con el 2 y el 4 es neutral. Dueño de la casa en cada tick, territorio al pasar de dueño y finanzas al tick 200, tal como los
	/// deja el exe (datos/edificios.json, diferencial/captura_edificios.py).</summary>
	public class HouseTests
	{
		static (Unidades.Edificio Casa, Partida P) Escenario(bool aliada)
		{
			var p = Partida04.Cargar();
			var ua = ((IPartidaFabrica)p).CrearUnidad(aliada ? 11 : 4, 4, 4, 80 | 101 << 8, 0);
			var ub = ((IPartidaFabrica)p).CrearUnidad(11, 3, 3, 82 | 101 << 8, 0);
			p.Diplomacia[4 * 8 + 3] |= 2;
			p.Diplomacia[3 * 8 + 4] |= 2;
			if (aliada)
				p.Diplomacia[2 * 8 + 4] |= 1;
			ua.Trabajos.Enlazar(0, ub.Movil);
			ub.Trabajos.Enlazar(0, ua.Movil);
			return (p.EdificiosPorId[1162], p);
		}

		[ConRecursosFact]
		public void LaCasaSinDefensaPasaAlEnemigoYSuHuellaASuTerritorioComoElExe()
		{
			var exe = CapturaEdificios.Casa();
			var (casa, p) = Escenario(false);
			var duenos = new int[exe.Dueno.Length];
			int[] territorio = null;
			for (var t = 0; t < duenos.Length; t++)
			{
				p.Tick();
				duenos[t] = casa.Dueno;
				if (t == 77)
					territorio = Enumerable.Range(0, 8).Select(j => p.Territorio.Cuenta(j)).ToArray();
			}

			Assert.Equal(exe.Dueno, duenos);   // cambia de dueño en el recuento del tick 77, no antes
			Assert.Equal(exe.Territorio, territorio);
			Assert.Equal(exe.Finanzas, p.Finanzas.Take(8).ToArray());
		}

		[ConRecursosFact]
		public void LaCasaConUnAliadoEnSuAnilloNoCambiaDeDuenoComoElExe()
		{
			var exe = CapturaEdificios.Casa("casaAliada");
			var (casa, p) = Escenario(true);
			var duenos = new int[exe.Dueno.Length];
			for (var t = 0; t < duenos.Length; t++)
			{
				p.Tick();
				duenos[t] = casa.Dueno;
			}

			Assert.Equal(exe.Dueno, duenos);
			Assert.All(duenos, d => Assert.Equal(2, d));   // con fuerza aliada en el anillo la casa se queda del humano: el caso distingue la regla
		}
	}
}
