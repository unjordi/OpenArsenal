using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Presentacion.Vista;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Vista
{
	// Ruta del grupo contra el exe: datos/ruta.json lo genera `herramientas/vista-capas.py <exe> ruta` (FUN_0040f5f5 + FUN_0040f63e con
	// rutas al azar en mundos de 256/128/64 celdas y la cámara en 0; cada primitiva anotada en orden con sus argumentos; el color es el
	// índice de paleta de 8 bits = rampa del color (0x4c4b60) + tono).
	public class DrawPathTests
	{
		sealed record Caso(int celda, int color, int[] nodos, int[] mundo, JsonElement[][] llamadas, int[] rampas, int capa);

		static Caso[] Casos() => JsonSerializer.Deserialize<Caso[]>(File.ReadAllText(Path.Combine(System.AppContext.BaseDirectory, "Vista", "datos", "ruta.json")));

		static string Exe(JsonElement[] l) => string.Join(",", l.Select(e => e.ToString()));

		static string Remake(Primitiva p, int[] rampas) => p.Trazo switch
		{
			Trazo.Horizontal => $"h,{p.A},{p.B},{p.C},{rampas[p.Color] + p.Tono}",
			Trazo.Vertical => $"v,{p.A},{p.B},{p.C},{rampas[p.Color] + p.Tono}",
			Trazo.Linea => $"l,{p.A},{p.B},{p.C},{p.D},{rampas[p.Color] + p.Tono}",
			Trazo.Relleno => $"r,{p.A},{p.B},{p.C},{p.D},{rampas[p.Color] + p.Tono}",
			_ => $"t,{p.A},{p.B},{p.Texto}",
		};

		[Fact]
		public void LaRutaSeDibujaComoEnElExe()
		{
			// el escenario trae las dos direcciones: pasos con línea y pasos que cruzan media anchura o media altura del mundo sin ella
			// (puntos tras el primero = rellenos), en mundos no cuadrados
			var casos = Casos();
			Assert.NotEmpty(casos);
			Assert.All(casos, c => Assert.Equal(c.capa, DrawPath.Capa));   // la lista de dibujo que le pone su constructor en el exe
			var conLinea = casos.Sum(c => c.llamadas.Count(l => l[0].GetString() == "l"));
			var pasos = casos.Sum(c => c.llamadas.Count(l => l[0].GetString() == "r"));
			Assert.True(conLinea >= 10 && pasos - conLinea >= 5);
			Assert.Contains(casos, c => c.mundo[0] != c.mundo[1]);
			foreach (var c in casos)
				Assert.Equal(c.llamadas.Select(Exe), DrawPath.Dibujar(c.celda, c.nodos, c.color, c.mundo[0], c.mundo[1]).Select(p => Remake(p, c.rampas)));
		}

		sealed record Camara(int mundo_ancho, int mundo_alto, int media_x, int media_y, int izq, int der, int arriba, int abajo, int centro_x,
			int pantalla_centro, int pantalla_abajo, int vista_alto);
		sealed record CasoCamara(int celda, int color, int[] nodos, int[] mundo, JsonElement[][] llamadas, int[] rampas, Camara camara);

		/// <summary>La ruta vista con la cámara en cualquier lado del mundo: cada punto se proyecta envolviéndose hacia la cámara y la
		/// línea entre dos puntos se dibuja según su distancia en pantalla, así que una ruta que cruza el borde del mundo junto a la cámara
		/// sigue unida y la que cruza el lado opuesto a la cámara se corta, como en el exe.</summary>
		[Fact]
		public void LaRutaSeUneSegunLaDistanciaEnPantallaComoEnElExe()
		{
			// datos/ruta-camara.json: `vista-capas.py <exe> ruta-camara --casos 200 --semilla 5` (vista plana, cámara al azar y a veces junto
			// al borde del mundo; rutas de pasos de 1–2 celdas alrededor de la cámara o de su lado opuesto)
			var casos = JsonSerializer.Deserialize<CasoCamara[]>(File.ReadAllText(Path.Combine(System.AppContext.BaseDirectory, "Vista", "datos", "ruta-camara.json")));
			int cruzaBordeUnida = 0, cortadaJunta = 0;
			foreach (var c in casos)
			{
				var g = c.camara;
				var cam = new CamaraVista(g.mundo_ancho, g.mundo_alto, g.media_x, g.media_y, g.izq, g.der, g.arriba, g.abajo, g.centro_x,
					g.pantalla_centro, g.pantalla_abajo, g.vista_alto);
				(int, int) Proyectar(int x, int y)
				{
					var (px, py, _) = Perspectiva.Proyectar(null, false, (short)x, (short)y, cam);
					return (px, py);
				}
				Assert.Equal(c.llamadas.Select(Exe), DrawPath.Dibujar(c.celda, c.nodos, c.color, c.mundo[0], c.mundo[1], Proyectar).Select(p => Remake(p, c.rampas)));
				var lineas = c.llamadas.Where(l => l[0].GetString() == "l").Select(l => l.Skip(1).Take(4).Select(e => e.GetInt32()).ToArray()).ToList();
				for (var i = 1; i < c.nodos.Length; i++)
				{
					int ax = c.nodos[i - 1] & 0xff, ay = c.nodos[i - 1] >> 8, bx = c.nodos[i] & 0xff, by = c.nodos[i] >> 8;
					var cruza = System.Math.Abs(ax - bx) > 2 || System.Math.Abs(ay - by) > 2;   // pasos de 1–2 celdas que dan la vuelta al mundo
					var p = Proyectar(ax * 24 + 12, ay * 24 + 12);
					var q = Proyectar(bx * 24 + 12, by * 24 + 12);
					var unida = System.Math.Abs(p.Item1 - q.Item1) < c.mundo[0] * 12 && System.Math.Abs(p.Item2 - q.Item2) < c.mundo[1] * 12;
					Assert.Equal(unida, lineas.Any(l => l[0] == p.Item1 && l[1] == p.Item2 && l[2] == q.Item1 && l[3] == q.Item2));
					if (cruza && unida) cruzaBordeUnida++;
					if (!cruza && !unida) cortadaJunta++;
				}
			}
			Assert.True(cruzaBordeUnida > 10 && cortadaJunta > 10, $"cruzan el borde del mundo unidas {cruzaBordeUnida}, juntas cortadas {cortadaJunta}");
		}
	}
}
