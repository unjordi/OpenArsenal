using System.IO;
using OpenArsenal.Motor.Archivos;
using OpenArsenal.Motor.Unidades;
using Xunit;
using Unidad = OpenArsenal.Motor.Unidades.Unidad;

namespace OpenArsenal.Motor.Tests
{
	// El trabajo 0x38 (0x3ec = FUN_0042df7b; 2 y 19 = FUN_00473075), medido con prueba_duelo.py (DUELO_SIN_BLANCO=1 DUELO_CELDA=13,8
	// DUELO_CELDA_B=15,8 DUELO_PILA_A=0x38): la unidad en (13, 8) y un Tank (9) en (15, 8), sin guerra ni enlace 0.
	public class GasTruckCombustible38Tests
	{
		static (Partida, Unidad) Tanque(int tipo, int dueno, params (int K, int V)[] vars)
		{
			var raiz = new DirectoryInfo(System.AppContext.BaseDirectory);
			while (raiz != null && !File.Exists(Path.Combine(raiz.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam")))
				raiz = raiz.Parent;
			Assert.NotNull(raiz);
			var v2 = Path.Combine(raiz.FullName, "recursos", "V2");
			var p = new Partida(Escenario.Leer(Path.Combine(v2, "partidas", "partida04-unjordi.gam")), new[] { Camion.RolMina, Camion.RolFundicion },
				BasesNombres.Leer(Path.Combine(v2, "datos", "nombres")));
			var a = ((IPartidaFabrica)p).CrearUnidad(tipo, dueno, dueno, 13 | 8 << 8, 0);
			((IPartidaFabrica)p).CrearUnidad(9, dueno == 4 ? 3 : dueno, dueno == 4 ? 3 : dueno, 15 | 8 << 8, 0);
			foreach (var (k, v) in vars)
				a.Trabajos.Fijar(k, v);
			return (p, a);
		}

		static void Ticks(Partida p, int n)
		{
			for (var t = 0; t < n; t++)
				p.Tick();
		}

		// DUELO_PILA_A=0x38: con combustible quita el trabajo; el tanquero 19 (FUN_00473075) aborta y se reabastece a sí mismo (FuelAtak 0x27)
		[ConRecursosFact]
		public void ElTrabajo38ComoElExe()
		{
			var (p, a) = Tanque(9, 4);
			a.Trabajos.Empujar(0x38);
			Ticks(p, 1);
			Assert.Empty(a.Trabajos.Pila());
			var (p2, t) = Tanque(19, 4);
			t.Trabajos.Empujar(0x38);
			Ticks(p2, 1);
			Assert.Equal(new[] { 0x27 }, t.Trabajos.Pila());
			Assert.Same(t, t.Trabajos.Enlace<object>(3));
			Ticks(p2, 1);
			Assert.Empty(t.Trabajos.Pila());
		}
	}
}
