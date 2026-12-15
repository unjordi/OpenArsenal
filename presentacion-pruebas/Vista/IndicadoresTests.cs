using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Presentacion.Vista;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Vista;

/// <summary>El tick de la vista contra el exe: Widgets/datos/indicadores.json lo vuelca herramientas/widgets-exe.py indicadores (FUN_0040f367 con edificios
/// y un objeto enfocado falsos).</summary>
public class IndicadoresTests
{
	static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Widgets", "datos", "indicadores.json"))).RootElement;

	sealed class Enf : IEnfocadaIndicadores
	{
		public byte Dueno { get; set; } public bool ConReunion { get; set; } public bool PideEnfoque { get; set; }
		public (uint Ruta, ushort Celda)? Punto;
		public (uint Ruta, ushort Celda)? PuntoReunion => Punto;
	}

	sealed class D : IIndicadores
	{
		public int Contador { get; set; } public byte Local { get; set; }
		public List<System.Action> Ticks = new(); public Enf Foco;
		public IReadOnlyList<System.Action> TickEdificios => Ticks;
		public IEnfocadaIndicadores Enfocada => Foco;
		public readonly List<string> Anotado = new();
		public void CrearRuta(uint r, ushort c, byte d) => Anotado.Add($"ruta,{r},{c},{d}");
		public void CrearEnfoque(IEnfocadaIndicadores o) => Anotado.Add("enfoque,obj");
	}

	static string Paso(JsonElement a) => string.Join(",", a.EnumerateArray().Select(v => v.ValueKind == JsonValueKind.String ? v.GetString() : v.GetInt64().ToString()));

	/// <summary>El tick calcula los contadores de parpadeo, corre cada edificio en orden, crea la ruta del grupo solo si el enfocado es del local, lleva
	/// punto de reunión y ya lo tiene, y el indicador del edificio solo si lo pide, como el exe.</summary>
	[Fact]
	public void ElTickDeLaVistaEsComoElDelExe()
	{
		int rutas = 0, enfoques = 0, sinFoco = 0;
		foreach (var c in Datos.GetProperty("casos").EnumerateArray())
		{
			var d = new D { Contador = c.GetProperty("contador").GetInt32(), Local = (byte)c.GetProperty("local").GetInt32() };
			for (int i = 0; i < c.GetProperty("cuenta").GetInt32(); i++) { int j = i; d.Ticks.Add(() => d.Anotado.Add($"tick,{j}")); }
			if (c.GetProperty("enfocada").GetInt32() != 0)
				d.Foco = new Enf
				{
					Dueno = (byte)c.GetProperty("dueno").GetInt32(), ConReunion = c.GetProperty("r84").GetInt32() != 0, PideEnfoque = c.GetProperty("r60").GetInt32() != 0,
					Punto = c.GetProperty("r1a4").GetInt32() != 0 ? ((uint)c.GetProperty("ruta").GetInt64(), (ushort)c.GetProperty("celda").GetInt32()) : null,
				};
			else sinFoco++;
			var (p12, p6) = Indicadores.Actualizar(d);
			Assert.Equal(c.GetProperty("p12").GetInt32(), p12);
			Assert.Equal(c.GetProperty("p6").GetInt32(), p6);
			Assert.Equal(c.GetProperty("anotado").EnumerateArray().Select(Paso).ToList(), d.Anotado);
			rutas += d.Anotado.Count(a => a.StartsWith("ruta")); enfoques += d.Anotado.Count(a => a.StartsWith("enfoque"));
		}
		Assert.True(rutas > 3 && enfoques > 10 && sinFoco > 5, $"sin ejercer: {rutas}/{enfoques}/{sinFoco}");
	}
}
