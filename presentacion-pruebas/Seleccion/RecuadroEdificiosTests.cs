using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Motor;
using OpenArsenal.Motor.Archivos;
using OpenArsenal.Motor.Unidades;
using OpenArsenal.Presentacion.SeleccionDelJugador;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.SeleccionDelJugador
{
	// datos/recuadro-edificios.json (diferencial/prueba_recuadro_edificios.py): lo que el recuadro de un edificio lee de él —encargo +0x48, cantidad +0x49
	// (en la casa, los civiles), variables 9 y 10 de la producción, +0x30 y dueño— de los 376 edificios de la partida 04 tras 600 ticks del exe.
	public class RecuadroEdificiosTests
	{
		sealed record Caso(uint id, int tipo, int encargo, int cantidad, int var9, int var10, uint banderas, int dueno);
		sealed record Datos(int ticks, Caso[] edificios);

		/// <summary>Tras 600 ticks, el ISeleccionable de cada edificio da lo mismo que el exe: encargo, cantidad (civiles en las casas), pasos de la
		/// producción, banderas y dueño.</summary>
		[ConRecursosFact]
		public void LoQueElRecuadroLeDeUnEdificioEsLoDelExe()
		{
			var raiz = new DirectoryInfo(System.AppContext.BaseDirectory);
			while (!File.Exists(Path.Combine(raiz.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam")))
				raiz = raiz.Parent;
			var d = JsonSerializer.Deserialize<Datos>(File.ReadAllText(Path.Combine(System.AppContext.BaseDirectory, "Seleccion", "datos", "recuadro-edificios.json")));
			var p = new Partida(Escenario.Leer(Path.Combine(raiz.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam")), new[] { Camion.RolMina, Camion.RolFundicion });
			for (var t = 0; t < d.ticks; t++)
				p.Tick();
			var cp = new CursorPartida(p);
			Assert.NotEmpty(d.edificios);
			Assert.Contains(d.edificios, c => c.tipo == 0 && c.cantidad > 0);
			Assert.Contains(d.edificios, c => c.var10 > 0);
			var mal = new System.Collections.Generic.List<string>();
			foreach (var c in d.edificios)
			{
				if (!p.EdificiosPorId.TryGetValue(c.id, out var e) || e.Objeto == null)
				{
					mal.Add($"{c.id} (tipo {c.tipo}): sin edificio u ocupante");
					continue;
				}

				var o = cp.De(e.Objeto);
				// el recuadro lee +0x49 solo en las casas (civiles) y en los edificios con cantidades (1, 3 y 9); en los demás es otro estado
				var lee49 = c.tipo is 0 or 1 or 3 or 9;
				var remake = new[] { o.Tipo, o.Encargo, lee49 ? o.Cantidad : 0, o.Variable(9), o.Variable(10), (int)o.Banderas30, o.Dueno };
				var exe = new[] { c.tipo, c.encargo, lee49 ? c.cantidad : 0, c.var9, c.var10, (int)c.banderas, c.dueno };
				if (!remake.SequenceEqual(exe))
					mal.Add($"{c.id} tipo {c.tipo}: exe [{string.Join(",", exe)}] remake [{string.Join(",", remake)}]");
			}

			Assert.True(mal.Count == 0, $"{mal.Count} edificios distintos; los primeros: {string.Join(" · ", mal.Take(6))}");
		}
	}
}
