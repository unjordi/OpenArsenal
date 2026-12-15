using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Presentacion.Sonido;
using OpenArsenal.Presentacion.Widgets;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Sonido;

/// <summary>Los sonidos de la interfaz en la x de la pantalla (FUN_0047b1c4) contra el exe: Sonido/datos/pantalla.json lo vuelca
/// herramientas/sonido-exe.py pantalla (ancho, radio, tercio, volumen de efectos y x al azar; lo que el exe manda a FUN_0046b0c1).</summary>
public class PantallaTests
{
	static readonly JsonElement[] Casos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Sonido", "datos", "pantalla.json"))).RootElement
		.EnumerateArray().ToArray();

	static Mezclador Nuevo(JsonElement c) => new()
	{
		Sonido = _ => new SonidoSbk { Prioridad = 1, Largo = 8, Datos = new byte[16] },
		VolumenEfectos = (byte)c.GetProperty("volumen").GetInt32(),
		VolumenSinRadio = ((byte)c.GetProperty("def")[0].GetInt32(), (byte)c.GetProperty("def")[1].GetInt32()),
	};

	/// <summary>El sonido de un botón suena más fuerte del lado de la pantalla donde está, con la x recortada al cuarto de cada borde, y sin
	/// radio a los volúmenes fijos: el canal queda con los volúmenes del exe; por debajo de 5 en los dos lados no suena.</summary>
	[Fact]
	public void ElSonidoDeLaInterfazSeRepartePorLaXComoEnElExe()
	{
		int sonaron = 0, callados = 0, recortados = 0;
		foreach (var c in Casos)
		{
			var m = Nuevo(c);
			int ancho = c.GetProperty("ancho").GetInt32(), x = c.GetProperty("x").GetInt32();
			var id = (ushort)c.GetProperty("id").GetInt32();
			m.ReproducirEnPantalla(id, x, ancho, c.GetProperty("radio2").GetInt32(), c.GetProperty("tercio").GetInt32());
			var a = c.GetProperty("args").EnumerateArray().Select(v => v.GetInt32()).ToArray();
			if (a[1] > 4 || a[2] > 4)
			{
				Assert.Equal((id, a[1], a[2]), (m.Canales[0].Id, (int)m.Canales[0].VolI, (int)m.Canales[0].VolD));
				sonaron++;
			}
			else
			{
				Assert.Equal(0, m.Canales[0].Id);
				callados++;
			}
			if (x < ancho >> 2 || ancho - (ancho >> 2) < x) recortados++;
		}
		Assert.True(sonaron > 1000 && callados > 20 && recortados > 100, $"{sonaron} {callados} {recortados}");
	}

	/// <summary>Con un mezclador, Interfaz.Sonar (lo que llaman los widgets al pulsarse) lo toca con el radio y el tercio que el exe saca del
	/// ancho de la pantalla.</summary>
	[Fact]
	public void LaInterfazTocaSusSonidosEnElMezclador()
	{
		var casos = Casos.Where(c =>
		{
			int w = c.GetProperty("ancho").GetInt32();
			return w > 1 && c.GetProperty("radio2").GetInt32() == w / 2 * (w / 2) && c.GetProperty("tercio").GetInt32() == w / 3
				&& c.GetProperty("args")[1].GetInt32() > 4;
		}).ToArray();
		Assert.True(casos.Length > 100, $"{casos.Length}");
		foreach (var c in casos)
		{
			var m = Nuevo(c);
			var ui = new Interfaz { Mezclador = m, AnchoPantalla = (short)c.GetProperty("ancho").GetInt32() };
			ui.Sonar((ushort)c.GetProperty("id").GetInt32(), c.GetProperty("x").GetInt32());
			var a = c.GetProperty("args").EnumerateArray().Select(v => v.GetInt32()).ToArray();
			Assert.Equal((a[0], a[1], a[2]), ((int)m.Canales[0].Id, (int)m.Canales[0].VolI, (int)m.Canales[0].VolD));
		}
	}
}
