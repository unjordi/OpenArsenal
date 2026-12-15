using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Logica;
using OpenArsenal.Presentacion.Sonido;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Sonido;

/// <summary>Un sonido al azar de un conjunto contra el exe: Sonido/datos/azar.json lo vuelca herramientas/sonido-exe.py azar (FUN_0046b234 y
/// FUN_0046b265 en Unicorn con la semilla del rand() de la CRT): el id que elige y la semilla que deja. Que el mezclador lo toque al
/// volumen dado lo cubren MezcladorTests.</summary>
public class AzarTests
{
	static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Sonido", "datos", "azar.json"))).RootElement;

	[Fact]
	public void ElSonidoAlAzarEsElDelExe()
	{
		int suenan = 0, callan = 0, rangos = 0;
		foreach (var c in Datos.EnumerateArray())
		{
			var m = new Mezclador { Sonido = id => new SonidoSbk { Prioridad = 0x80, Largo = 10, Datos = new byte[20] } };
			var azar = new RandCrt(c.GetProperty("semilla").GetUInt32());
			int id = c.GetProperty("modo").GetString() == "rango"
				? m.ReproducirDeRango((short)c.GetProperty("primero").GetInt32(), (byte)c.GetProperty("n").GetInt32(), azar)
				: m.ReproducirDeConjunto(c.GetProperty("ids").ValueKind == JsonValueKind.Null ? null
					: c.GetProperty("ids").EnumerateArray().Select(v => (ushort)v.GetInt32()).ToArray(), (byte)c.GetProperty("volumen").GetInt32(), azar);
			var s = c.GetProperty("suena");
			if (s.ValueKind == JsonValueKind.Null) { Assert.Equal(-1, id); callan++; }
			else
			{
				Assert.Equal(s[0].GetInt32(), id);
				suenan++;
			}
			if (c.GetProperty("modo").GetString() == "rango") rangos++;
			Assert.Equal(c.GetProperty("semilla_despues").GetUInt32(), azar.Semilla);
		}
		Assert.True(suenan > 300 && callan > 50 && rangos > 200, $"{suenan} suenan · {callan} callan · {rangos} rangos");
	}
}
