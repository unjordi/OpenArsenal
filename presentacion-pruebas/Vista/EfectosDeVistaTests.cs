using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Motor.Efectos;
using OpenArsenal.Presentacion.Vista;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Vista
{
	// Lo que el dibujo del exe crea con el rand() del CRT, contra el exe: datos/edificio-humo.json (`vista-capas.py <exe> edificio-humo
	// --casos 300 --semilla 23`: FUN_00409e45 real con banderas, contadores del recuento y semilla al azar; FUN_00446558 anotada) y
	// datos/jet-escape.json (`vista-capas.py <exe> jet-escape --casos 400 --semilla 29`: aviones en vuelo 45–54 dibujados con la semilla
	// al azar; FUN_004465bc anotada; el +0x6e de después). Mundo del arnés: 256 × 256 celdas.
	public class EfectosDeVistaTests
	{
		const int Mundo = 256 * 24;

		sealed record CasoHumo(int tipo, int lado, int px, int py, uint banderas, int c12, int c6, uint semilla, int[][] humos, uint semilla_despues);
		sealed record CasoJet(int tipo, int @base, int rumbo, uint banderas, int b6e, int b6e_despues, uint semilla, int[] px, JsonElement[][] dibujados);

		/// <summary>El edificio incendiado que se ve echa humo cuando toca (incendio chico cada 12 recuentos, grande cada 6): el efecto, su
		/// posición en la huella y su tipo salen del rand() del CRT como en el exe, y sin incendio o fuera de su recuento no sortea nada.</summary>
		[Fact]
		public void ElEdificioIncendiadoEchaHumoComoEnElExe()
		{
			var casos = JsonSerializer.Deserialize<CasoHumo[]>(File.ReadAllText(Path.Combine(System.AppContext.BaseDirectory, "Vista", "datos", "edificio-humo.json")));
			var visto = new Dictionary<string, int>();
			foreach (var c in casos)
			{
				var v = new EfectosDeVista(Mundo, Mundo, c.semilla);
				var creados = new List<Efecto>();
				// el campamento (13) y el grupo (14) no se dibujan: su vslot 0x14 no es FUN_00409e45 y nunca echan humo
				if (c.tipo <= 12 && EfectosDeVista.Humea(c.banderas, c.c12, c.c6))
					creados.Add(v.Humo(c.lado, c.px, c.py));
				Assert.Equal(c.humos.Select(h => $"{h[0]} {Efecto.Envolver((short)h[2], Mundo)} {Efecto.Envolver((short)h[3], Mundo)} {h[4]} {h[5]}"),
					creados.Select(e => $"{e.Tipo} {e.X} {e.Y} {e.Capa} {e.Banderas & ~Efecto.Animando}"));   // Animando lo pone el armado
				Assert.Equal(c.semilla_despues, v.Crt.Semilla);
				var clave = c.humos.Length > 0 ? ((c.banderas & 0x800000) != 0 && c.c12 == 0 ? "chico" : "grande")
					: (c.banderas & 0x1800000) != 0 ? "incendiado sin tocarle" : "sin incendio";
				visto[clave] = visto.GetValueOrDefault(clave) + 1;
			}
			Assert.True(new[] { "chico", "grande", "incendiado sin tocarle", "sin incendio" }.All(k => visto.GetValueOrDefault(k) > 10),
				$"sin ejercer: {string.Join(", ", visto)}");
		}

		/// <summary>El jet en vuelo echa por cada boca de su reactor un escape diferido con el rand() del CRT como en el exe (y no echa nada
		/// cayendo, ni los demás aviones); y cada dibujo avanza el +0x6e del avión, que vuelve a 0 en 8 (en 4 el jet).</summary>
		[Fact]
		public void ElJetEchaSuEscapeYElDibujoAvanzaElContadorComoEnElExe()
		{
			var casos = JsonSerializer.Deserialize<CasoJet[]>(File.ReadAllText(Path.Combine(System.AppContext.BaseDirectory, "Vista", "datos", "jet-escape.json")));
			int conEscape = 0, jetSinEscape = 0, vuelta = 0;
			foreach (var c in casos)
			{
				var v = new EfectosDeVista(Mundo, Mundo, c.semilla);
				var escape = v.Escape(c.tipo, c.px[0], c.px[1], c.@base, c.rumbo, c.banderas, OrdenDeDibujo.CapaUnidad(c.tipo));
				var exe = c.dibujados.Where(d => d[0].ValueKind == JsonValueKind.String && d[0].GetString() == "efecto")
					.Select(d => $"{d[1].GetInt32()} {Efecto.Envolver((short)d[2].GetInt32(), Mundo)} {Efecto.Envolver((short)d[3].GetInt32(), Mundo)} {d[4].GetInt32()}").ToList();
				Assert.Equal(exe, escape.Select(e => $"{e.Tipo} {e.X} {e.Y} {e.Capa}"));
				Assert.All(escape, e => Assert.True(e.Espera == 2 && (e.Banderas & Efecto.Desechable) != 0));
				if (exe.Count > 0)
					conEscape++;
				else if (c.tipo == 54)
					jetSinEscape++;
				Assert.Equal(c.b6e_despues, EfectosDeVista.Siguiente6e(c.tipo, c.b6e));
				if (c.b6e_despues == 0)
					vuelta++;
			}
			Assert.True(conEscape > 20 && jetSinEscape > 3 && vuelta > 10, $"con escape {conEscape}, jet sin escape {jetSinEscape}, vuelta a 0 {vuelta}");
		}
	}
}
