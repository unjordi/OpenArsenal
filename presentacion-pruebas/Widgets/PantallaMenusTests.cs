using OpenArsenal.Presentacion.Widgets;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Widgets;

/// <summary>Quien abre la intro o los menús con una ventana mayor que 640 × 480 los ve escalados hasta caber (la misma escala en los dos ejes), centrados, con
/// franjas negras en el eje largo y el cursor recorriendo toda la ventana.</summary>
public class PantallaMenusTests
{
	[Theory]
	[InlineData(1920, 1080, 853, 480, 2.25f, 106, 0)]
	[InlineData(1280, 1024, 640, 512, 2f, 0, 16)]
	[InlineData(3152, 1960, 772, 480, 4.0833335f, 66, 0)]
	[InlineData(800, 600, 640, 480, 1.25f, 0, 0)]
	[InlineData(640, 480, 640, 480, 1f, 0, 0)]
	public void LosMenusLlenanLaVentanaSinDeformarse(int w, int h, int lw, int lh, float escala, int ox, int oy)
	{
		var p = PantallaMenus.De(w, h);
		Assert.Equal((lw, lh, ox, oy), (p.Ancho, p.Alto, p.OrigenX, p.OrigenY));
		Assert.Equal(escala, p.Escala, 4);
		Assert.True(PantallaMenus.AnchoExe * p.Escala <= w + 0.5f && PantallaMenus.AltoExe * p.Escala <= h + 0.5f);   // los 640 × 480 caben enteros
		Assert.True(System.Math.Abs(PantallaMenus.AnchoExe * p.Escala - w) < 1 || System.Math.Abs(PantallaMenus.AltoExe * p.Escala - h) < 1);   // y tocan dos bordes
	}

	[Theory]
	[InlineData(1920, 1080)]
	[InlineData(1280, 1024)]
	[InlineData(3152, 1960)]
	public void ElCursorLlegaALasCuatroEsquinasDeLaVentana(int w, int h)
	{
		var p = PantallaMenus.De(w, h);
		Assert.Equal(((short)-p.OrigenX, (short)-p.OrigenY), p.AlExe(0, 0));
		Assert.Equal(((short)(p.Ancho - p.OrigenX - 1), (short)(p.Alto - p.OrigenY - 1)), p.AlExe(p.Ancho - 1, p.Alto - 1));
	}

	[Fact]
	public void LosPanelesDelExeQuedanCentradosYSusBotonesRespondenEnSuSitio()
	{
		var p = PantallaMenus.De(1920, 1080);
		Assert.Equal(((short)320, (short)240), p.AlExe(p.OrigenX + 320, p.OrigenY + 240));
		Assert.Equal(((short)0, (short)0), p.AlExe(p.OrigenX, p.OrigenY));
		Assert.Equal(((short)639, (short)479), p.AlExe(p.OrigenX + 639, p.OrigenY + 479));
	}

	/// <summary>Con la ventana más ancha, el periscopio queda a la izquierda del panel del exe (x negativas): en los menús del remake el ratón lo toca allí;
	/// con la comparación sin signo del exe no lo tocaría.</summary>
	[Theory]
	[InlineData(true, true)]
	[InlineData(false, false)]
	public void UnWidgetALaIzquierdaDelPanelDelExeSeToca(bool conSigno, bool toca)
	{
		var ui = new Interfaz { RatonConSigno = conSigno };
		var w = new Win(ui, 7, -100, 20, 50, 30, 0, 0, 6, 1, 2, 3, 4, 5, 6);
		(ui.Raton.X, ui.Raton.Y) = (-80, 30);
		Assert.Equal(toca, w.Tocar() == w);
		(ui.Raton.X, ui.Raton.Y) = (10, 30);   // fuera del widget: ninguno lo toca
		Assert.Null(w.Tocar());
	}

	/// <summary>En los menús del remake el ratón llega a toda la ventana, también a la izquierda y arriba del panel del exe (x/y negativas); el del exe se
	/// recorta a 0.</summary>
	[Theory]
	[InlineData(true, -50, -20)]
	[InlineData(false, 0, 0)]
	public void ElRatonSaleDelPanelDelExe(bool conSigno, int x, int y)
	{
		var r = new Raton { ConSigno = conSigno, Palabra = 0x400, CrudoX = -50, CrudoY = -20 };
		r.Leer();
		Assert.Equal(((short)x, (short)y), (r.X, r.Y));
		r.CrudoX = 900;   // a la derecha tampoco hay tope
		r.Leer();
		Assert.Equal((short)900, r.X);
	}
}
