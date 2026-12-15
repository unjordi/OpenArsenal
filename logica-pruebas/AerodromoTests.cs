using System.Collections.Generic;
using OpenArsenal.Logica.Edificios;
using Xunit;

namespace OpenArsenal.Logica.Tests
{
	public class AerodromoTests
	{
		static List<string> Correr(bool editor, ref int contador)
		{
			var log = new List<string>();
			Aerodromo.Tick(editor, () => log.Add("despacha"), (0x105, 9), (x, y) => log.Add($"baja{x},{y}"), () => log.Add("blancos"),
				ref contador, () => log.Add("plazas"));
			return log;
		}

		[Fact]
		public void EnElEditorSoloDespacha()
		{
			var c = 0;
			Assert.Equal(new[] { "despacha" }, Correr(true, ref c));
			Assert.Equal(0, c);
		}

		[Fact]
		public void BajaLaReunionBuscaBlancosYRepartePlazasCada61Ticks()
		{
			var c = 0;
			Assert.Equal(new[] { "despacha", "baja5,9", "blancos", "plazas" }, Correr(false, ref c));
			Assert.Equal(60, c);
			var plazas = 0;
			for (var t = 0; t < 61; t++)
				if (Correr(false, ref c).Contains("plazas"))
					plazas++;
			Assert.Equal((1, 60), (plazas, c));
		}
	}
}
