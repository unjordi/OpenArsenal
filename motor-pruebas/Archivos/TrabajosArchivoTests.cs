using System.Linq;
using OpenArsenal.Motor.Unidades;
using Xunit;

namespace OpenArsenal.Motor.Tests
{
	// Estado de trabajos leído de un archivo: el exe da de alta cada enlace al frente y sin buscar (FUN_00458ec6 → 0x1fc).
	public class TrabajosArchivoTests
	{
		[Fact]
		public void UnRolRepetidoDelArchivoQuedaDosVecesYLaLecturaDaElUltimo()
		{
			var a = new object();
			var b = new object();
			var c = new object();
			var t = new Trabajos();
			t.ImportarDelArchivo(new int[0], new (int, int)[0], new (int, object)[] { (8, a), (4, c), (8, b) });
			Assert.Equal(3, t.Enlaces().Count());
			Assert.Same(b, t.Enlace<object>(8));   // 0x1f8 desde el frente: el último del archivo
			Assert.Equal(new object[] { b, c, a }, t.Enlaces().Select(e => e.Objeto).ToArray());   // el orden con el que se vuelven a escribir
		}

		[Fact]
		public void CopiarElEstadoConservaLosRolesRepetidos()
		{
			var a = new object();
			var b = new object();
			var t = new Trabajos();
			t.ImportarDelArchivo(new int[0], new (int, int)[0], new (int, object)[] { (8, a), (8, b) });
			var u = new Trabajos();
			u.Importar(t.Pila(), t.Variables(), t.Enlaces());
			Assert.Equal(new object[] { b, a }, u.Enlaces().Select(e => e.Objeto).ToArray());
		}
	}
}
