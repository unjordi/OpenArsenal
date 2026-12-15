using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Presentacion.EditorDelMapa;
using OpenArsenal.Presentacion.SeleccionDelJugador;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.SeleccionDelJugador
{
	// datos/ruta-guardar.json: `seleccion-exe.py ruta-guardar … --casos 300 --semilla 5`: FUN_00475a6a real (¿se puede guardar?, y la ruta DAT_004d35de que arma
	// sprintf con «%s.%s») con el nombre de la partida y las opciones al azar. El remake: AccionesEditor.PuedeGuardar.
	public class RutaGuardarTests
	{
		sealed record Caso(string nombre, int opciones, int puede, string ruta);

		sealed record Datos(Caso[] casos);

		/// <summary>Con nombre de partida y fuera del editor con los rangos se puede guardar y la ruta es el nombre y su extensión (map en el editor, gam fuera); sin nombre,
		/// o en el editor con los rangos, no.</summary>
		[Fact]
		public void LaRutaDeGuardadoEsLaDelExe()
		{
			var d = JsonSerializer.Deserialize<Datos>(File.ReadAllText(Path.Combine(System.AppContext.BaseDirectory, "Seleccion", "datos", "ruta-guardar.json")));
			Assert.NotEmpty(d.casos);
			Assert.Contains(d.casos, c => c.puede == 1 && c.ruta.EndsWith(".map"));
			Assert.Contains(d.casos, c => c.puede == 1 && c.ruta.EndsWith(".gam"));
			Assert.Contains(d.casos, c => c.puede == 0 && c.nombre != "");   // el editor con los rangos
			Assert.Contains(d.casos, c => c.puede == 0 && c.nombre == "");
			for (var n = 0; n < d.casos.Length; n++)
			{
				var c = d.casos[n];
				var a = new AccionesEditor(new GruposDeControl { Editor = (c.opciones & 8) != 0 })
				{
					Nombre = c.nombre, PartidaActiva = c.nombre != "", Rangos = (c.opciones & 0x20) != 0,
				};
				Assert.True(c.puede == (a.PuedeGuardar() ? 1 : 0), $"caso {n} ({c.nombre}, 0x{c.opciones:x}): exe {c.puede}");
				if (c.puede == 1)
					Assert.Equal(c.ruta, a.Ruta);
			}
		}
	}
}
