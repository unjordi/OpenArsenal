using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Presentacion.Vista;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Vista
{
	// La capa PutDebug del editor contra el exe: datos/putdebug.json lo genera `herramientas/vista-capas.py <exe> putdebug --casos 32 --semilla 7` (FUN_0041f3ac con las
	// marcas de la lista DAT_004c9110, las rutas navales del jugador local y los puntos de una capa, en mundos de 256/128/64 celdas con la cámara al azar y a veces junto
	// al borde del mundo; cada primitiva anotada en orden con sus argumentos; el color es el índice de paleta de 8 bits = rampa del color + tono, o 0xfe el blanco).
	public class PutDebugTests
	{
		sealed record Camara(int mundo_ancho, int mundo_alto, int media_x, int media_y, int izq, int der, int arriba, int abajo, int centro_x,
			int pantalla_centro, int pantalla_abajo, int vista_alto);
		sealed record Vi(int izq, int ancho, int arriba, int alto, int desde_x, int desde_y, int der, int abajo);
		sealed record Caso(int[] mundo, Camara camara, int local, int[][] rutas, int[] marcas, int[] duenos, uint[] capa, Vi vista, int[] capa_objeto,
			JsonElement[][] llamadas, int[] rampas);

		static Caso[] Casos() => JsonSerializer.Deserialize<Caso[]>(File.ReadAllText(Path.Combine(System.AppContext.BaseDirectory, "Vista", "datos", "putdebug.json")));

		static string Exe(JsonElement[] l) => string.Join(",", l.Select(e => e.ToString()));

		static string Remake(Primitiva p, int[] rampas)
		{
			int Col() => p.Color == PutDebug.Blanco ? 0xfe : rampas[p.Color] + p.Tono;
			return p.Trazo switch
			{
				Trazo.Horizontal => $"h,{p.A},{p.B},{p.C},{Col()}",
				Trazo.Vertical => $"v,{p.A},{p.B},{p.C},{Col()}",
				Trazo.Linea => $"l,{p.A},{p.B},{p.C},{p.D},{Col()}",
				Trazo.Relleno => $"r,{p.A},{p.B},{p.C},{p.D},{Col()}",
				Trazo.Texto => $"t,{p.A},{p.B},{p.Texto}",
				Trazo.Recorte => $"c,{p.A},{p.B},{p.C},{p.D}",
				Trazo.FinRecorte => "fc",
				Trazo.Alineacion => $"a,{p.A}",
				_ => $"f,{p.A}",
			};
		}

		static System.Collections.Generic.List<Primitiva> Dibujar(Caso c)
		{
			var g = c.camara;
			var cam = new CamaraVista(g.mundo_ancho, g.mundo_alto, g.media_x, g.media_y, g.izq, g.der, g.arriba, g.abajo, g.centro_x, g.pantalla_centro, g.pantalla_abajo, g.vista_alto);
			(int X, int Y) Proyectar(int celda)
			{
				var (px, py, _) = Perspectiva.Proyectar(null, false, (celda & 0xff) * 24 + 12, (celda >> 8 & 0xff) * 24 + 12, cam);
				return (px, py);
			}

			var dueno = c.marcas.Zip(c.duenos).GroupBy(t => t.First).ToDictionary(t => t.Key, t => t.First().Second);
			var v = c.vista;
			return PutDebug.Dibujar(new PutDebug.Vista(v.izq, v.ancho, v.arriba, v.alto, v.desde_x, v.desde_y, v.der, v.abajo, c.mundo[0], c.mundo[1]), c.marcas, m => dueno[m],
				c.local, c.rutas.Select(r => (r[0], r[1])).ToList(), Proyectar, c.capa, c.mundo[0] * 12, c.mundo[1] * 12);
		}

		[Fact]
		public void LaCapaDeDepuracionSeDibujaComoEnElExe()
		{
			var casos = Casos();
			Assert.NotEmpty(casos);
			foreach (var c in casos)
				Assert.Equal(c.llamadas.Select(Exe), Dibujar(c).Select(p => Remake(p, c.rampas)));
			// el escenario ejerce todas las ramas: marcas de dueño y de nadie, rutas con línea y sin ella (cruzan el mundo), capa con puntos y sin capa
			var todas = casos.SelectMany(c => c.llamadas).ToList();
			Assert.True(todas.Count(l => l[0].GetString() == "l") >= 5, "rutas unidas por una línea");
			Assert.True(todas.Count(l => l[0].GetString() == "t") >= 20, "extremos de ruta rotulados");
			Assert.True(todas.Count(l => l[0].GetString() == "r") >= 200, "puntos de la capa");
			Assert.Contains(casos, c => c.capa == null);
			Assert.Contains(casos, c => c.rutas.Length > 0 && c.llamadas.Count(l => l[0].GetString() == "l") < c.rutas.Length);
			Assert.Contains(casos, c => c.duenos.Any(d => d == 0xff));
			Assert.Contains(casos, c => c.duenos.Any(d => d < 8));
		}

		[Fact]
		public void ElObjetoDeLaCapaTomaSuListaDeDibujoYLaBanderaDelEditor()
		{
			// FUN_0041f385: lista de dibujo +9 = 7 y bandera +8 = 8; darlo de alta en las listas (FUN_00468e5d) le suma el bit 1
			Assert.NotEmpty(Casos());
			Assert.All(Casos(), c => Assert.Equal(new[] { PutDebug.Capa, PutDebug.BanderaEditor | 1 }, c.capa_objeto));
		}
	}
}
