using System.Collections.Generic;
using OpenArsenal.Presentacion.Sala;
using OpenArsenal.Presentacion.Widgets;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Sala;

/// <summary>Las imágenes de una carta caen donde las pone el exe (FUN_00464805): el retrato ({ia}, {jail}, {ip}) con su esquina en el cursor del texto
/// aunque el cuadro traiga punto caliente, y la imagen de la unidad ({device}) centrada en el ancho de la carta.</summary>
public class DocumentoImagenesTests
{
	static readonly Fuentes LasFuentes = Fuentes.Cargar(Recursos.ArsFonts());

	sealed class Registra : IPintor
	{
		public readonly List<string> Ops = new();
		public (int X, int Y) Caliente;
		public (int X, int Y) PuntoCaliente(int banco, int cuadro) => Caliente;
		public void SpriteEscalado(int banco, int cuadro, int x, int y, byte escala, byte modo) => Ops.Add($"e {banco} {cuadro} {x + Caliente.X * escala / 100} {y + Caliente.Y * escala / 100} {escala}");   // donde cae la esquina: x + hot · escala / 100
		public void Sprite(int i, int x, int y, byte m) => Ops.Add($"s {i} {x} {y}");
		public void Horizontal(int x0, int y, int x1, uint c) { }
		public void Vertical(int x, int y0, int y1, uint c) { }
		public void Rectangulo(int x0, int y0, int x1, int y1, uint c) { }
		public void Restaurar(int x0, int y0, int x1, int y1) { }
		public void Texto(int x, int y, string t, byte f, uint c, byte m) { }
		public void TextoBoton(int x, int y, string t, uint c, byte m, byte f) { }
		public void TextoSombra(int x, int y, string t, uint c, byte m, byte f, uint k) { }
		public void TextoAlineado(int x, int y, string t, uint c, byte a, byte f) { }
		public void TextoMultilinea(int x, int y, int w, string t, byte f, uint c, byte a, bool k) { }
		public void SpriteRaton(int i, int x, int y, byte m) { }
	}

	static DocumentoWin Carta(string texto, short x, short y, short ancho)
	{
		var ui = new Interfaz { Fuentes = LasFuentes, CaracteresDocumento = 0x7fff };
		var d = new DocumentoWin(ui, "carta", ancho, 0xb, 0, 0) { TextoDocumento = texto };
		new ScrollPanel(ui, 0x15, 0, 0, 600, 400, 0, 0, true).Agregar(d);
		(d.X0, d.Y0, d.X1, d.Y1) = (x, y, (short)(x + ancho - 1), (short)(y - 1));
		return d;
	}

	/// <summary>Un retrato con punto caliente (−88, −111) queda con su esquina en (x, y) del texto, no centrado en él: lo que el exe resta antes de dibujar.</summary>
	[ConRecursosTheory]
	[InlineData(-88, -111)]
	[InlineData(0, 0)]
	[InlineData(-90, -113)]
	public void ElRetratoQuedaConSuEsquinaEnElCursorDelTexto(int hx, int hy)
	{
		var p = new Registra { Caliente = (hx, hy) };
		Carta("{ia6}", 179, 50, 300).Dibujar(p);
		Assert.Equal(new[] { "e 1 54 179 50 50" }, p.Ops);
	}

	[ConRecursosFact]
	public void LaImagenDeLaUnidadVaCentradaEnLaCarta()
	{
		var p = new Registra();
		var d = Carta("{center}{device8}", 100, 40, 300);
		d.Datos.ImagenDeUnidad = t => 230 + t;
		d.Dibujar(p);
		Assert.Equal(new[] { "s 238 250 40" }, p.Ops);
	}
}
