using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Presentacion.Sala;
using OpenArsenal.Presentacion.Widgets;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Sala;

/// <summary>La máquina de escribir de una carta contra el exe: Sala/datos/documento-escribe.json lo vuelca herramientas/sala-exe.py
/// documento-escribe (el documento real FUN_00464e12 con su maqueta FUN_00464805, en una lista, cuadro a cuadro desde DAT_004c43b8 = −1,
/// con cuadros animados e intermitencia al azar).</summary>
public class DocumentoEscribeTests
{
	static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Sala", "datos", "documento-escribe.json"))).RootElement;
	static readonly Fuentes LasFuentes = Fuentes.Cargar(Recursos.ArsFonts());

	sealed class Cuenta : IPintor
	{
		public int Caracteres;
		public readonly List<string> Rects = new();
		public void Horizontal(int x0, int y, int x1, uint c) { }
		public void Vertical(int x, int y0, int y1, uint c) { }
		public void Rectangulo(int x0, int y0, int x1, int y1, uint c) => Rects.Add($"{x0} {y0} {x1} {y1} {c}");
		public void Restaurar(int x0, int y0, int x1, int y1) { }
		public void Texto(int x, int y, string t, byte f, uint c, byte m) => Caracteres += t.Length;
		public void TextoBoton(int x, int y, string t, uint c, byte m, byte f) { }
		public void Sprite(int i, int x, int y, byte m) { }
		public void TextoSombra(int x, int y, string t, uint c, byte m, byte f, uint k) { }
		public void TextoAlineado(int x, int y, string t, uint c, byte a, byte f) { }
		public void TextoMultilinea(int x, int y, int w, string t, byte f, uint c, byte a, bool k) { }
		public void SpriteRaton(int i, int x, int y, byte m) { }
	}

	/// <summary>Al abrir una carta animada el texto está en blanco y en cada cuadro animado aparece un carácter más (en los que no animan se
	/// queda igual); al llegar a un {pause} se detiene 0x28 cuadros animados, al llegar a un {blup} suena, y con la intermitencia se ve el
	/// cursor tras lo escrito: cuadro a cuadro como el exe.</summary>
	[ConRecursosFact]
	public void UnaCartaAnimadaSeEscribeComoEnElExe()
	{
		uint gris = (uint)Datos.GetProperty("colores").GetProperty("gris_oscuro").GetInt64();
		int pausas = 0, blups = 0, cursores = 0, cuadros = 0;
		foreach (var c in Datos.GetProperty("casos").EnumerateArray())
		{
			var ui = new Interfaz { Fuentes = LasFuentes, GrisOscuro = gris, CaracteresDocumento = -1, EsperaDocumento = 0 };
			short x = (short)c.GetProperty("x").GetInt32(), y = (short)c.GetProperty("y").GetInt32();
			short ancho = (short)c.GetProperty("ancho").GetInt32();
			var d = new DocumentoWin(ui, "carta", ancho, 0xb, 0, 0) { TextoDocumento = c.GetProperty("texto").GetString() };
			new ScrollPanel(ui, 0x15, 0, 0, 600, 400, 0, 0, true).Agregar(d);
			(d.X0, d.Y0, d.X1, d.Y1) = (x, y, (short)(x + ancho - 1), (short)(y - 1));
			int sonados = 0;
			d.Blup = () => sonados++;
			var largo = 0;
			foreach (var q in c.GetProperty("cuadros").EnumerateArray())
			{
				ui.Animar = q.GetProperty("anima").GetInt32() != 0;
				ui.Intermitencia5e = q.GetProperty("inter").GetInt32() != 0;
				var p = new Cuenta();
				sonados = 0;
				d.Dibujar(p);
				Assert.Equal(q.GetProperty("glifos").GetInt32(), p.Caracteres);
				Assert.Equal(q.GetProperty("c43b8").GetInt32(), (int)ui.CaracteresDocumento);
				Assert.Equal(q.GetProperty("espera").GetInt32(), ui.EsperaDocumento);
				Assert.Equal(q.GetProperty("rects").EnumerateArray().Select(r => string.Join(" ", r.EnumerateArray().Select(v => (uint)v.GetInt64()).Select((v, i) => i < 4 ? ((int)v).ToString() : v.ToString()))), p.Rects);
				Assert.Equal(q.GetProperty("blup").GetInt32(), sonados);
				if (ui.EsperaDocumento == 0x27) pausas++;
				blups += sonados;
				cursores += p.Rects.Count;
				largo = p.Caracteres;
				cuadros++;
			}
		}
		Assert.True(cuadros > 400 && pausas > 3 && blups > 2 && cursores > 50, $"cuadros {cuadros}, pausas {pausas}, blups {blups}, cursores {cursores}");
	}
}
