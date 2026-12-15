using System.Collections.Generic;
using OpenArsenal.Logica;
using OpenArsenal.Logica.Edificios;
using Xunit;

namespace OpenArsenal.Logica.Tests
{
	public class ParteAnimadaTests
	{
		[Fact]
		public void PasoCuadro()
		{
			int c = 2320, b = 0;
			ParteAnimada.PasoCuadro(ref c, ref b, 2306, 10, 3);      // 2320 > 2316: baja
			Assert.Equal(2319, c);
			c = 2316;
			ParteAnimada.PasoCuadro(ref c, ref b, 2306, 10, 3);      // en el tope, sin bandera 1: vuelve a base + inicio
			Assert.Equal(2309, c);
			c = 2310; b = 0x83;
			ParteAnimada.PasoCuadro(ref c, ref b, 2306, 10, 3);      // con bandera 1: sube y apaga la 2
			Assert.Equal((2311, 0x81), (c, b));
			c = 2310; b = 0x01;
			ParteAnimada.PasoCuadro(ref c, ref b, 2306, 10, 3);      // la bandera que manda es la 1 (no la 2)
			Assert.Equal((2311, 0x01), (c, b));
			c = 2330; b = 0;
			ParteAnimada.PasoCuadro(ref c, ref b, 2306, 0x110, 3);    // tope es un byte (0x10): 2330 > 2322 → baja
			Assert.Equal(2329, c);
		}

		sealed class Fijo : IAzar { readonly int v; public Fijo(int v) { this.v = v; } public int Siguiente(int max) { Assert.Equal(10, max); return v; } }

		[Fact]
		public void MinaAnimaCadaDiezMasAzarYSuenaEnQuince()
		{
			var c = 0;
			var pasos = new List<ParteAnimada.PasoMina>();
			for (var t = 0; t < 19; t++)
				pasos.Add(ParteAnimada.Mina(ref c, new Fijo(7)));
			Assert.Equal(ParteAnimada.PasoMina.Animar, pasos[0]);           // cuenta = 17
			Assert.Equal(ParteAnimada.PasoMina.Sonar, pasos[3]);            // 17, 16 → en 15 suena
			Assert.Equal(1, pasos.FindAll(p => p == ParteAnimada.PasoMina.Sonar).Count);
			Assert.Equal(ParteAnimada.PasoMina.Animar, pasos[18]);          // 17 ticks después vuelve a animar
			c = 0;
			ParteAnimada.Mina(ref c, new Fijo(0));
			Assert.Equal(10, c);
		}

		[Fact]
		public void AlTerminarUnEncargo()
		{
			var b = 0x21;
			Assert.Equal(ParteAnimada.FinEncargo.Termina, ParteAnimada.AlTerminarEncargo(false, 1, ref b, 5, out var parte));
			Assert.Equal((0x3c, 0x01), (parte, b));
			b = 0x20;
			Assert.Equal(ParteAnimada.FinEncargo.TerminaYArranca, ParteAnimada.AlTerminarEncargo(false, 9, ref b, 0xff, out parte));
			Assert.Equal((0x80, 0), (parte, b));
			Assert.Equal(ParteAnimada.FinEncargo.TerminaYArranca, ParteAnimada.AlTerminarEncargo(false, 4, ref b, 0x1ff, out parte));   // byte
			Assert.Equal(0x4b, parte);
			Assert.Equal(ParteAnimada.FinEncargo.Termina, ParteAnimada.AlTerminarEncargo(false, 0, ref b, 0, out parte));
			Assert.Equal(-1, parte);   // House: sin parte
			b = 0x20;
			Assert.Equal(ParteAnimada.FinEncargo.Nada, ParteAnimada.AlTerminarEncargo(true, 1, ref b, 0xff, out parte));
			Assert.Equal((-1, 0x20), (parte, b));
		}

		[Fact]
		public void DemolerMinaRestauraLaZonaDespues()
		{
			var orden = new List<string>();
			ParteAnimada.DemolerMina(() => orden.Add("demoler"), () => orden.Add("zona"));
			Assert.Equal(new[] { "demoler", "zona" }, orden);
		}
	}
}
