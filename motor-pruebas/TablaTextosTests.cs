using System.Collections.Generic;
using System.IO;
using System.Text;
using OpenArsenal.Motor.Infra;
using Xunit;

namespace OpenArsenal.Motor.Tests
{
	// Tabla de textos de un archivo (FUN_0044309b), regla medida contra el exe (prueba_adf.py, escrituras: textos).
	public class TablaTextosTests
	{
		static System.Func<string, byte[]> Disco(Dictionary<string, byte[]> d) => r => d.TryGetValue(r, out var b) ? b : null;

		[Fact]
		public void LasAlmohadillasSonSaltosLaPrimeraLineaQuedaVaciaYLasLargasSeParten()
		{
			var largo = new string('x', 1500);
			var t = TablaTextos.Cargar("help.eng", "", Disco(new() { ["help.eng"] = Encoding.Latin1.GetBytes("titulo\na#b\r\n" + largo) }), null);
			Assert.Equal("help.eng", t.Nombre);
			Assert.Equal(new[] { "", "a\rb", new string('x', 999), new string('x', 500) }, t.Lineas);
		}

		[Fact]
		public void UnArchivoQueNoEstaEsElErrorFatalDelExe() =>
			Assert.Throws<InvalidDataException>(() => TablaTextos.Cargar("help.eng", "", Disco(new()), null));
	}
}
