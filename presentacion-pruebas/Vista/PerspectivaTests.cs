using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Presentacion.Vista;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Vista
{
	// Vista en perspectiva contra el exe: datos/perspectiva.json lo genera `herramientas/vista-capas.py <exe> perspectiva … --casos 4
	// --semilla 1` (FUN_0047a98d en 4 pantallas: constantes y la lista de renglones de FUN_0043e8f7; luego un cuadro de FUN_0043ec29 sobre
	// un mapa al azar con tiles de bytes al azar en 8 bits, sin territorio; framebuffer entero).
	public class PerspectivaTests
	{
		sealed record Caso(int[] pantalla, float[] constantes, int[][] lista, int[] mundo, int[] mapa, string[] tiles, int[] camara, string pixeles);

		static Caso[] Casos() => JsonSerializer.Deserialize<Caso[]>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Vista", "datos", "perspectiva.json")));

		[Fact]
		public void LasConstantesYLaListaDeRenglonesSonLasDelExe()
		{
			var casos = Casos();
			Assert.NotEmpty(casos);
			foreach (var c in casos)
			{
				var p = Perspectiva.Preparar(c.pantalla[0], c.pantalla[1]);
				Assert.Equal(c.constantes, new[] { p.Angulo, p.K, p.T, p.E, p.A });
				Assert.Equal(c.lista.Select(n => (n[0], n[1], n[2])), p.Lista.Select(n => ((int)n.A, (int)n.B, n.N)));
			}
		}

		[Fact]
		public void CadaPixelDelTerrenoEnPerspectivaSaleDelMismoTileQueEnElExe()
		{
			Assert.NotEmpty(Casos());
			foreach (var c in Casos())
			{
				int w = c.mundo[0], h = c.mundo[1], pw = c.pantalla[0], ph = c.pantalla[1];
				var fb = Convert.FromHexString(c.pixeles);
				var tiles = c.tiles.Select(Convert.FromHexString).ToArray();
				var remake = new int[pw * ph];
				Perspectiva.Preparar(pw, ph).Recorrer(c.camara[0], c.camara[1], w, h, (px, py, cx, cy, tx, ty) =>
				{
					if (cx >= 0)   // cx < 0: píxel fuera del mundo, el exe no lo pinta
						remake[px + py * pw] = tiles[c.mapa[cx + cy * w]][tx + ty * 24] | 0x100;
				});
				Assert.Equal(fb, remake.Select(v => (byte)v).ToArray());
			}
		}

		// datos/perspectiva-niebla.json: `vista-capas.py <exe> perspectiva-niebla … --casos 4 --semilla 3` (FUN_0043ee7f tras FUN_0047a98d
		// con el búfer de máscaras sembrado al azar, niebla al azar y recorte a la pantalla; framebuffer de 8 bits desde 0).
		sealed record CasoNiebla(int[] pantalla, int[] mundo, int[] mapa, string mascaras, int[] camara, string pixeles);

		[Fact]
		public void LaNieblaEnPerspectivaSeEscalaYRecortaComoElExe()
		{
			var casos = JsonSerializer.Deserialize<CasoNiebla[]>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Vista", "datos", "perspectiva-niebla.json")));
			Assert.NotEmpty(casos);
			foreach (var c in casos)
			{
				int w = c.mundo[0], h = c.mundo[1], pw = c.pantalla[0], ph = c.pantalla[1];
				var fb = Convert.FromHexString(c.pixeles);
				var mascaras = Convert.FromHexString(c.mascaras);
				var remake = new byte[pw * ph];
				Perspectiva.Preparar(pw, ph).Niebla(c.camara[0], c.camara[1], w, h, pw, 0, pw - 1, (x, y) => c.mapa[x + y * w], (px, py, m, mx, my) =>
				{
					// el exe lee la máscara de corrido: el origen puede pasar a la fila siguiente
					var b = mascaras[(m - 1) * 576 + my * 24 + mx];
					if (b != 0)
						remake[px + py * pw] = b;
				});
				Assert.True(fb.Count(v => v != 0) > pw * ph / 20);
				Assert.Equal(fb, remake);
			}
		}

		// datos/proyeccion.json: `vista-capas.py <exe> proyeccion … --casos 1500 --semilla 4` (FUN_0046f935 → FUN_0047acb2 con cámara,
		// mundo, pantalla, modo y punto al azar; guarda coordenadas, escala y nivel de banco).
		sealed record Globales(int mundo_ancho, int mundo_alto, int media_x, int media_y, int izq, int der, int arriba, int abajo, int centro_x,
			int pantalla_centro, int pantalla_abajo, int vista_alto);
		sealed record CasoProy(int[] pantalla, int perspectiva, Globales globales, int[] punto, int x, int y, float escala, int nivel);

		[Fact]
		public void LaProyeccionAPantallaYElNivelDeBancoSonLosDelExe()
		{
			var casos = JsonSerializer.Deserialize<CasoProy[]>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Vista", "datos", "proyeccion.json")));
			Assert.Contains(casos, c => c.perspectiva == 0);
			Assert.Contains(casos, c => c.nivel is >= 0 and < 4);
			Assert.Contains(casos, c => c.nivel < 0);
			var preparadas = casos.Select(c => (c.pantalla[0], c.pantalla[1])).Distinct().ToDictionary(p => p, p => Perspectiva.Preparar(p.Item1, p.Item2));
			foreach (var c in casos)
			{
				var g = c.globales;
				var cam = new CamaraVista(g.mundo_ancho, g.mundo_alto, g.media_x, g.media_y, g.izq, g.der, g.arriba, g.abajo, g.centro_x,
					g.pantalla_centro, g.pantalla_abajo, g.vista_alto);
				var (x, y, e) = Perspectiva.Proyectar(preparadas[(c.pantalla[0], c.pantalla[1])], c.perspectiva != 0, c.punto[0], c.punto[1], cam);
				Assert.Equal((c.x, c.y, c.escala, c.nivel), (x, y, e, Perspectiva.Nivel(y, e, cam)));
			}
		}

		// datos/celda.json: `vista-capas.py <exe> celda … --casos 3000 --semilla 5` (FUN_0047ab15: punto de pantalla a celda con la cámara de
		// proyeccion y los globales de celda; plano y perspectiva; y FUN_0047aa9a con una celda cualquiera; el mismo punto como ratón por
		// FUN_0047abd4, envuelto con FUN_00431164).
		sealed record CasoCelda(int[] pantalla, int perspectiva, Globales globales, int[] punto, int[] celda, int[] suelta, int[] cercana, int[] raton);

		[Fact]
		public void ElPuntoDePantallaVaALaCeldaDelExe()
		{
			var casos = JsonSerializer.Deserialize<CasoCelda[]>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Vista", "datos", "celda.json")));
			Assert.True(casos.Count(c => c.perspectiva == 0) > 1000 && casos.Count(c => c.perspectiva == 1) > 1000);
			var preparadas = casos.Select(c => (c.pantalla[0], c.pantalla[1])).Distinct().ToDictionary(p => p, p => Perspectiva.Preparar(p.Item1, p.Item2));
			int envueltas = 0, movidas = 0;
			foreach (var c in casos)
			{
				var g = c.globales;
				var cam = new CamaraVista(g.mundo_ancho, g.mundo_alto, g.media_x, g.media_y, g.izq, g.der, g.arriba, g.abajo, g.centro_x,
					g.pantalla_centro, g.pantalla_abajo, g.vista_alto);
				var (x, y) = Perspectiva.ACelda(preparadas[(c.pantalla[0], c.pantalla[1])], c.perspectiva != 0, c.punto[0], c.punto[1], cam);
				Assert.True((c.celda[0], c.celda[1]) == (x, y), $"{c.punto[0]},{c.punto[1]} persp {c.perspectiva}: exe {c.celda[0]},{c.celda[1]} remake {x},{y}");
				if (x < 0 || y < 0 || x >= g.mundo_ancho / 24 || y >= g.mundo_alto / 24) envueltas++;
				Assert.Equal((c.cercana[0], c.cercana[1]), Perspectiva.CeldaCercana(c.suelta[0], c.suelta[1], cam));
				if (c.cercana[0] != c.suelta[0] || c.cercana[1] != c.suelta[1]) movidas++;
				Assert.Equal((c.raton[0], c.raton[1]), Perspectiva.CeldaDelRaton(preparadas[(c.pantalla[0], c.pantalla[1])], c.perspectiva != 0, c.punto[0], c.punto[1], cam));
			}
			Assert.True(envueltas > 100 && casos.Length - envueltas > 100 && movidas > 500 && casos.Length - movidas > 500, $"{envueltas} celdas fuera del mundo (copias del toroide), {movidas} llevadas a la copia cercana");
		}
	}
}
