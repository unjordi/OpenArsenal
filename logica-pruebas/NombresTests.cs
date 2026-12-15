using System.Collections.Generic;
using OpenArsenal.Logica.Unidades;
using Xunit;

namespace OpenArsenal.Logica.Tests
{
	public class NombresTests
	{
		sealed class Primero : IAzar { public int Siguiente(int max) => 0; }
		[Fact]
		public void AlCargarConservaReservaOSacaUnoNuevo()
		{
			var n = new Nombres(new[] { ("AMERICAN", new[] { "sin", "Joe", "Ann", "Bob" }) });
			Assert.Equal(0, n.AlCargar(0, 2, true, new Primero()));
			Assert.Equal(2, n.AlCargar(0, 2, false, new Primero()));
			Assert.Equal(1, n.AlCargar(0, 4, false, new Primero()));
			Assert.Equal(3, n.Sacar(0, new Primero()));
		}
		[Fact]
		public void GuardaDeNombreFueraDeLista()
		{
			var n = new Nombres(new[] { ("AMERICAN", new[] { "sin", "Joe", "Ann" }) });
			Assert.True(n.FueraDeLista(0, 0, 3));
			Assert.False(n.FueraDeLista(0, 0, 2));
			Assert.False(n.FueraDeLista(8, 0, 3));
			Assert.False(n.FueraDeLista(7, 1, 3));
			Assert.Equal(3, n.Total(0));
			Assert.Equal(0, n.Total(1));
			Assert.Equal(0, n.Total(-1));
		}
		[Fact]
		public void BolsasGuardadasSiguenSacandoLoMismo()
		{
			var bases = new[] { ("AMERICAN", new[] { "sin", "Joe", "Ann", "Bob", "Cy" }) };
			var a = new Nombres(bases);
			a.Reservar(0, 2);
			Assert.Equal(1, a.Sacar(0, new Primero()));
			var b = new Nombres(bases);
			b.RestaurarBolsas(a.Bolsas());
			Assert.Equal(new[] { 3, 4 }, b.Bolsas()[0]);
			Assert.Equal(a.Sacar(0, new Primero()), b.Sacar(0, new Primero()));
			Assert.Equal(4, b.Sacar(0, new Primero()));
		}
	}
}
