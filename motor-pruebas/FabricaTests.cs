using System.Linq;
using OpenArsenal.Logica.Economia;
using OpenArsenal.Motor.Unidades;
using Xunit;

namespace OpenArsenal.Motor.Tests
{
	// Producción de un edificio (FUN_0040c178 / FUN_0040aead / FUN_0040b42b), comparada con el exe en
	// diferencial/prueba_fabrica.py y, en la partida 04, en prueba_partida_todos.py.
	public class FabricaTests
	{
		sealed class Campamento : IPartidaFabrica
		{
			public int Finanzas, Metal, Combustible;
			public readonly LibroRecursos Libro = new();
			public uint R504;
			ref int Reg(Recurso r) => ref r == Recurso.Finanzas ? ref Finanzas : ref r == Recurso.Metal ? ref Metal : ref Combustible;
			public bool Verificar(int d, Recurso r, int c) => Libro.Verificar(r, c, Reg(r));
			public void Cobrar(int d, Recurso r, int c) => Reg(r) = Reg(r) < (c & 0xffff) ? 0 : Reg(r) - (c & 0xffff);
			public void Abonar(int d, Recurso r, int c)
			{
				Libro.Ingresar(r, c);
				Reg(r) += c & 0xffff;
			}
			public void MarcarRegistro504(int d, uint b) => R504 |= b;
			public bool EnGuerra(int a, int b) => false;
			public void MarcarAgresion(int a, int v) { }
			public object Objeto(uint id) => null;
			public bool Enlace(object o, int rol, out object x) { x = null; return false; }
			public int DuenoDe(object o) => 0xff;
			public Mundo Mundo => null;
			public Unidad CrearUnidad(int tipo, int dueno, int duenoOriginal, int celda, int rumbo) => null;
			public void MeterAdentro(Unidad u) { }
			public bool Investigado(int dueno, int tecnologia) => false;
			public Unidad AdentroDe(OpenArsenal.Motor.Unidades.Edificio e) => null;
			public void Sacar(Unidad u, OpenArsenal.Motor.Unidades.Edificio e, int destino, int rumbo) { }
		}

		static Edificio Fabrica(int encargo)
		{
			var e = new Edificio(1, 0, 0) { Encargo = encargo, Banderas = 0x100 };
			e.CrearPartes();
			return e;
		}

		[Fact]
		public void ArrancaYCobraElRemanenteEnElPrimerPaso()
		{
			// Bulldozer: 30 pasos, finanzas 2000, combustible 5000, metal 3000 → el primer paso cobra 2000 − 66·30 = 20, 5000 − 166·30 = 20
			// y 3000 − 100·30 = 0; los siguientes, 66 / 166 / 100
			var c = new Campamento { Finanzas = 10000, Metal = 10000, Combustible = 10000 };
			var e = Fabrica(0);
			Unidades.Fabrica.Tick(e, c);   // arranca
			Assert.Equal(new[] { 0x21, 0x24, 0x23, 0x25 }, e.Trabajos.Pila());
			Assert.Equal(new[] { (0x11, 0), (0xf, 0), (0x10, 0), (9, 30), (10, 30), (0xc, 0) }, e.Trabajos.Variables());
			Unidades.Fabrica.Tick(e, c);
			Assert.Equal((9980, 10000, 9980), (c.Finanzas, c.Metal, c.Combustible));
			Assert.Equal(29, e.Trabajos.Leer(9));
			Unidades.Fabrica.Tick(e, c);
			Assert.Equal((9914, 9900, 9814), (c.Finanzas, c.Metal, c.Combustible));
			Assert.Equal((86, 100, 186), (e.Trabajos.Leer(0xf), e.Trabajos.Leer(0x10), e.Trabajos.Leer(0x11)));
		}

		[Fact]
		public void SinMetalEsperaYSoloAnotaElGastoDeMetal()
		{
			var c = new Campamento { Finanzas = 10000, Metal = 50, Combustible = 10000 };
			var e = Fabrica(0);
			Unidades.Fabrica.Tick(e, c);
			Unidades.Fabrica.Tick(e, c);   // primer paso: metal 0 → alcanza
			Unidades.Fabrica.Tick(e, c);   // 100 de metal: no alcanza
			Assert.Equal(0x40, e.Banderas33 & 0x40);
			Assert.Equal((9980, 50, 9980), (c.Finanzas, c.Metal, c.Combustible));
			Assert.Equal((20, 100, 20), (c.Libro.Gasto(Recurso.Finanzas), c.Libro.Gasto(Recurso.Metal), c.Libro.Gasto(Recurso.Combustible)));
			Assert.Equal(29, e.Trabajos.Leer(9));
		}

		[Fact]
		public void EncargoCambiadoReembolsaYAborta()
		{
			var c = new Campamento();
			var e = Fabrica(5);
			e.Banderas = 0x10000100;
			e.Trabajos.Importar(new[] { 0x21, 0x24, 0x23, 0x25 }, new[] { (0xc, 4), (0xf, 700), (0x10, 300), (0x11, 50) }, Enumerable.Empty<(int, object)>());
			Unidades.Fabrica.Tick(e, c);
			Assert.Equal((700, 300, 50), (c.Finanzas, c.Metal, c.Combustible));
			Assert.Empty(e.Trabajos.Pila());
			Assert.Empty(e.Trabajos.Variables());
			Assert.Equal(0, e.Banderas33 & 0x10);
		}

		[Fact]
		public void LaPuertaEsperaAQueTermineSuAnimacion()
		{
			var c = new Campamento();
			var e = Fabrica(0xff);
			e.Trabajos.Importar(new[] { 0x25, 0x24, 0x23, 0x25 }, Enumerable.Empty<(int, int)>(), Enumerable.Empty<(int, object)>());
			Unidades.Fabrica.Tick(e, c);   // cierra: anima la puerta en reversa (16 cuadros, 2 ticks c/u)
			for (var t = 0; t < 26; t++)
				Efectos.Efecto.TickLista(e.Partes, 0, 0);
			Unidades.Fabrica.Tick(e, c);   // abrir: la puerta aún se anima → espera
			Assert.Equal(0x24, e.Trabajos.Actual);
			for (var t = 0; t < 26; t++)
				Efectos.Efecto.TickLista(e.Partes, 0, 0);
			Unidades.Fabrica.Tick(e, c);
			Assert.Equal(0x23, e.Trabajos.Actual);
		}
	}
}
