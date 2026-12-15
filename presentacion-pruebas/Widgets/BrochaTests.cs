using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Presentacion.Widgets;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Widgets;

/// <summary>Las brochas de terreno del editor contra el exe: Widgets/datos/brocha.json lo vuelca herramientas/widgets-exe.py brocha.</summary>
public class BrochaTests
{
	static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Widgets", "datos", "brocha.json"))).RootElement;

	/// <summary>Subir y bajar con control pintan la celda sola, con alt la zona ancha, sin teclas nada; y solo entonces queda el mapa por
	/// guardar. Se comprueba qué propagación se llama y con qué celda, y el aviso.</summary>
	[Fact]
	public void LasBrochasPintanLaPropagacionQueElExeElige()
	{
		int pintadas = 0, nada = 0, anchas = 0;
		foreach (var c in Datos.GetProperty("casos").EnumerateArray())
		{
			uint f = c.GetProperty("funcion").GetUInt32();
			var ce = c.GetProperty("celda").EnumerateArray().Select(v => v.GetInt32()).ToArray();
			uint una = f == 0x474856 ? 0x43d153u : 0x43d1cau, ancha = f == 0x474856 ? 0x43d241u : 0x43d2b8u;
			var llamadas = new List<int[]>();
			bool pinto = BrochaTerreno.Pintar(c.GetProperty("banderas").GetUInt32(), (short)ce[0], (short)ce[1],
				(x, y) => llamadas.Add(new[] { (int)una, x & 0xffff, y & 0xffff }), (x, y) => llamadas.Add(new[] { (int)ancha, x & 0xffff, y & 0xffff }));
			var esperado = c.GetProperty("llamadas").EnumerateArray().Select(l => l.EnumerateArray().Select(v => v.GetInt32()).ToArray()).ToList();
			Assert.Equal(esperado.Count, llamadas.Count);
			for (int i = 0; i < esperado.Count; i++) Assert.Equal(esperado[i], llamadas[i]);
			int sucio = pinto ? 1 : c.GetProperty("previo").GetInt32();
			Assert.Equal(c.GetProperty("sucio").GetInt32(), sucio);
			if (pinto) { pintadas++; if (llamadas[0][0] == ancha) anchas++; } else nada++;
		}
		Assert.True(pintadas > 20 && nada > 5 && anchas > 5, $"{pintadas}/{nada}/{anchas}");
	}
}
