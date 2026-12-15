using System.Collections.Generic;
using OpenArsenal.Logica.Edificios;
using OpenArsenal.Logica.Unidades;
using Xunit;

namespace OpenArsenal.Logica.Tests
{
	public class Construccion1Tests
	{
		[Fact]
		public void OrdenGirar()
		{
			var log = new List<string>();
			TrabajosCombate.OrdenGirar(0x10b, (k, v) => log.Add($"var{k:x}={v}"), t => log.Add($"t{t:x}"));
			Assert.Equal(new[] { "var1c=11", "t46" }, log);
		}

	}
}
