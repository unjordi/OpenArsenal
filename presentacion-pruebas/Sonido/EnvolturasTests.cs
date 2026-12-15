using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Presentacion.Sonido;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Sonido;

/// <summary>El acuse de orden (FUN_0046b1e6) y el sonido directo —el fuego de un edificio— (FUN_0046b1ca) con el mezclador del exe y sus
/// canales ocupados (herramientas/sonido-exe.py envolturas): lo que devuelven y los canales que dejan.</summary>
public class EnvolturasTests
{
	static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Sonido", "datos", "envolturas.json"))).RootElement;

	[Fact]
	public void ElAcuseYElSonidoDirectoDejanLosCanalesDelExe()
	{
		int acuses = 0, directos = 0, aceptados = 0, rechazados = 0, k = 0;
		foreach (var c in Datos.EnumerateArray())
		{
			var sonidos = c.GetProperty("sonidos").EnumerateArray().Select(s => new SonidoSbk { Prioridad = (byte)s[0].GetInt32(), Largo = s[1].GetInt32(),
				Datos = new byte[2 * s[1].GetInt32() + 4] }).ToArray();
			var mz = c.GetProperty("mezclador");
			var m = new Mezclador { Sonido = id => sonidos[id], Silencio = mz.GetProperty("silencio").GetInt32() != 0,
				Activo = mz.GetProperty("activo").GetInt32() != 0, Editor = mz.GetProperty("editor").GetInt32() != 0 };
			foreach (var a in c.GetProperty("previos").EnumerateArray())
				Assert.True(a[5].GetInt32() == (m.Reproducir((ushort)a[0].GetInt32(), (byte)a[1].GetInt32(), (byte)a[2].GetInt32(), (ushort)a[3].GetInt32(), (byte)a[4].GetInt32()) ? 1 : 0), $"caso {k}: un sonido previo");
			var l = c.GetProperty("llamada");
			var a4 = l.GetProperty("args").EnumerateArray().Select(x => x.GetInt32()).ToArray();
			bool ok;
			if (l.GetProperty("tipo").GetString() == "acuse")
			{
				ok = CanalSonidos.Acuse(m, (ushort)a4[0], (byte)a4[1], (ushort)a4[2], (byte)a4[3]);
				acuses++;
			}
			else
			{
				ok = CanalSonidos.Directo(m, (ushort)a4[0], (byte)a4[1], (byte)a4[2], (ushort)a4[3], (byte)a4[4]);
				directos++;
			}

			Assert.True(l.GetProperty("retorno").GetInt32() == (ok ? 1 : 0), $"caso {k}: lo que devuelve");
			var canales = c.GetProperty("canales").EnumerateArray().Select(x => x.EnumerateArray().Select(y => y.GetInt32()).ToArray()).ToArray();
			for (var j = 0; j < 8; j++)
			{
				var ch = m.Canales[j];
				Assert.True(canales[j].SequenceEqual(new[] { (int)ch.Id, ch.VolI, ch.VolD, ch.Prioridad, ch.Banderas, ch.Espera, (int)ch.Largo }), $"caso {k} canal {j}");
			}

			if (ok) aceptados++; else rechazados++;
			k++;
		}

		Assert.True(acuses > 100 && directos > 100 && aceptados > 100 && rechazados > 100, $"{acuses} acuses · {directos} directos · {aceptados} aceptados · {rechazados} rechazados");
	}
}
