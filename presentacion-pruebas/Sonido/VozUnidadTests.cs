using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Logica;
using OpenArsenal.Presentacion.Sonido;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Sonido;

/// <summary>La voz de una unidad contra el exe: Sonido/datos/voz-unidad.json lo vuelca herramientas/sonido-exe.py voz-unidad (FUN_00418d48
/// con la cercanía FUN_0047affc y el estéreo FUN_0047b05d en Unicorn): lo que manda a sonar (id, volúmenes, espera), el enfriamiento y la
/// semilla del rand() que deja. El sonar enganchado responde como un mezclador con canales libres; aquí se usa uno así.</summary>
public class VozUnidadTests
{
	static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Sonido", "datos", "voz-unidad.json"))).RootElement;

	[Fact]
	public void LaVozDeLaUnidadEsLaDelExe()
	{
		int suenan = 0, callan = 0, enfrian = 0;
		foreach (var c in Datos.EnumerateArray())
		{
			int I(string n) => c.GetProperty(n).GetInt32();
			var v = new VistaSonido { Ancho = I("ancho"), Alto = I("alto"), AnchoVista = I("columnas"), Filas = I("filas"), Columna0 = I("c0"),
				Fila0 = I("f0"), Columna1 = I("c1"), Tercio = I("tercio"), Radio2 = I("radio2"),
				PorDefecto = (c.GetProperty("def")[0].GetInt32(), c.GetProperty("def")[1].GetInt32()) };
			var m = new Mezclador { VolumenEfectos = (byte)I("volumen"), Sonido = id => new SonidoSbk { Prioridad = 0x80, Largo = 10, Datos = new byte[20] } };
			var azar = new RandCrt(c.GetProperty("semilla").GetUInt32());
			ushort enfr = (ushort)I("enfriamiento");
			var ids = c.GetProperty("ids").ValueKind == JsonValueKind.Null ? null : c.GetProperty("ids").EnumerateArray().Select(x => (ushort)x.GetInt32()).ToArray();
			VozUnidad.Decir(m, ref enfr, I("dueno") == I("local"), I("celda"), (ushort)I("umbral"), ids, v, azar);
			var s = c.GetProperty("suena");
			var canal = m.Canales.FirstOrDefault(k => k.Id != 0);
			if (s.ValueKind == JsonValueKind.Null) { Assert.Null(canal); callan++; }
			else
			{
				int[] e = s.EnumerateArray().Select(x => x.GetInt32()).ToArray();
				if (canal == null) Assert.False(e[0] != 0 && (e[1] > 4 || e[2] > 4), $"{c}: el remake no sonó");
				else { Assert.Equal((e[0], e[1], e[2], e[3]), ((int)canal.Id, canal.VolI, canal.VolD, canal.Espera)); suenan++; }
			}
			Assert.True(c.GetProperty("enfriamiento_despues").GetInt32() == enfr, $"{c}: enfriamiento {enfr}");
			if (enfr != I("enfriamiento")) enfrian++;
			Assert.Equal(c.GetProperty("semilla_despues").GetUInt32(), azar.Semilla);
		}
		Assert.True(suenan > 100 && callan > 1000 && enfrian > 100, $"{suenan} suenan · {callan} callan · {enfrian} suben el enfriamiento");
	}

	static readonly JsonElement DatosMezclador = JsonDocument.Parse(File.ReadAllText(Path.Combine("Sonido", "datos", "voz-mezclador.json"))).RootElement;

	/// <summary>La voz con el mezclador real del exe y sus canales ocupados (herramientas/sonido-exe.py voz-mezclador): el mezclador la
	/// acepta o la rechaza (canal ocupado por algo de más prioridad o más fuerte, volumen bajo, silencio, editor) y de eso depende el
	/// enfriamiento; los canales tras la voz son los del exe.</summary>
	[Fact]
	public void LaVozConElMezcladorOcupadoEsLaDelExe()
	{
		int aceptadas = 0, rechazadas = 0, k = 0;
		foreach (var c in DatosMezclador.EnumerateArray())
		{
			int I(string n) => c.GetProperty(n).GetInt32();
			var v = new VistaSonido { Ancho = I("ancho"), Alto = I("alto"), AnchoVista = I("columnas"), Filas = I("filas"), Columna0 = I("c0"),
				Fila0 = I("f0"), Columna1 = I("c1"), Tercio = I("tercio"), Radio2 = I("radio2"),
				PorDefecto = (c.GetProperty("def")[0].GetInt32(), c.GetProperty("def")[1].GetInt32()) };
			var sonidos = c.GetProperty("sonidos").EnumerateArray().Select(s => new SonidoSbk { Prioridad = (byte)s[0].GetInt32(), Largo = s[1].GetInt32(),
				Datos = new byte[2 * s[1].GetInt32() + 4] }).ToArray();
			var mz = c.GetProperty("mezclador");
			var m = new Mezclador { VolumenEfectos = (byte)I("volumen"), Sonido = id => sonidos[id], Silencio = mz.GetProperty("silencio").GetInt32() != 0,
				Activo = mz.GetProperty("activo").GetInt32() != 0, Editor = mz.GetProperty("editor").GetInt32() != 0 };
			foreach (var a in c.GetProperty("previos").EnumerateArray())
				Assert.True(a[5].GetInt32() == (m.Reproducir((ushort)a[0].GetInt32(), (byte)a[1].GetInt32(), (byte)a[2].GetInt32(), (ushort)a[3].GetInt32(), (byte)a[4].GetInt32()) ? 1 : 0), $"caso {k}: un sonido previo");
			var ids = c.GetProperty("ids").EnumerateArray().Select(x => (ushort)x.GetInt32()).ToArray();
			ushort enfr = (ushort)I("enfriamiento");
			var azar = new RandCrt(c.GetProperty("semilla").GetUInt32());
			bool antes = I("dueno") == I("local") && enfr < 0x2e && I("umbral") <= VozUnidad.Cercania(I("celda"), v);
			VozUnidad.Decir(m, ref enfr, I("dueno") == I("local"), I("celda"), (ushort)I("umbral"), ids, v, azar);
			var canales = c.GetProperty("canales").EnumerateArray().Select(x => x.EnumerateArray().Select(y => y.GetInt32()).ToArray()).ToArray();
			for (int j = 0; j < 8; j++)
			{
				var ch = m.Canales[j];
				Assert.True(canales[j].SequenceEqual(new[] { (int)ch.Id, ch.VolI, ch.VolD, ch.Prioridad, ch.Banderas, ch.Espera, (int)ch.Largo }), $"caso {k} canal {j}");
			}
			Assert.Equal(c.GetProperty("enfriamiento_despues").GetInt32(), (int)enfr);
			Assert.Equal(c.GetProperty("semilla_despues").GetUInt32(), azar.Semilla);
			if (enfr != I("enfriamiento")) aceptadas++;
			else if (antes) rechazadas++;
			k++;
		}
		Assert.True(aceptadas > 100 && rechazadas > 100, $"{aceptadas} aceptadas · {rechazadas} rechazadas por el mezclador");
	}
}
