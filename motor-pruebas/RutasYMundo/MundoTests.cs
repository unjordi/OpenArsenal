using System.IO;
using System.Linq;
using System.Text;
using OpenArsenal.Motor.Archivos;
using Xunit;

namespace OpenArsenal.Motor.Tests
{
	public class MundoTests
	{
		static string Mapas()
		{
			for (var d = new DirectoryInfo(System.AppContext.BaseDirectory); d != null; d = d.Parent)
			{
				var m = Path.Combine(d.FullName, "recursos", "V2", "mapas");
				if (Directory.Exists(m) && Directory.EnumerateFiles(m, "*.agf").Any())
					return m;
			}

			Assert.Fail("faltan recursos/V2/mapas (submódulo privado)");
			return null;
		}

		static Escenario[] Escenarios20() => Directory.EnumerateFiles(Mapas(), "*.agf")
			.Where(f => Encoding.ASCII.GetString(File.ReadAllBytes(f), 0, 12) == "ARSENAL 2.0\0").Select(Escenario.Leer).ToArray();

		[ConRecursosFact]
		public void EnvuelveEnLosDosEjes()
		{
			var m = new Mundo(Escenarios20()[0]);
			Assert.Equal(m.Indice(m.Ancho - 1, 0), m.Indice(-1, 0));
			Assert.Equal(m.Indice(0, m.Alto - 1), m.Indice(0, -1));
			Assert.Equal(m.Indice(3, 4), m.Indice(3 + m.Ancho, 4 - 2 * m.Alto));
			Assert.Equal(m.Tile(-1, -1), m.Tile(m.Ancho - 1, m.Alto - 1));
			Assert.Equal(1, m.Distancia(0, 0, m.Ancho - 1, 0));
		}

		// la vista redibuja una celda solo si cambia su tile (byte bajo); la bandera 0x100 de la obra no cambia el dibujo
		[ConRecursosFact]
		public void AvisaAlCambiarElTileYNoLaBanderaDeObra()
		{
			var m = new Mundo(Escenarios20()[0]);
			var avisos = new System.Collections.Generic.List<(int, int)>();
			m.AlCambiarBaldosa = (x, y) => avisos.Add((x, y));
			var i = m.Indice(5, 6);
			var antes = m.Celdas[i];
			m.PonerIndice(i, (ushort)(antes ^ 0x100));
			Assert.Empty(avisos);
			m.PonerIndice(i, (ushort)(antes ^ 0x01));
			Assert.Equal(new[] { (5, 6) }, avisos);
		}

		// cada unidad que arranca en el suelo está en un tile de su conjunto (FUN_0041b3d6); los barcos en agua. Excepción: 3 unidades que
		// los escenarios traen así (un Jeep sobre bosque, dos Hv Artillery en la orilla) y que en el original arrancan atoradas.
		[ConRecursosFact]
		public void LasUnidadesInicialesEstanSobreTilesTransitablesParaSuTipo()
		{
			var revisadas = 0;
			var fuera = new System.Collections.Generic.List<string>();
			foreach (var e in Escenarios20())
			{
				var m = new Mundo(e);
				foreach (var u in e.Unidades.Where(u => Datos.Pasabilidad.TilesPorTipo[u.Tipo] != null))
				{
					if (!m.Pasable(u.Tipo, u.X, u.Y))
						fuera.Add($"t{u.Tipo}@0x{m.Tile(u.X, u.Y):x2}({u.X},{u.Y},d{u.Dueno},{e.Ancho}x{e.Alto})");
					revisadas++;
				}
			}

			Assert.True(revisadas > 300, $"solo {revisadas} unidades revisadas");
			Assert.Equal(new[] { "t4@0x9f(8,138,d4,160x160)", "t7@0x46(89,44,d5,96x96)", "t7@0x48(89,43,d5,96x96)" }, fuera.OrderBy(x => x).ToArray());
		}

		[ConRecursosFact]
		public void TierraYAguaSeExcluyen()
		{
			var e = Escenarios20()[0];
			var m = new Mundo(e);
			int camion = 1, barco = 22, ambos = 0, alguno = 0;
			for (var y = 0; y < m.Alto; y++)
				for (var x = 0; x < m.Ancho; x++)
				{
					var t = m.Pasable(camion, x, y);
					var b = m.Pasable(barco, x, y);
					ambos += t && b ? 1 : 0;
					alguno += t || b ? 1 : 0;
				}

			Assert.Equal(0, ambos);
			Assert.True(alguno > m.Ancho * m.Alto / 2);
			Assert.False(m.Pasable(39, 0, 0));   // Battery: sin conjunto
		}

		// Lecturas sin envolver de la rejilla (FUN_00430dc0 = palabra, FUN_00430d47 = tile & 0x1ff) en el mapa 000022_3931 (160 × 256);
		// valores del exe (prueba_rejilla.py): el tile 399 pasa de 0xff y las otras tres celdas traen banderas sobre el tile.
		[ConRecursosFact]
		public void LeeLaRejillaSinEnvolverComoElExe()
		{
			var m = new Mundo(Escenario.Leer(Path.Combine(Mapas(), "000022_3931.agf")));
			Assert.Equal((160, 256), (m.Ancho, m.Alto));
			foreach (var (x, y, celda, tile) in new[] { (140, 142, 399, 399), (15, 0, 2191, 143), (20, 0, 3163, 91), (25, 0, 2253, 205) })
				Assert.Equal((celda, tile), (m.CeldaCruda(x, y), m.TileCrudo(x, y)));
		}

		// Vslot 0x2c8 de los edificios (Partida.CeldaDeHuella): la huella de colocación pinta cada celda verde si sirve para ese edificio.
		// Mapa 000022_3931, valores del exe (FUN_004581f9, FUN_00458169, FUN_0045819c, FUN_004581ca); cada clase en sus dos direcciones.
		[ConRecursosFact]
		public void LaHuellaDeLaRefineriaPideCostaDelLadoDeSuVariante()
		{
			var m = new Mundo(Escenario.Leer(Path.Combine(Mapas(), "000022_3931.agf")));
			Assert.True(Partida.CeldaDeHuella(m, 5, 1, 113, 51, 1, 0, 1));    // variante 1: la columna dx = 0 es el agua, (114, 51) construible
			Assert.False(Partida.CeldaDeHuella(m, 5, 0, 113, 51, 1, 0, 1));   // variante 0: la fila dy = 0 es el agua y (114, 51) no es costa
		}

		[ConRecursosFact]
		public void LaHuellaDeTierraPideCeldaConstruibleYExplorada()
		{
			var m = new Mundo(Escenario.Leer(Path.Combine(Mapas(), "000022_3931.agf")));
			Assert.Equal(3277, m.Celda(75, 196));   // escenario: la celda del radar en (73, 192) + (2, 4) es construible y explorada
			Assert.True(Partida.CeldaDeHuella(m, 7, 0, 73, 192, 2, 4, 4));
			m.PonerCelda(75, 196, 3277 | 0x1000);
			Assert.False(Partida.CeldaDeHuella(m, 7, 0, 73, 192, 2, 4, 4));
		}

		[ConRecursosFact]
		public void LaHuellaDePlataformaYMinaPideSuTile()
		{
			var m = new Mundo(Escenario.Leer(Path.Combine(Mapas(), "000022_3931.agf")));
			Assert.True(Partida.CeldaDeHuella(m, 11, 0, 75, 0, 1, 0, 1));    // petróleo en (76, 0)
			Assert.False(Partida.CeldaDeHuella(m, 11, 0, 26, 0, 0, 0, 1));   // tile de mina en (26, 0)
			Assert.True(Partida.CeldaDeHuella(m, 12, 0, 26, 0, 0, 0, 1));
			Assert.False(Partida.CeldaDeHuella(m, 12, 0, 75, 0, 0, 0, 1));
		}
	}
}
