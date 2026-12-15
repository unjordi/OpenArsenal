using System.IO;
using OpenArsenal.Motor.Archivos;
using OpenArsenal.Motor.Unidades;
using Xunit;

namespace OpenArsenal.Motor.Tests
{
	// Trazas del exe (UnitFollowPath + tick de tierra sobre un Truck con su vtable real, diferencial/movil_exe.py); el
	// diferencial completo es diferencial/prueba_movil.py (30 órdenes × 400 ticks iguales).
	public class MovilTests
	{
		static Mundo MarketGarden()
		{
			for (var d = new DirectoryInfo(System.AppContext.BaseDirectory); d != null; d = d.Parent)
			{
				var f = Path.Combine(d.FullName, "recursos", "V2", "mapas", "market garden.agf");
				if (File.Exists(f))
					return new Mundo(Escenario.Leer(f));
			}

			Assert.Fail("falta recursos/V2/mapas/market garden.agf (submódulo privado)");
			return null;
		}

		[ConRecursosFact]
		public void CamionComoElExe()
		{
			var u = new Movil(MarketGarden(), new Ocupacion(), 1, 82, 83, 0, 1000);
			Assert.True(u.Mover(70 | 70 << 8));
			// (tick, seguir, x, y, px, py, rumbo, combustible, banderas)
			var traza = new[]
			{
				(0, 4, 82, 83, 1978, 2004, 0, 1000, 0x110000), (2, 2, 81, 83, 1974, 2004, 0, 1000, 0x110000),
				(11, 2, 81, 83, 1956, 2004, 0, 988, 0x100000), (14, 2, 80, 83, 1950, 2004, 0, 988, 0x110000),
				(23, 2, 80, 83, 1932, 2004, 0, 976, 0), (24, 4, 80, 83, 1932, 2004, 1, 976, 0x130000),
				(27, 2, 80, 83, 1932, 2004, 2, 976, 0x130000), (31, 2, 80, 83, 1932, 2004, 2, 976, 0x110000),
				(34, 2, 79, 82, 1926, 1998, 2, 976, 0x110000), (43, 2, 79, 82, 1908, 1980, 2, 964, 0),
			};
			var k = 0;
			for (var t = 0; t <= 43; t++)
			{
				var r = (int)u.Seguir();
				u.Tick();
				if (k < traza.Length && traza[k].Item1 == t)
				{
					Assert.Equal(traza[k], (t, r, u.Celda & 0xff, u.Celda >> 8, u.Px, u.Py, u.Rumbo, u.Combustible, (int)u.Banderas & 0x730000));
					k++;
				}
			}

			Assert.Equal(traza.Length, k);
		}

		[ConRecursosFact]
		public void SinTramoNoCreeHaberLlegado()
		{
			var u = new Movil(MarketGarden(), new Ocupacion(), 1, 43, 81);
			Assert.False(u.Mover(51 | 118 << 8));
			Assert.Equal(Movil.Seguimiento.Fallo, u.Seguir());
		}

		// Criterio (a) de la Fase 2: el mundo es toroidal. De x = 2 a x = 125 en la fila 18 el camión sale por el borde izquierdo y entra por el
		// derecho (celda 0 → 127); los píxeles se envuelven con el ancho del mundo en píxeles (FUN_0047ae58; traza del exe, movil_exe.py).
		[ConRecursosFact]
		public void CruzaElBordeYApareceDelOtroLado()
		{
			var u = new Movil(MarketGarden(), new Ocupacion(), 1, 2, 18, 0, 1000);
			Assert.True(u.Mover(125 | 18 << 8));
			var traza = new[] { (13, 1, 32), (14, 0, 30), (25, 0, 8), (26, 127, 6), (38, 126, 3054), (399, 125, 3012) };
			var k = 0;
			for (var t = 0; t <= 399; t++)
			{
				u.Seguir();
				u.Tick();
				if (traza[k].Item1 == t)
					Assert.Equal(traza[k++], (t, u.Celda & 0xff, u.Px));
			}

			Assert.Equal((125, 18, 3012, 444, 940, 0), (u.Celda & 0xff, u.Celda >> 8, u.Px, u.Py, u.Combustible, (int)u.Banderas & 0x730000));
		}
	}
}
