using System.Linq;
using OpenArsenal.Motor.Infra;
using Xunit;

namespace OpenArsenal.Motor.Tests
{
	// Lectura de textos (Infra.Texto) y el historial de 100 con lo que mide el exe (diferencial/prueba_adf.py, escrituras: token, numero,
	// historial): el '\n' no corta un token; el número consume la '}' pero no el 0.
	public class TextoTests
	{
		static byte[] B(string s) => System.Text.Encoding.Latin1.GetBytes(s);

		[Fact]
		public void ComoElExe()
		{
			var i = 0;
			Assert.Equal("ab12", Texto.Token(B("a\nb12 x"), ref i));
			Assert.Equal(5, i);
			i = 0;
			Assert.Equal(12, Texto.Numero(B("a1x2}y"), ref i, out var t, 2));
			Assert.Equal(("a", 5), (t, i));
			i = 0;
			Assert.Equal(0, Texto.Numero(B("\r"), ref i, out t, 40));
			Assert.Equal(("\r", 1), (t, i));   // el 0 final no se consume
			// FUN_00472112 (strcmp < 0) por bytes sin signo, el más corto es menor
			Assert.True(Texto.Menor("ab", "b") && Texto.Menor("ab", "abc") && Texto.Menor("a", "\u00e1"));
			Assert.False(Texto.Menor("b", "ab") || Texto.Menor("abc", "abc") || Texto.Menor("abc", "ab"));
			var h = new HistorialTextos();
			foreach (var k in Enumerable.Range(0, 101))
				h.Agregar("t" + k);
			Assert.Equal(100, h.Elementos.Count);
			Assert.Equal(("t100", "t1"), (h.Elementos[0], h.Elementos[^1]));
		}
	}
}
