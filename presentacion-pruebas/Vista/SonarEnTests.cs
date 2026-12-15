using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Presentacion.Vista;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Vista
{
	// FUN_0047b19e contra el exe: datos/sonar-en.json lo genera `herramientas/sonido-exe.py <exe> sonar-en` (la función real con FUN_0047b05d real;
	// lo que manda a FUN_0046b0c1: id, volumen izquierdo, derecho, espera 0 y extra).
	public class SonarEnTests
	{
		[Fact]
		public void ElSonidoEnUnaCeldaLlegaAlMezcladorConElVolumenDeCadaOido()
		{
			var casos = JsonDocument.Parse(File.ReadAllText(Path.Combine(System.AppContext.BaseDirectory, "Vista", "datos", "sonar-en.json"))).RootElement
				.EnumerateArray().ToArray();
			int oidos = 0, mudos = 0;
			foreach (var c in casos)
			{
				int G(string n) => c.GetProperty(n).GetInt32();
				var (izq, der) = Estereo.Volumen(G("celda"), G("volumen"), G("ancho"), G("alto"), G("f0"), G("c0"), G("c1"), G("filas"), G("tercio"),
					G("radio2"), (c.GetProperty("def")[0].GetInt32(), c.GetProperty("def")[1].GetInt32()));
				var a = c.GetProperty("args").EnumerateArray().Select(v => v.GetInt32()).ToArray();
				Assert.Equal(new[] { G("id"), izq & 0xff, der & 0xff, 0, G("extra") }, a);
				if (izq > 0 || der > 0) oidos++; else mudos++;
			}
			Assert.True(oidos > 100 && mudos > 100, $"{oidos} {mudos}");
		}
	}
}
