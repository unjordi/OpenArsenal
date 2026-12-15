using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Presentacion.SeleccionDelJugador;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.SeleccionDelJugador;

/// <summary>El borrado de la selección del editor contra el exe: Widgets/datos/matar-seleccion.json lo vuelca herramientas/widgets-exe.py matar-seleccion (FUN_004743e6 con
/// los objetos de la lista DAT_004d6650 y su vslot 0x244 enganchada).</summary>
public class MatarSeleccionTests
{
	static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Widgets", "datos", "matar-seleccion.json"))).RootElement;

	sealed class Obj : ISeleccionable
	{
		public int Tipo => 0;
		public byte Grupo { get; set; } = 0xff;
		public bool Marcada { get; set; }
	}

	/// <summary>Cada objeto de la selección recibe la orden de morir, uno por uno y en el orden de la lista.</summary>
	[Fact]
	public void ElEditorBorraLosSeleccionadosEnOrden()
	{
		int vacias = 0, llenas = 0;
		foreach (var c in Datos.GetProperty("casos").EnumerateArray())
		{
			var g = new GruposDeControl();
			var objetos = Enumerable.Range(0, c.GetProperty("n").GetInt32()).Select(_ => new Obj()).ToList();
			g.Seleccion.AddRange(objetos);
			var orden = new List<int>();
			g.MatarSeleccion(o => orden.Add(objetos.IndexOf((Obj)o)));
			Assert.Equal(c.GetProperty("llamados").EnumerateArray().Select(a => a[0].GetInt32()).ToList(), orden);
			if (objetos.Count == 0) vacias++; else llenas++;
		}
		Assert.True(vacias > 2 && llenas > 20, $"sin ejercer: {vacias}/{llenas}");
	}
}
