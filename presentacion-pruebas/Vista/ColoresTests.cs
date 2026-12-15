using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Presentacion.Widgets;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Vista
{
	// datos/colores.json: `vista-capas.py <exe> colores …` (FUN_0045a7cf en el formato de 32 bits: las 35 direcciones que escribe).
	public class ColoresTests
	{
		sealed record Caso(uint direccion, uint valor);

		/// <summary>Los colores globales de la interfaz, el arcoíris de las fichas y los de dificultad que siembra el remake son los del exe.</summary>
		[Fact]
		public void LosColoresDeLaInterfazSonLosDelExe()
		{
			var casos = JsonSerializer.Deserialize<Caso[]>(File.ReadAllText(Path.Combine(System.AppContext.BaseDirectory, "Vista", "datos", "colores.json")));
			var ui = new Interfaz { Fuentes = new Fuentes(System.Array.Empty<byte[][]>()) };
			// todo en blanco antes de sembrar: la prueba mide lo que pone SembrarColores, no los valores con que nace la interfaz
			foreach (var f in typeof(Interfaz).GetFields().Where(f => f.FieldType == typeof(uint)))
				f.SetValue(ui, 0x12345678u);
			ui.ColoresDificultad = new uint[8];
			ui.SembrarColores();
			var remake = new Dictionary<uint, uint>
			{
				[0x4d3cc0] = ui.Negro, [0x4d3fc4] = ui.GrisNegro, [0x4d3cb0] = ui.GrisOscuro, [0x4d400c] = ui.Gris, [0x4d399c] = ui.GrisClaro,
				[0x4d3988] = ui.Blanco, [0x4d3fc8] = ui.Rojo, [0x4d367c] = ui.Naranja, [0x4d3990] = ui.Amarillo, [0x4d39ac] = ui.Verde,
				[0x4d3cb8] = ui.Azul, [0x4d3994] = ui.Violeta, [0x4d4008] = ui.Oliva, [0x4d3680] = ui.VerdeOscuro, [0x4d39a4] = ui.Rotulos,
				[0x4d39a8] = ui.Marron, [0x4d3cb4] = ui.AzulPuro, [0x4d3cbc] = ui.Crema, [0x4d3998] = ui.Granate, [0x4d3684] = ui.RojoOscuro,
				[0x4d39a0] = ui.RojoClaro,
			};
			for (int i = 0; i < 6; i++)
				remake[0x4d3fcc + 4 * (uint)i] = ui.Fuentes.Arcoiris[i];
			for (int i = 0; i < 8; i++)
				remake[0x4d3fe8 + 4 * (uint)i] = ui.ColoresDificultad[i];
			Assert.Equal(remake.Keys.OrderBy(k => k), casos.Select(c => c.direccion).OrderBy(k => k));   // el volcado y la tabla del remake cubren las mismas direcciones
			Assert.NotEmpty(casos);
			foreach (var c in casos)
				Assert.True(remake[c.direccion] == c.valor, $"0x{c.direccion:x}: exe 0x{c.valor:x6} · remake 0x{remake[c.direccion]:x6}");
		}
	}
}
