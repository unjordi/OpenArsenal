using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Presentacion.Sala;
using OpenArsenal.Presentacion.Widgets;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Sala;

/// <summary>El dibujo del documento (FUN_00464e12) contra el exe: Sala/datos/documento.json lo vuelca herramientas/sala-exe.py documento
/// (la maqueta FUN_00464805 sustituida por un alto al azar; texto, recorte, caracteres escritos, posición y tope previo al azar).</summary>
public class DocumentoTests
{
	static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Sala", "datos", "documento.json"))).RootElement;

	sealed class Vacio : IPintor
	{
		public void Horizontal(int x0, int y, int x1, uint c) { }
		public void Vertical(int x, int y0, int y1, uint c) { }
		public void Rectangulo(int x0, int y0, int x1, int y1, uint c) { }
		public void Restaurar(int x0, int y0, int x1, int y1) { }
		public void Texto(int x, int y, string t, byte f, uint c, byte m) { }
		public void TextoBoton(int x, int y, string t, uint c, byte m, byte f) { }
		public void Sprite(int i, int x, int y, byte m) { }
		public void TextoSombra(int x, int y, string t, uint c, byte m, byte f, uint k) { }
		public void TextoAlineado(int x, int y, string t, uint c, byte a, byte f) { }
		public void TextoMultilinea(int x, int y, int w, string t, byte f, uint c, byte a, bool k) { }
		public void SpriteRaton(int i, int x, int y, byte m) { }
	}

	static int[] Ints(JsonElement e) => e.EnumerateArray().Select(v => v.GetInt32()).ToArray();

	/// <summary>El documento se maqueta solo si tiene texto y toca el recorte en x, en su posición y a su ancho; la lista que lo lleva queda
	/// con el tope en 0 mientras no se escribe, o baja hasta que el texto quepa (nunca sube), y se pone en marcha como en el exe.</summary>
	[Fact]
	public void ElDocumentoAjustaSuListaComoEnElExe()
	{
		int maquetados = 0, bajados = 0, ceros = 0, fuera = 0;
		foreach (var c in Datos.EnumerateArray())
		{
			var l = Ints(c.GetProperty("lista"));
			var d = Ints(c.GetProperty("doc"));
			var r = Ints(c.GetProperty("recorte"));
			var ui = new Interfaz { CaracteresDocumento = (short)c.GetProperty("c43b8").GetInt32() };
			ui.Recorte.X0 = r[0]; ui.Recorte.X1 = r[1];
			var lista = new ScrollPanel(ui, 0x15, (short)l[0], (short)l[1], (short)l[2], (short)l[3], 0, 0, true);
			var doc = new DocumentoWin(ui, null, (short)(d[2] - d[0] + 1), (byte)d[4], 0x123456, (byte)d[5]);
			lista.Agregar(doc);
			doc.X1 = (short)d[2]; doc.X0 = (short)d[0];
			if (c.GetProperty("texto").GetInt32() != 0) doc.TextoDocumento = "texto";
			lista.Tope = c.GetProperty("tope").GetInt32();
			var hechas = new List<string>();
			doc.Maquetar = (p, x, y, w) => { hechas.Add($"maqueta {x} {y} {w}"); return (c.GetProperty("alto").GetInt32(), c.GetProperty("fuente").GetInt32()); };
			doc.Dibujar(new Vacio());
			var exe = c.GetProperty("llamadas").EnumerateArray().Where(x => x[0].GetString() == "maqueta")
				.Select(x => $"maqueta {x[1].GetInt32()} {x[2].GetInt32()} {(short)(x[3].GetInt64() & 0xffff)}").ToList();   // el ancho: la mitad alta es basura (CONCAT22)
			Assert.Equal(exe, hechas);
			Assert.Equal(Ints(c.GetProperty("despues")), new[] { lista.Direccion, lista.Posicion, lista.Destino, lista.Tope });
			if (hechas.Count > 0) maquetados++; else fuera++;
			if (lista.Tope == 0 && ui.CaracteresDocumento < 0 && hechas.Count > 0) ceros++;
			if (lista.Tope < c.GetProperty("tope").GetInt32()) bajados++;
		}
		Assert.True(maquetados > 50 && bajados > 10 && ceros > 5 && fuera > 10, $"{maquetados} maquetados, {bajados} topes bajados, {ceros} en 0, {fuera} sin maquetar");
	}
}
