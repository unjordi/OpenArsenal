using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Presentacion.Vista;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Vista
{
	// Orden de dibujo contra el exe: datos/orden.json lo genera `herramientas/vista-capas.py <exe> orden` (objetos al azar insertados con
	// FUN_0046fada en las listas de FUN_00468dc3 y dibujados por FUN_004690b8; el gancho de la vslot 0x18 anota el orden).
	public class OrdenDeDibujoTests
	{
		sealed record Caso(int[][] objetos, int[] orden);

		static Caso[] Casos() => JsonSerializer.Deserialize<Caso[]>(File.ReadAllText(Path.Combine(System.AppContext.BaseDirectory, "Vista", "datos", "orden.json")));

		static int[] Remake(Caso c) => OrdenDeDibujo.Ordenar(c.objetos.Select(o => (o[0], o[1])).ToArray()).ToArray();

		[Fact]
		public void LosObjetosSeDibujanEnElOrdenDelExe()
		{
			var casos = Casos();
			Assert.NotEmpty(casos);
			foreach (var c in casos)
			{
				Assert.Equal(c.orden, Remake(c));
			}
		}

		sealed record Objeto(string clase, int tipo, int capa);

		[Fact]
		public void CadaTipoNaceEnLaCapaDelExe()
		{
			// datos/objetos.json: `vista-capas.py <exe> objetos` (byte +9 de cada unidad 0–54 y edificio 0–14 tras su fábrica real)
			var o = JsonSerializer.Deserialize<Objeto[]>(File.ReadAllText(Path.Combine(System.AppContext.BaseDirectory, "Vista", "datos", "objetos.json")));
			Assert.NotEmpty(o);
			Assert.Equal(3, o.Select(x => x.capa).Distinct().Count());
			foreach (var x in o)
				Assert.Equal(x.capa, x.clase == "U" ? OrdenDeDibujo.CapaUnidad(x.tipo) : OrdenDeDibujo.CapaEdificio);
		}

		// datos/orden-alta.json: `vista-capas.py <exe> orden-alta … --casos 20 --semilla 15` (un tercio de los objetos entra con la alta
		// genérica FUN_00468e5d —tercer campo 1— y el resto con FUN_0046fada)
		[Fact]
		public void LaAltaGenericaEntraDetrasDelUltimoQueEntroASuLista()
		{
			var casos = JsonSerializer.Deserialize<Caso[]>(File.ReadAllText(Path.Combine(System.AppContext.BaseDirectory, "Vista", "datos", "orden-alta.json")));
			Assert.NotEmpty(casos);
			// el caso que separa «detrás del cursor» de «al final»: una alta que no queda última de su lista
			Assert.Contains(casos, c => c.objetos.Select((o, i) => (o, i)).Any(x => x.o[2] == 1 &&
				c.orden.Where(j => c.objetos[j][0] == x.o[0]).Last() != x.i));
			foreach (var c in casos)
				Assert.Equal(c.orden, OrdenDeDibujo.Ordenar(c.objetos.Select(o => (o[0], o[1], o[2] == 1)).ToArray()));
		}

		sealed record CasoMapa(int[][] objetos, int[] orden, int[][] puestos, int[][] elige);

		// datos/orden-mapa.json: `vista-capas.py <exe> orden-mapa … --casos 20 --semilla 16` (como orden-alta, y una parte entra por la alta de
		// la capa del mapa FUN_0043ed2d —tercer campo 2— con DAT_004d66e8 = su y y DAT_004d6720 al azar; "puestos" = [índice, x, y, centro]).
		/// <summary>La capa del mapa entra a su lista con la alta genérica en el centro y el borde de abajo de la vista, como el exe.</summary>
		[Fact]
		public void LaCapaDelMapaEntraConLaAltaGenericaEnElBordeDeAbajo()
		{
			var casos = JsonSerializer.Deserialize<CasoMapa[]>(File.ReadAllText(Path.Combine(System.AppContext.BaseDirectory, "Vista", "datos", "orden-mapa.json")));
			Assert.True(casos.Sum(c => c.puestos.Length) > 50);
			foreach (var c in casos)
			{
				var objetos = c.objetos.Select((o, i) =>
				{
					if (o[2] != 2)
						return (o[0], o[1], o[2] == 1);
					var p = c.puestos.Single(x => x[0] == i);
					var (x, y, alta) = OrdenDeDibujo.AltaDeCapa(p[3], o[1]);
					Assert.Equal((p[1], p[2]), (x, y));
					return (o[0], y, alta);
				}).ToArray();
				Assert.Equal(c.orden, OrdenDeDibujo.Ordenar(objetos));
			}
		}
	}
}
