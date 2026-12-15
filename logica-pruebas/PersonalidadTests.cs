using System.Linq;
using OpenArsenal.Logica.Diplomacia;
using Xunit;

namespace OpenArsenal.Logica.Tests
{
	public class PersonalidadTests
	{
		[Fact]
		public void ClasificarEnTresNiveles() =>
			Assert.Equal(new[] { 0, 0, 0, 1, 1, 1, 1, 1, 2, 2, 2 }, Enumerable.Range(-5, 11).Select(v => Personalidad.Clasificar((sbyte)v)));

		[Fact]
		public void RegistrosDelCampamentoLocal()
		{
			Assert.Equal((2, 1, 0), Personalidad.Registros(generosidad: -4, valentia: 0, lealtad: 5));
			Assert.Equal((0, 2, 1), Personalidad.Registros(generosidad: 2, valentia: 3, lealtad: -3));
		}

		[Fact]
		public void ContadoresDelPerfilConSigno()
		{
			var p = new OpenArsenal.Logica.Puntuacion.PerfilApf();
			p.Generosidad = -4;
			p.Valentia = 3;
			p.Lealtad = -1;
			Assert.Equal(new byte[] { 0xfc, 3, 0xff }, p.DiploFecha.Take(3));
			Assert.Equal((-4, 3, -1), ((int)p.Generosidad, (int)p.Valentia, (int)p.Lealtad));
		}

		[Fact]
		public void RegaloMueveLaGenerosidad()
		{
			Assert.Equal(1, Personalidad.Regalo(0, 100, 201));          // da poco de lo que tiene: +1
			Assert.Equal(1, Personalidad.Regalo(1, 100, 201));          // tope 1
			Assert.Equal(-2, Personalidad.Regalo(-3, 100, 201));        // desde −3 sube a −2
			Assert.Equal(0, Personalidad.Regalo(0, 100, 200));          // pasa·2 = queda: sin cambio
			Assert.Equal(0, Personalidad.Regalo(0, 100000, 300000));    // 100000 no cuenta
			Assert.Equal(1, Personalidad.Regalo(0, 99999, 300000));
			Assert.Equal(-1, Personalidad.Regalo(0, 100, 100));         // da todo lo que tenía: −1
			Assert.Equal(-1, Personalidad.Regalo(-1, 100, 50));         // tope −1
			Assert.Equal(2, Personalidad.Regalo(3, 100, 50));           // desde arriba sí baja
		}
	}
}
