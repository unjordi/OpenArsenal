using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Presentacion.Vista;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Vista
{
	// datos/alcance-unidad.json: `vista-capas.py <exe> alcance-unidad … --casos 400 --semilla 3` (la vslot 0x304 de unidades de los 55
	// tipos con banderas y punto al azar; arma 0xb0 y 0x8c reales; la base del posado, un aeródromo en una celda al azar, un portaaviones
	// —con el u32 que hay en la dirección de su tabla +0x4c y ESP al entrar a la 0x304— o ninguna).
	public class AlcanceUnidadTests
	{
		sealed record Caso(int tipo, uint banderas, int[] punto, int arma, int muestra, int[] @base, long[] base_unidad, int[] mundo, int[][] llamadas);

		/// <summary>El foco pide el cuadro del alcance donde y con el arma que lo pide el exe: la unidad en su punto si su clase lo muestra y
		/// tiene arma; el avión posado en el centro de su base si la tiene.</summary>
		[Fact]
		public void ElFocoPideElAlcanceComoElExe()
		{
			var casos = JsonSerializer.Deserialize<Caso[]>(File.ReadAllText(Path.Combine(System.AppContext.BaseDirectory, "Vista", "datos", "alcance-unidad.json")));
			Assert.True(casos.Count(c => c.llamadas.Length > 0 && c.@base == null && c.base_unidad == null) > 50 && casos.Count(c => c.@base != null) > 30
				&& casos.Count(c => c.base_unidad != null) > 30 && casos.Count(c => c.llamadas.Length == 0) > 50);
			foreach (var c in casos)
			{
				var arma = Motor.Unidades.Unidad.Arma(c.tipo, (int)c.banderas);
				Assert.Equal(c.arma, arma);
				Assert.Equal(c.muestra, Motor.Datos.Vslots.UnidadMuestraAlcance[c.tipo]);
				Alcance.BasePosado b = c.@base is { } e ? new Alcance.BaseEdificio(e[0], e[1], e[2])
					: c.base_unidad is { } u ? new Alcance.BasePortaaviones((uint)u[1], (uint)u[2]) : null;
				var punto = c.tipo is >= 29 and <= 38
					? Alcance.DePosado(arma, b, c.mundo[0], c.mundo[1])
					: Alcance.DeUnidad(arma, Motor.Datos.Vslots.UnidadMuestraAlcance[c.tipo] != 0, c.punto[0], c.punto[1]) is { } q ? (q.X, q.Y, arma) : null;
				var esperado = punto is { } p ? new[] { new[] { p.X, p.Y, p.Arma } } : System.Array.Empty<int[]>();
				Assert.True(esperado.Length == c.llamadas.Length && esperado.Zip(c.llamadas).All(z => z.First.SequenceEqual(z.Second)),
					$"tipo {c.tipo}: exe [{string.Join(";", c.llamadas.Select(l => string.Join(",", l)))}] · remake [{string.Join(";", esperado.Select(l => string.Join(",", l)))}]");
			}
		}
	}
}
