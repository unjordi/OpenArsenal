using OpenArsenal.Motor.Infra;
using Xunit;

namespace OpenArsenal.Motor.Tests
{
	// Cola de celdas visitadas del buscador (FUN_0043165a con la envoltura FUN_00431164) como en el exe (prueba_adf.py, escrituras: celdas).
	public class ColaCeldasTests
	{
		[Fact]
		public void ComoElExe()
		{
			var c = new ColaCeldas();
			c.Agregar(-1, 5, 7, 64, 64);    // envuelve a 63
			c.Agregar(63, 69, 8, 64, 64);   // y 69 → 5: misma celda, no entra
			c.Agregar(64, 0, 9, 64, 64);    // x = ancho → 0
			c.Agregar(1, 0, 10, 64, 64);    // la celda vecina comparte palabra de bits con (0, 0) pero no bit: entra
			Assert.Equal(3, c.Cuenta);
			Assert.Equal(((byte)63, (byte)5, 7u), c.Celdas[0]);
			Assert.Equal(((byte)0, (byte)0, 9u), c.Celdas[1]);
			Assert.Equal(((byte)1, (byte)0, 10u), c.Celdas[2]);
			Assert.Equal(0, c.Cursor);
		}
	}
}
