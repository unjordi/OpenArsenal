using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Presentacion.Vista;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Vista
{
	// Rótulo del portaaviones contra el exe: datos/portaaviones.json lo genera `herramientas/vista-capas.py <exe> portaaviones … --casos 60
	// --semilla 11` (la unidad 26 de la fábrica con su vslot 0x2b0 sustituida por la cuenta del caso; dueño, jugador local y banderas al
	// azar; color blanco marcado 0x3988).
	public class PortaavionesTests
	{
		sealed record Caso(int x, int y, int color, int local, uint banderas, int a_bordo, JsonElement[][] textos);

		[Fact]
		public void ElPortaavionesDelJugadorLocalRotulaSusAvionesComoElExe()
		{
			var casos = JsonSerializer.Deserialize<Caso[]>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Vista", "datos", "portaaviones.json")));
			Assert.Contains(casos, c => c.textos.Length == 1);
			Assert.Contains(casos, c => c.color == c.local && c.textos.Length == 0);   // local con +0x30 & 0x40: sin rótulo
			Assert.Contains(casos, c => c.color != c.local);
			Assert.Contains(casos, c => c.color == c.local && c.textos.Length == 1 && (c.banderas & 1) != 0);   // seleccionado: rótulo igual
			foreach (var c in casos)
			{
				var r = VistaUnidad.RotuloPortaaviones(c.x, c.y, c.color, c.local, c.banderas, c.a_bordo);
				var remake = r is { } t ? new[] { $"{t.X} {t.Y} {t.Texto} {0x3988} {VistaUnidad.RotuloAlineacion} {VistaUnidad.RotuloFuente}" } : Array.Empty<string>();
				Assert.Equal(c.textos.Select(l => string.Join(" ", l.Select(v => v.ValueKind == JsonValueKind.String ? v.GetString() : v.ToString()))), remake);
			}
		}
	}
}
