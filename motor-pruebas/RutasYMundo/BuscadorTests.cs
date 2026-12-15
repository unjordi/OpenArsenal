using System.IO;
using System.Linq;
using OpenArsenal.Motor.Archivos;
using OpenArsenal.Motor.Rutas;
using Xunit;

namespace OpenArsenal.Motor.Tests
{
	// Rutas que dio el exe (FUN_0045aff1 en Unicorn, diferencial/rutas_exe.py) sobre Market Garden; el diferencial completo
	// es diferencial/prueba_rutas.py (2700 tramos y 180 rutas enteras iguales).
	public class BuscadorTests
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
		public void TramoDelCamionComoElExe()
		{
			var m = MarketGarden();
			var b = new Buscador(m.Ancho, m.Alto, (x, y) => m.Pasable(1, x, y));
			var (ok, puntos) = b.Tramo(82 | 83 << 8, 70 | 70 << 8);
			Assert.True(ok);
			Assert.Equal(new[] { (80, 83), (79, 82), (75, 83), (72, 81), (73, 80), (72, 79), (73, 78), (70, 70) }, puntos.Select(c => (c & 0xff, c >> 8)));
		}

		[ConRecursosFact]
		public void CruzaElBordeDelMapa()
		{
			var m = MarketGarden();
			var b = new Buscador(m.Ancho, m.Alto, (x, y) => m.Pasable(1, x, y));
			var (ok, puntos) = b.Tramo(36 | 125 << 8, 51 | 113 << 8);
			Assert.True(ok);
			Assert.Equal((51, 113), (puntos[^1] & 0xff, puntos[^1] >> 8));
		}

		// RUTA LARGA (FUN_0045b8a1, diferencial/prueba_ruta_larga.py: 2160 casos iguales con topes 10000, 400 y 40): las listas que dio el exe
		[ConRecursosFact]
		public void RutaLargaDelCamionComoElExe()
		{
			var m = MarketGarden();
			Assert.True(m.RutaLarga(1, 113 | 62 << 8, 48 | 115 << 8, 0, 10000, out var lista));
			Assert.Equal(new[]
			{
				(104, 69), (105, 70), (104, 74), (101, 76), (101, 75), (99, 73), (95, 76), (92, 77), (81, 87), (75, 91), (69, 96), (69, 98), (63, 103),
				(71, 108), (71, 110), (67, 113), (58, 113), (51, 115), (48, 115),
			}, lista.Select(c => (c & 0xff, c >> 8)));
		}

		[ConRecursosFact]
		public void RutaLargaConTopeCruzaElBorde()
		{
			var m = MarketGarden();
			Assert.True(m.RutaLarga(1, 0 | 48 << 8, 76 | 114 << 8, 0, 30, out var lista));
			Assert.Equal(new[] { (0, 49), (1, 50), (127, 52), (0, 53), (125, 56) }, lista.Select(c => (c & 0xff, c >> 8)));
		}
	}
}
