using System.Collections.Generic;
using OpenArsenal.Logica.Terreno;
using OpenArsenal.Logica.Unidades;
using Xunit;

namespace OpenArsenal.Logica.Tests
{
	public class LineaYGoRepairTests
	{
		[Fact]
		public void LineaRecorreSinLaSalidaYFallaEnLaPrimeraQueNoPasa()
		{
			var vistas = new List<(int, int)>();
			Assert.True(Linea.Despejada(0, 0, 4, 2, (x, y) => { vistas.Add((x, y)); return true; }));
			Assert.Equal(new[] { (1, 1), (2, 1), (3, 2), (4, 2) }, vistas);   // error en 0 ya da el paso (como el exe)
			vistas.Clear();
			Assert.True(Linea.Despejada(5, 5, -1, -3, (x, y) => { vistas.Add((x, y)); return true; }));
			Assert.Equal(new[] { (5, 4), (4, 3), (4, 2) }, vistas);
			vistas.Clear();
			Assert.False(Linea.Despejada(0, 0, 4, 0, (x, y) => { vistas.Add((x, y)); return x < 2; }));
			Assert.Equal(new[] { (1, 0), (2, 0) }, vistas);
			Assert.True(Linea.Despejada(3, 3, 0, 0, (_, _) => false));
		}
	}
}
