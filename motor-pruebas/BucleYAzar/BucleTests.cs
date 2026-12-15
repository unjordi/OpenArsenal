using System.IO;
using OpenArsenal.Motor.Archivos;
using Xunit;

namespace OpenArsenal.Motor.Tests
{
	// Ciclo de la partida: marcapasos FUN_004715e3 y arranque FUN_0041ef6f, valores medidos en el exe (diferencial/prueba_bucle.py los barre).
	public class BucleTests
	{
		static string Gam()
		{
			var d = new DirectoryInfo(System.AppContext.BaseDirectory);
			while (d != null && !File.Exists(Path.Combine(d.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam")))
				d = d.Parent;
			Assert.NotNull(d);
			return Path.Combine(d.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam");
		}

		// arranca en 1000 ms a velocidad normal y pasa a la 0 (8 cs): el temporizador del juego toma la velocidad nueva al recargarse;
		// 9 ms no son una centésima (sin paso), los restos de milisegundos se pierden
		[Fact]
		public void ElMarcapasosCuentaCentesimasComoElExe()
		{
			var m = new Marcapasos();
			m.Arrancar(1000);
			m.CentesimasPorPulso = (uint)Logica.Reloj.Velocidad.CentesimasPorPulso(0);
			var esperado = new (uint T, bool Ret, uint Base, bool Pulso, uint P, uint R, uint J)[]
			{
				(1009, false, 1000, false, 10, 4, 4), (1015, true, 1015, false, 9, 3, 3), (1035, true, 1035, false, 7, 1, 1),
				(1100, true, 1100, true, 1, 4, 8), (1150, true, 1150, false, 10, 4, 3), (1180, true, 1180, true, 7, 1, 8),
				(1205, true, 1205, false, 5, 4, 6),
			};
			foreach (var e in esperado)
				Assert.Equal(e, (e.T, m.Paso(e.T), m.Base, m.PulsoJuego, m.Parpadeo.Centesimas, m.Rapido.Centesimas, m.Juego.Centesimas));
		}

		// con el pulso del juego, la partida corre un tick; en pausa no (solo los avisos)
		[ConRecursosFact]
		public void EnPausaElBucleNoAvanzaLaPartida()
		{
			var p = new Partida(Escenario.Leer(Gam()));
			p.Reloj.Arrancar(0);
			Assert.True(p.Bucle(40));
			Assert.False(p.Bucle(45));
			p.AlternarPausa();
			Assert.False(p.Bucle(80));
			p.AlternarPausa();
			Assert.True(p.Bucle(120));
			Assert.Equal(2, p.Ticks);
		}

		// FUN_0041ef6f con la semilla 1 del rand() del CRT: 0x57e4 + r % 0x57e4, 300 + r % 300, 0x1e + r % 0x1e, 0xb4 + r % 0xb4
		[ConRecursosFact]
		public void ArrancarLaPartidaSorteaLosTemporizadoresComoElExe()
		{
			var p = new Partida(Escenario.Leer(Gam()));
			p.Crt.Semilla = 1;
			p.ArrancarPartida();
			Assert.Equal((22541, 467, 34, 220, 3884216597u), (p.TemporizadorFin, p.Temporizador300, p.Temporizador30, p.Temporizador180, p.Crt.Semilla));
		}

		// datos/transcurrido.json: `diferencial/captura_transcurrido.py <exe>`: las centésimas que devuelve FUN_004718e2 y la base que deja, con
		// pasos cortos, saltos largos, relojes que retroceden y la vuelta de los 32 bits.
		[Fact]
		public void LasCentesimasTranscurridasSonLasDelExe()
		{
			var casos = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(System.AppContext.BaseDirectory, "datos", "transcurrido.json"))).RootElement;
			var saltos = 0;
			foreach (var c in casos.EnumerateArray())
			{
				var m = new Marcapasos { Base = c.GetProperty("base").GetUInt32() };
				var cs = m.Transcurrido(c.GetProperty("ahora").GetUInt32());
				Assert.True(c.GetProperty("centesimas").GetUInt32() == cs && c.GetProperty("baseDespues").GetUInt32() == m.Base, $"base {c.GetProperty("base")} ahora {c.GetProperty("ahora")}: exe {c.GetProperty("centesimas")}/{c.GetProperty("baseDespues")} · motor {cs}/{m.Base}");
				saltos += cs >= 100 ? 1 : 0;
			}

			Assert.True(saltos > 50);   // el escenario trae saltos de más de un segundo, donde se nota el divisor
		}
	}
}
