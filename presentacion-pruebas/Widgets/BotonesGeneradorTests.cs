using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Presentacion.Widgets;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Widgets;

/// <summary>Los pasos del panel del generador contra el exe: Widgets/datos/botones-generador.json lo vuelca herramientas/widgets-exe.py botones-generador
/// (secuencias de cinco pasos al azar sobre el panel armado, con las funciones del generador anotadas sin correr).</summary>
public class BotonesGeneradorTests
{
	static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Widgets", "datos", "botones-generador.json"))).RootElement;

	static string Paso(JsonElement a) => string.Join(",", a.EnumerateArray().Select(v => v.ValueKind == JsonValueKind.Null ? "null" : v.ValueKind == JsonValueKind.String ? v.GetString() : v.GetInt64().ToString()));
	static string Paso(object[] a) => string.Join(",", a.Select(v => v == null ? "null" : v is string s ? s : v is uint u ? u.ToString() : System.Convert.ToInt64(v) < 0 ? ((uint)System.Convert.ToInt64(v)).ToString() : v.ToString()));

	/// <summary>Cada paso llama a las mismas funciones del generador y de la pantalla, con los mismos argumentos y en el mismo orden, cambia las mismas
	/// opciones y los colores de la vista 3D, y deja en el panel los mismos botones (id, estado, texto, acción y posición).</summary>
	[ConRecursosFact]
	public void LosPasosDelGeneradorSonComoLosDelExe()
	{
		int k = 0; var vistos = new HashSet<uint>();
		foreach (var c in Datos.GetProperty("casos").EnumerateArray())
		{
			var g = c.GetProperty("globales");
			var ui = PantallaGeneradorTests.NuevaInterfaz();
			var o = new PantallaGeneradorTests.Opciones
			{
				Casilla290 = (byte)g.GetProperty("c290").GetInt32(), Casilla291 = (byte)g.GetProperty("c291").GetInt32(), Modo = (byte)g.GetProperty("m36c").GetInt32(),
				Valor11d = (byte)g.GetProperty("c11d").GetInt32(), Valor4bbe70 = (byte)g.GetProperty("b70").GetInt32(), E4 = g.GetProperty("e4").GetInt32(),
				E8 = g.GetProperty("e8").GetInt32(), Ee = (ushort)g.GetProperty("ee").GetInt32(), D4 = (byte)g.GetProperty("d4").GetInt32(), D3 = (byte)g.GetProperty("d3").GetInt32(),
				E0 = g.GetProperty("e0").GetInt32(), AnchoMapa = g.GetProperty("ancho").GetInt32(), AltoMapa = g.GetProperty("alto").GetInt32(), D110 = g.GetProperty("d110").GetInt32(),
			};
			o.RegionInicial(g.GetProperty("c11d").GetInt32());
			var p = new PantallaGenerador(ui, o);
			((Panel)ui.Raiz).Agregar(p);
			int j = 0;
			foreach (var s in c.GetProperty("pasos").EnumerateArray())
			{
				o.Pasos.Clear();
				uint f = s.GetProperty("funcion").GetUInt32(); vistos.Add(f);
				byte arg = s.GetProperty("arg").ValueKind == JsonValueKind.Null ? (byte)0 : (byte)s.GetProperty("arg").GetInt32();
				switch (f)
				{
					case 0x43b72b: p.GenerarTerreno(); break;
					case 0x43ba7e: p.BuscarCampamentos(); break;
					case 0x43bb4a: p.GenerarYBuscar(); break;
					case 0x43bb54: p.CerrarPartida(); break;
					case 0x43aa6f: p.CambiarOpcion4(arg); break;
					default: p.CambiarRegion(arg); break;
				}
				string donde = $"caso {k} paso {j} (0x{f:x})";
				var esperado = s.GetProperty("anotado").EnumerateArray().Select(Paso).ToList();
				var real = o.Pasos.Select(Paso).ToList();
				for (int i = 0; i < System.Math.Max(esperado.Count, real.Count); i++)
					Assert.True((i < esperado.Count ? esperado[i] : "") == (i < real.Count ? real[i] : ""), $"{donde} llamada {i}:\n exe {(i < esperado.Count ? esperado[i] : "-")}\n rem {(i < real.Count ? real[i] : "-")}");
				Assert.Equal(s.GetProperty("c11d").GetInt32(), o.Valor11d);
				Assert.Equal(s.GetProperty("b70").GetInt32(), o.Valor4bbe70);
				var vista = ui.BuscarId(0x6d) as VistaTerreno;
				var cv = s.GetProperty("vista").EnumerateArray().Select(v => (uint)v.GetInt64()).ToArray();
				if (cv.Length > 0) Assert.Equal(cv.Take(8), vista.Colores);
				var hijos = s.GetProperty("hijos").EnumerateArray().Select(h => $"{h[0].GetInt32()} {h[1].GetString()} e{h[2].GetInt32()}" + (h.GetArrayLength() > 3 ? $" b{h[3].GetInt32()},{h[4].GetInt32()},{h[5].GetInt64()} [{string.Join(" ", h[6].EnumerateArray().Select(r => r.GetInt32()))}]" : "")).ToList();
				var propios = p.Hijos.Valores().Select(w => $"{w.Id} {w.Nombre()} e{w.Estado}" + (w is Button b ? $" b{b.Texto},{b.Sprite},{o.Funciones[b.AlPulsar]} [{w.X0} {w.Y0} {w.X1} {w.Y1}]" : "")).ToList();
				Assert.Equal(hijos, propios);
				j++;
			}
			k++;
		}
		Assert.True(vistos.Count == 6, $"sin ejercer: pasos vistos {vistos.Count}");
	}
}
