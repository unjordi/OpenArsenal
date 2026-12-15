using System.Collections.Generic;
using OpenArsenal.Motor.Infra;
using Xunit;

namespace OpenArsenal.Motor.Tests
{
	// Banco modulo-motor/archivos. Conjunto de bits del exe (Infra.Conjunto32: FUN_00454516, FUN_00454539, FUN_0045443e, FUN_004544f2,
	// FUN_004544b5, FUN_0045458a, FUN_004545b6) comparado con el diferencial `prueba_adf.py` (escrituras: conjunto). «Contiene» no revisa más
	// allá de sus palabras ni los negativos.
	public class Conjunto32Tests
	{
		[Fact]
		public void ComoElExe()
		{
			var a = new Conjunto32(2);
			var b = new Conjunto32(2);
			b.Palabras[1] = 0x10;
			a.Alta(36);
			a.Alta(3);
			Assert.True(a.Contiene(36) && !a.Contiene(-1) && !a.Contiene(64) && !a.Contiene(4));
			var c = new Conjunto32(1);
			c.Alta(0);
			Assert.True(c.Contiene(0));   // la posición 0 cuenta (FUN_0045443e: -1 < i)
			Assert.False(a.Disjunto(b));
			var d = new Conjunto32(2);
			d.Alta(0);
			Assert.True(d.Disjunto(b));   // sin bits en común sí es disjunto
			a.Quitar(3);
			Assert.Equal(new uint[] { 0, 0x10 }, a.Palabras);
			a.Intersecar(new Conjunto32(2));
			Assert.True(a.Vacio);
			a.Copiar(b);
			Assert.Equal(new uint[] { 0, 0x10 }, a.Palabras);
			// FUN_00454423 con un archivo más corto que las palabras: lo que no alcanza queda como estaba; FUN_004543ed vacía
			var fs = new System.Collections.Generic.Dictionary<string, byte[]> { ["c.dat"] = new byte[] { 0x01, 0, 0, 0 } };
			a.Palabras[0] = 7;
			a.Leer(ArchivoAdf.Abrir("c.dat", "", r => fs.GetValueOrDefault(r), null));
			Assert.Equal(new uint[] { 1, 0x10 }, a.Palabras);
			a.Vaciar();
			Assert.True(a.Vacio);
			a.Reiniciar(3);
			Assert.Equal(new uint[3], a.Palabras);   // FUN_004543c3: tres palabras en 0
			var p = new Pila16(2);
			p.Apilar(5);
			p.Apilar(6);
			p.Apilar(7);   // llena (cima = capacidad − 1): no entra
			Assert.Equal((1, 5, 6), (p.Cima, p.Elementos[0], p.Elementos[1]));
			p.Reiniciar();
			Assert.Equal(-1, p.Cima);
		}
	}
}
