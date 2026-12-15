using System.IO;
using System.Linq;
using System.Text.Json;
using System.Collections.Generic;
using OpenArsenal.Presentacion.Widgets;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Widgets;

/// <summary>Las acciones de los botones del editor contra el exe: Widgets/datos/acciones-editor.json lo vuelca herramientas/widgets-exe.py acciones-editor.</summary>
public class AccionesEditorTests
{
	static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Widgets", "datos", "acciones-editor.json"))).RootElement;

	sealed class D : IAccionesEditor
	{
		public byte ModoPantalla { get; set; }
		byte marca; public byte Marca4c4d6c { get => marca; set => marca = value; }
		public ushort OpcionesPartida { get; set; }
		public byte[] AutoJugador { get; } = new byte[8];
		public byte Local { get; set; }
		public byte Perfil40ac { get; set; }
		public byte NombrePartida { get; set; } public byte ModoPartida { get; set; } public byte Previo;
		public byte ModoPrevio { set => Previo = value; }
		public uint Manejador4b7a78, P4bc19c;
		public uint Manejador { set => Manejador4b7a78 = value; }
		public uint Puntero4bc19c { set => P4bc19c = value; }
		public bool PaletaDelMenu { get; set; }
		public Raton Raton { get; } = new();
		public string Texto(ushort id) => id == 0x39c ? "R:%s!" : $"T{id}";
		public readonly List<string> Pasos = new();
		public void Paso(uint f, params object[] a) => Pasos.Add(string.Join(",", new object[] { f }.Concat(a).Select(v => v == null ? "null" : v.ToString())));
	}

	static string Paso(JsonElement a) => string.Join(",", a.EnumerateArray().Select(v => v.ValueKind == JsonValueKind.Null ? "null" : v.ValueKind == JsonValueKind.String ? v.GetString() : v.GetInt64().ToString()));

	/// <summary>Cada botón llama a las mismas funciones con los mismos argumentos y textos, y deja el modo de pantalla, la marca y el Auto Player como el exe,
	/// también con el rango del perfil a ambos lados de 9, Play with Ranks puesto o no y el Auto Player encendido o apagado.</summary>
	[Fact]
	public void LasAccionesDelEditorSonComoLasDelExe()
	{
		var vistas = new HashSet<string>();
		foreach (var c in Datos.GetProperty("casos").EnumerateArray())
		{
			var g = c.GetProperty("globales");
			var d = new D
			{
				Local = (byte)g.GetProperty("local").GetInt32(), ModoPantalla = (byte)g.GetProperty("e6678").GetInt32(), OpcionesPartida = (ushort)g.GetProperty("o835a").GetInt32(),
				Perfil40ac = (byte)g.GetProperty("d40ac").GetInt32(), Marca4c4d6c = (byte)g.GetProperty("m4d6c").GetInt32(),
				NombrePartida = (byte)g.GetProperty("m6688").GetInt32(), ModoPartida = (byte)g.GetProperty("m36c").GetInt32(), PaletaDelMenu = g.GetProperty("pal").GetInt32() != 0,
				Previo = (byte)g.GetProperty("m292").GetInt32(), Manejador4b7a78 = g.GetProperty("p4b7a78").GetUInt32(), P4bc19c = g.GetProperty("p4bc19c").GetUInt32(),
			};
			d.AutoJugador[d.Local] = (byte)g.GetProperty("auto").GetInt32();
			d.Raton.Palabra = (ushort)g.GetProperty("p5c").GetInt32();
			uint f = c.GetProperty("funcion").GetUInt32();
			switch (f)
			{
				case 0x43be2d: AccionesEditor.BorrarMapa(d); break;
				case 0x476a04: AccionesEditor.PedirCargar(d); break;
				case 0x476a2b: AccionesEditor.PedirCargarImagen(d); break;
				case 0x476a1f: AccionesEditor.CargarImagen(d); break;
				case 0x475bc3: AccionesEditor.JugarConRangos(d); break;
				case 0x476114: AccionesEditor.AlternarAutoJugador(d); break;
				case 0x441c7e: AccionesEditor.AbrirAcuerdo(d); break;
				case 0x441c5d: AccionesEditor.AceptarAcuerdo(d); break;
				case 0x43b1d9: AccionesEditor.ArrancarEditor(d); break;
				case 0x446959: d.Raton.Encender(); break;
				default: AccionesEditor.Jugar(d); break;
			}
			var esperado = c.GetProperty("anotado").EnumerateArray().Select(Paso).ToList();
			Assert.Equal(esperado, d.Pasos);
			Assert.Equal(c.GetProperty("e6678").GetInt32(), d.ModoPantalla);
			Assert.Equal(c.GetProperty("m4d6c").GetInt32(), d.Marca4c4d6c);
			Assert.Equal(c.GetProperty("auto").GetInt32(), d.AutoJugador[d.Local]);
			Assert.Equal(c.GetProperty("m6688").GetInt32(), d.NombrePartida);
			Assert.Equal(c.GetProperty("m36c").GetInt32(), d.ModoPartida);
			Assert.Equal(c.GetProperty("p5c").GetInt32(), d.Raton.Palabra);
			Assert.Equal(c.GetProperty("m292").GetInt32(), d.Previo);
			Assert.Equal(c.GetProperty("p4b7a78").GetUInt32(), d.Manejador4b7a78);
			Assert.Equal(c.GetProperty("p4bc19c").GetUInt32(), d.P4bc19c);
			vistas.Add($"{f:x}/{(f == 0x43b1d9 ? d.PaletaDelMenu : f == 0x446959 ? (g.GetProperty("p5c").GetInt32() & 0x400) != 0 : f == 0x475bc3 ? d.Perfil40ac < 9 : f == 0x4766cb ? (d.OpcionesPartida & 0x80) != 0 : f == 0x476114 ? d.AutoJugador[d.Local] != 0 : true)}");
		}
		Assert.True(vistas.Count == 16, $"sin ejercer: {vistas.Count} ramas");
	}
}
