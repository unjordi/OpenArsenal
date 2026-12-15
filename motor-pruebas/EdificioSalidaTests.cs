using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Motor.Archivos;
using OpenArsenal.Motor.Unidades;
using Xunit;

namespace OpenArsenal.Motor.Tests
{
	// motor-pruebas/datos/edificio-salidas.json: `tabla-mascaras.py <exe> --salidas …`: la vslot 0xc0 real de cada edificio 0–12 (y las
	// variantes del astillero, la refinería y el HQ) con su celda +0x34 al azar y en los bordes del mundo de la partida 04.
	public class EdificioSalidaTests
	{
		sealed record Caso(int tipo, int variante, int[] celda, int salida, string funcion);

		/// <summary>La celda donde nace la unidad que produce un edificio es la del exe en cada tipo y variante, también envuelta en el borde
		/// del mundo.</summary>
		[ConRecursosFact]
		public void LaCeldaDeSalidaEsLaDelExe()
		{
			var raiz = new DirectoryInfo(System.AppContext.BaseDirectory);
			while (!File.Exists(Path.Combine(raiz.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam")))
				raiz = raiz.Parent;
			var mundo = new Partida(Escenario.Leer(Path.Combine(raiz.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam"))).Mundo;
			var casos = JsonSerializer.Deserialize<Caso[]>(File.ReadAllText(Path.Combine(raiz.FullName, "motor-pruebas", "datos", "edificio-salidas.json")));
			Assert.NotEmpty(casos);
			// las cuatro funciones de la vslot (común, astillero, aeródromo, HQ) y salidas que dan la vuelta al mundo
			Assert.Equal(4, casos.Select(c => c.funcion).Distinct().Count());
			Assert.Contains(casos, c => (c.salida & 0xff) < c.celda[0]);
			foreach (var c in casos)
			{
				var e = new Unidades.Edificio(c.tipo, c.celda[0], c.celda[1]) { Variante = c.variante };
				Assert.True(e.Salida(mundo) == c.salida, $"tipo {c.tipo} variante {c.variante} en ({c.celda[0]},{c.celda[1]}): exe {c.salida:x4} remake {e.Salida(mundo):x4}");
			}
		}
	}
}
