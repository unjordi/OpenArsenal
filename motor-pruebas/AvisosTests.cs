using System.IO;
using OpenArsenal.Motor.Archivos;
using OpenArsenal.Motor.Unidades;
using Xunit;

namespace OpenArsenal.Motor.Tests
{
	// Avisos de la partida 04 (FUN_00442d1c por FUN_00442f50 / FUN_00442f75 / FUN_00442f90): las llamadas de cada tick medidas en el exe con
	// el gancho de diferencial/partida_exe.py — (id, dueño, vida, lugar, retardo) — y la cola del jugador local (dueño 2).
	public class AvisosTests
	{
		static Partida Partida04()
		{
			var raiz = new DirectoryInfo(System.AppContext.BaseDirectory);
			while (raiz != null && !File.Exists(Path.Combine(raiz.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam")))
				raiz = raiz.Parent;
			Assert.NotNull(raiz);
			var v2 = Path.Combine(raiz.FullName, "recursos", "V2");
			return new Partida(Escenario.Leer(Path.Combine(v2, "partidas", "partida04-unjordi.gam")), new[] { Camion.RolMina, Camion.RolFundicion },
				BasesNombres.Leer(Path.Combine(v2, "datos", "nombres")));
		}

		[ConRecursosFact]
		public void LosAvisosDeLaPartidaSonLosDelExe()
		{
			var p = Partida04();
			var vistos = new System.Collections.Generic.List<(int Tick, (int, int, int, int, int) Aviso)>();
			for (var t = 1; t <= 600; t++)
			{
				p.Tick();
				foreach (var a in p.AvisosDelTick)
					vistos.Add((t, a));
			}

			Assert.Equal(new[]
			{
				(26, (0x36d, 2, 300, 0xffff, 0)),     // dificultad del local: nivel 6 ("You cannot win")
				(52, (0x34f, 7, 5, 0xc3a6, 0)),       // el búnker 2326 (dueño 7) se destruye por el fuego (0x324): destrucción de su tipo, en su centro
				(52, (0xf3, 2, 35, 0xa898, 0)),       // el crucero 2053 (dueño 2) recibe los torpedos del submarino 2432 del archivo (0x348: atacante sumergido)
				(104, (0x111, 7, 5, 0xa3b4, 0)),      // "disponible" de la entrega del dueño 7
				(152, (0xf3, 2, 35, 0xa898, 0)),
				(253, (0xf3, 2, 35, 0xa898, 0)),
				(286, (0x105, 5, 5, 0xe33b, 0)),      // "disponible" de la entrega del dueño 5, en la celda de su edificio
				(354, (0xf3, 2, 35, 0xa898, 0)),
				(364, (0x346, 2, 3, 0x417c, 0)),      // el 2076 (dueño 2) arde hasta destruirse: primero muere su arma montada (vida 3, su celda)
				(364, (0x34f, 2, 5, 0x427d, 0)),      // y luego el búnker
				(372, (0xf2, 2, 45, 0xb39d, 0)),      // el acorazado 2319 (dueño 2) recibe la bomba del avión 48 de la CPU (0x348: atacante en vuelo)
				(387, (0xf2, 2, 45, 0xb39d, 0)),
				(388, (0xf2, 2, 45, 0xb39d, 0)),      // y el napalm del relevo de la bomba (0x13 → 0x29), con el mismo atacante aéreo
				(416, (0x10b, 5, 5, 0xe93a, 0)),
				(453, (0xf3, 2, 35, 0xa898, 0)),
				(520, (0x10a, 6, 5, 0x8bc, 0)),
				(520, (0xe5, 3, 0, 0x98e9, 0)),       // investigación completada en el HQ 118
				(546, (0x105, 5, 5, 0xfa3b, 0)),
				(552, (0xf3, 2, 35, 0xa898, 0)),
			}, vistos);
		}

		// solo los del jugador local entran a su cola (FUN_00442d1c), y no repiten id
		[ConRecursosFact]
		public void SoloElLocalEncolaSusAvisos()
		{
			var p = Partida04();
			for (var t = 0; t < 26; t++)
				p.Tick();
			Assert.Single(p.ColaAvisos);
			Assert.Equal((0x36d, 300), (p.ColaAvisos[0].Id, p.ColaAvisos[0].Vida));
			p.Avisar(0x36d, 2, 300, 0xffff, 0);
			p.Avisar(0x100, 5, 0x28, 0xffff, 0);
			Assert.Single(p.ColaAvisos);
		}
	}
}
