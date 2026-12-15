using OpenArsenal.Logica.Unidades;
using Xunit;

public class EstadoObjetoTests
{
	[Fact]
	public void Banderas_EnLasDosPalabras_YPasarRecuentoLasCorre()
	{
		var e = new EstadoObjeto();
		e.Poner(0x200);
		Assert.Equal((0x200, 0x200), ((int)e.Actual, (int)e.Anterior));
		e.PasarRecuento();
		Assert.Equal((0, 0x200), ((int)e.Actual, (int)e.Anterior));
		Assert.True(e.Tiene(0x200));
		e.PasarRecuento();
		Assert.False(e.Tiene(0x200));                // si nadie la vuelve a poner, se borra al recuento siguiente
		e.Poner(0x600); e.Quitar(0x200);
		Assert.Equal((0x400, 0x400), ((int)e.Actual, (int)e.Anterior));
	}

	[Fact]
	public void Contador_TopeQuinceYElAnteriorGuardaElMaximo()
	{
		var e = new EstadoObjeto();
		for (var k = 0; k < 20; k++) e.Subir();
		Assert.Equal((15, 15), (e.Actual & 0xf, e.Anterior & 0xf));
		e.PasarRecuento();                             // actual 0, anterior 15
		e.Subir();
		Assert.Equal((1, 15), (e.Actual & 0xf, e.Anterior & 0xf));   // el anterior no baja ni sube: ya es mayor
		e.Bajar(); e.Bajar();
		Assert.Equal((0, 13), (e.Actual & 0xf, e.Anterior & 0xf));   // cada palabra baja sola y sin pasar de 0
	}
}
