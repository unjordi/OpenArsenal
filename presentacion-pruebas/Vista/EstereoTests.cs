using System.IO;
using System.Text.Json;
using OpenArsenal.Presentacion.Vista;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Vista
{
	// Volumen estéreo contra el exe: datos/estereo.json lo genera `herramientas/sonido-exe.py <exe> estereo` (FUN_0047b05d con cámara, mundo,
	// celda y volumen al azar; la mitad sin radio).
	public class EstereoTests
	{
		sealed record Caso(int ancho, int alto, int f0, int c0, int c1, int filas, int tercio, int radio2, int[] def, int celda, int volumen, int izq, int der);

		[Fact]
		public void ElVolumenDeCadaLadoEsElDelExe()
		{
			var casos = JsonSerializer.Deserialize<Caso[]>(File.ReadAllText(Path.Combine(System.AppContext.BaseDirectory, "Vista", "datos", "estereo.json")));
			Assert.Contains(casos, c => c.radio2 == 0);   // la mitad sin radio
			Assert.NotEmpty(casos);
			var oidos = 0;
			foreach (var c in casos)
			{
				var r = Estereo.Volumen(c.celda, c.volumen, c.ancho, c.alto, c.f0, c.c0, c.c1, c.filas, c.tercio, c.radio2, (c.def[0], c.def[1]));
				Assert.Equal((c.izq, c.der), r);
				if (c.radio2 > 0 && (c.izq > 0 || c.der > 0))
					oidos++;
			}

			Assert.True(oidos > 100);   // casos con la celda dentro del radio de algún oído
		}
	}
}
