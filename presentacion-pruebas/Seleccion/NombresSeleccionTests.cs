using System;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.Json;
using OpenArsenal.Presentacion.Widgets;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.SeleccionDelJugador
{
	/// <summary>Los nombres de clase (vslot 0x8) de la selección contra el exe: Seleccion/datos/nombres.json lo vuelca
	/// `seleccion-exe.py nombres` llamando cada getter; aquí se pide a la clase del remake (el getter no lee el objeto: la instancia se crea
	/// sin constructor).</summary>
	public class NombresSeleccionTests
	{
		[Fact]
		public void CadaClaseDevuelveElNombreDelExe()
		{
			var casos = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Seleccion", "datos", "nombres.json"))).RootElement
				.EnumerateArray().ToList();
			Assert.NotEmpty(casos);
			Assert.Equal(casos.Count, casos.Select(c => c.GetProperty("clase").GetString()).Distinct().Count());   // una fila por clase
			var tipos = typeof(OpenArsenal.Presentacion.SeleccionDelJugador.QtyPanel).Assembly.GetTypes();
			foreach (var c in casos)
			{
				var t = tipos.Single(x => x.Name == c.GetProperty("clase").GetString());
				var w = (Win)RuntimeHelpers.GetUninitializedObject(t);
				Assert.Equal(c.GetProperty("valor").GetString(), w.Nombre());
			}
		}
	}
}
