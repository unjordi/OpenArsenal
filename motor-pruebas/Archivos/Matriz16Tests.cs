using OpenArsenal.Motor.Infra;
using Xunit;

namespace OpenArsenal.Motor.Tests
{
	// Banco modulo-motor/archivos. Matriz de u16 (FUN_00430c09, FUN_00430c4e, FUN_00430c6c) comparada con el exe por `prueba_adf.py`
	// (escrituras: matriz): medidas con abs.
	public class Matriz16Tests
	{
		[Fact]
		public void ComoElExe()
		{
			var m = new Matriz16();
			m.Crear(-3, 2, 7);
			Assert.Equal((3, 2, 6), (m.Ancho, m.Alto, m.Datos.Length));
			Assert.All(m.Datos, v => Assert.Equal(7, v));
			m.Soltar();
			Assert.Equal((0, 0, 0), (m.Ancho, m.Alto, m.Datos.Length));
		}
	}
}
