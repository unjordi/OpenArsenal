using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Motor.Archivos;
using Xunit;

namespace OpenArsenal.Motor.Tests
{
	// datos/comandos-edificio.json (diferencial/prueba_comandos_edificio.py): los receptores de los comandos de red 2 (encargo), 3 (cantidad) y 5
	// (destruir) del exe sobre edificios de los 15 tipos: el valor que dejan en +0x48 / +0x49 y qué vslots llaman, en orden.
	public class ComandosEdificioTests
	{
		sealed record Caso(int tipo, string orden, int valor, int[] antes, int[] despues, JsonElement[][] llamadas);

		/// <summary>El encargo y la cantidad que recibe un edificio, el acuse y el rearme del recuadro, y la destrucción por orden son los del exe.</summary>
		[ConRecursosFact]
		public void LosComandosDelRecuadroDeUnEdificioSonLosDelExe()
		{
			var raiz = new DirectoryInfo(System.AppContext.BaseDirectory);
			while (!File.Exists(Path.Combine(raiz.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam")))
				raiz = raiz.Parent;
			var casos = JsonSerializer.Deserialize<Caso[]>(File.ReadAllText(Path.Combine(raiz.FullName, "motor-pruebas", "datos", "comandos-edificio.json")));
			Assert.Equal(150, casos.Count(c => c.orden is "encargo" or "cantidad" or "destruir"));
			Assert.Equal(new[] { 39, 40, 41, 42, 43 }, casos.Single(c => c.orden == "destruible-unidad").antes);   // vslot 0x40: las unidades con «Destroy it!»
			Assert.Empty(casos.Single(c => c.orden == "destruible-edificio").antes);
			// «Destroy it!» sobre cualquiera de los 55 tipos de unidad: el exe llama una vez a su vslot 0x244 con 1
			Assert.Equal(55, casos.Count(c => c.orden == "destruir-unidad" && c.llamadas.Length == 1 && c.llamadas[0][0].GetString() == "destruir" && c.llamadas[0][1].GetInt32() == 1));
			foreach (var orden in new[] { "encargo", "cantidad", "destruir" })
				Assert.Contains(casos, c => c.orden == orden);
			foreach (var c in casos.Where(c => c.orden is "encargo" or "cantidad"))
			{
				var p = new Partida(Escenario.Leer(Path.Combine(raiz.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam")));
				var e = p.Edificios.First(b => b.Tipo < 13);
				var llamadas = new System.Collections.Generic.List<string>();
				p.AcuseDeEdificio = _ => llamadas.Add("acuse");
				p.RearmarEdificio = _ => llamadas.Add("rearmar");
				(e.Encargo, e.Cantidad) = (c.antes[0], c.antes[1]);
				if (c.orden == "encargo")
					p.OrdenEncargo(e, c.valor);
				else
					p.OrdenCantidad(e, c.valor);
				Assert.Equal(c.despues, new[] { e.Encargo, e.Cantidad });
				Assert.Equal(c.llamadas.Select(l => l[0].GetString() == "acuse" ? "acuse" : "rearmar"), llamadas);
			}

			var q = new Partida(Escenario.Leer(Path.Combine(raiz.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam")));
			var b = q.Edificios.First(x => x.Tipo == 6);
			var esquina = q.Mundo.Envolver(b.X, b.Y);
			Assert.Same(b.Objeto, q.Ocupacion.En(esquina.X | esquina.Y << 8));
			q.OrdenDestruir(b);
			for (var t = 0; t < 3; t++)
				q.Tick();
			Assert.NotSame(b.Objeto, q.Ocupacion.En(esquina.X | esquina.Y << 8));

			// y la unidad que recibe la orden muere con su explosión: sale de la partida
			var r = new Partida(Escenario.Leer(Path.Combine(raiz.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam")), new[] { Unidades.Camion.RolMina, Unidades.Camion.RolFundicion });
			var camion = r.Unidades.First();
			Assert.Contains(camion, r.Unidades);
			r.OrdenDestruirOcupante(camion.Movil);
			for (var t = 0; t < 3; t++)
				r.Tick();
			Assert.DoesNotContain(camion, r.Unidades);
		}
	}
}
