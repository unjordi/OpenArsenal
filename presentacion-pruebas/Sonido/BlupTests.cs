using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Logica;
using OpenArsenal.Logica.Interfaz;
using OpenArsenal.Presentacion.Sonido;
using OpenArsenal.Presentacion.Widgets;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Sonido;

/// <summary>El {blup} de los documentos (FUN_004647b0 → FUN_0046b202) contra el exe: Sonido/datos/blup.json lo vuelca
/// herramientas/sonido-exe.py blup (una semilla del rand() del CRT y los ids que el exe saca de su bolsa 0x16–0x1d).</summary>
public class BlupTests
{
	static readonly JsonElement[] Casos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Sonido", "datos", "blup.json"))).RootElement
		.EnumerateArray().ToArray();

	/// <summary>Cada {blup} que llega la máquina de escribir suena en el mezclador con el siguiente sonido de la bolsa y volumen 0x80 en los
	/// dos lados; la secuencia de ids es la del exe, y la bolsa se rellena al vaciarse (más de 8 por caso).</summary>
	[Fact]
	public void ElBlupDeLosDocumentosSuenaConLosIdsDelExe()
	{
		int sonidos = 0, rellenos = 0;
		foreach (var c in Casos)
		{
			var esperados = c.GetProperty("ids").EnumerateArray().Select(v => v.GetInt32()).ToArray();
			var bolsa = new BolsaSonidos();
			var crt = new RandCrt(c.GetProperty("semilla").GetUInt32());
			var m = new Mezclador { Sonido = _ => new SonidoSbk { Prioridad = 1, Largo = 8, Datos = new byte[16] } };
			var ui = new Interfaz { Mezclador = m, SiguienteBlup = () => bolsa.Siguiente(crt) };
			var vistos = new System.Collections.Generic.List<int>();
			foreach (var _ in esperados)
			{
				ui.Blup();
				var ultimo = ui.Sonidos[^1].Id;
				vistos.Add(ultimo);
				if (vistos.Count <= 7)   // con los 7 canales ocupados a igual fuerza el mezclador no toma uno nuevo, como el exe
					Assert.Contains(m.Canales, x => x.Id == ultimo && x.VolI == 0x80 && x.VolD == 0x80);
				sonidos++;
			}

			Assert.Equal(esperados, vistos);
			if (esperados.Length > 8)
				rellenos++;
		}

		Assert.True(sonidos > 1000 && rellenos > 20, $"{sonidos} {rellenos}");
	}

	/// <summary>Sin la bolsa de la partida no suena nada (la interfaz no inventa un id).</summary>
	[Fact]
	public void SinBolsaElBlupNoSuena()
	{
		var m = new Mezclador { Sonido = _ => new SonidoSbk { Prioridad = 1, Largo = 8, Datos = new byte[16] } };
		new Interfaz { Mezclador = m }.Blup();
		Assert.All(m.Canales, c => Assert.Equal(0, c.Id));
	}
}
