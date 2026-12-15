using System.Collections.Generic;
using OpenArsenal.Motor.Infra;
using Xunit;

namespace OpenArsenal.Motor.Tests
{
	// Búsquedas sobre las listas globales de objetos con sus cursores, valores del exe (prueba_adf.py, escrituras: objetos, caso 289 de la
	// semilla 16): la búsqueda por id deja el cursor de edificios en el hallado y el recorrido de edificios sigue desde ahí.
	public class ObjetosTests
	{
		sealed class Ob : IObjetoExe
		{
			public uint Id { get; init; }
			public int Tipo { get; init; }
			public int Dueno { get; init; }
			public object Dentro;
			public object Enlace(int rol) => rol == 7 ? Dentro : null;
		}

		static (ListasObjetos L, List<Ob> Todos) Armar()
		{
			// id:tipo:dueño por lista, en el orden de FUN_004590c0
			int[][][] spec =
			{
				new[] { new[] { 490, 10, 7 } },
				new[] { new[] { 1, 10, 3 }, new[] { 2231, 13, 2 }, new[] { 1147, 1, 6 }, new[] { 1, 7, 3 } },
				new[] { new[] { 3, 5, 6 }, new[] { 3, 11, 0 }, new[] { 2, 14, 2 }, new[] { 2, 0, 7 } },
				new[] { new[] { 1, 5, 2 }, new[] { 2502, 14, 6 }, new[] { 2, 0, 4 }, new[] { 2417, 4, 2 } },
				new[] { new[] { 2, 15, 3 }, new[] { 2873, 10, 5 }, new[] { 1, 6, 5 } },
			};
			var l = new ListasObjetos();
			var todos = new List<Ob>();
			for (var k = 0; k < 5; k++)
			{
				foreach (var x in spec[k])
				{
					var o = new Ob { Id = (uint)x[0], Tipo = x[1], Dueno = x[2] };
					todos.Add(o);
					l.Listas[k].Add(o);
				}

				l.Cursores[k] = l.Listas[k].Count - 1;   // en el último dado de alta (FUN_004438e5)
			}

			return (l, todos);
		}

		[Fact]
		public void LaBusquedaPorIdMueveElCursorDeEdificiosComoElExe()
		{
			var (l, t) = Armar();
			Assert.Null(l.SiguienteEdificio(6, 4));
			Assert.Same(t[7], l.PorId(2));                 // no está en tierra ni en edificios: la tercera lista
			Assert.Null(l.SiguienteEdificio(7, 6));        // el cursor de edificios quedó en el centinela
			Assert.Null(l.PrimerEdificio(11, 7));
			Assert.Same(t[1], l.PorId(1));                 // el primero con id 1 está en edificios: el cursor queda en él
			Assert.Same(t[3], l.SiguienteEdificio(1, 6));  // y el recorrido sigue desde él
			Assert.Same(ListasObjetos.Invalido, l.PorId(-1));
			Assert.Null(l.PorId(0));
		}

		[Fact]
		public void ResolverLosEnlacesComoElExe()
		{
			// prueba_adf.py, escrituras: resolver (caso 0 de la semilla 16): ids por lista y enlaces (rol, id) de cada objeto
			uint[][] ids = { new uint[] { 2, 3, 1 }, new uint[] { 1, 3 }, new uint[] { 2 }, new uint[] { 3, 1888 }, new uint[0] };
			var enl = new (ushort, uint)[][]
			{
				new (ushort, uint)[] { (1, 1888), (62, 2), (60, 3) }, new (ushort, uint)[] { (10, 1888), (2, 1), (29, 3) },
				new (ushort, uint)[] { (4, 0), (5, 673) }, new (ushort, uint)[] { (40, 1888), (9, 1), (40, 3) }, new (ushort, uint)[0],
				new (ushort, uint)[0], new (ushort, uint)[] { (1, 3) }, new (ushort, uint)[0],
			};
			var l = new ListasObjetos();
			var t = new List<Ob>();
			for (var k = 0; k < 5; k++)
			{
				foreach (var id in ids[k])
				{
					var o = new Ob { Id = id };
					t.Add(o);
					l.Listas[k].Add(o);
				}

				l.Cursores[k] = System.Math.Max(ids[k].Length - 1, 0);
			}

			var res = new Dictionary<IObjetoExe, List<(int Rol, object Objeto)>>();
			l.ResolverTodos(o => res[o] = l.Resolver(enl[t.IndexOf((Ob)o)]));
			Assert.Equal(new (int, object)[] { (1, t[7]), (62, t[0]), (60, t[1]) }, res[t[0]]);
			Assert.Equal(new (int, object)[] { (10, t[7]), (2, t[2]), (29, t[1]) }, res[t[1]]);   // FUN_004591ca vuelve al objeto tras cada búsqueda
			Assert.Equal(new (int, object)[] { (4, null), (5, null) }, res[t[2]]);
			Assert.Equal(new (int, object)[] { (40, t[7]), (9, t[2]), (40, t[1]) }, res[t[3]]);
			Assert.Equal(new (int, object)[] { (1, t[1]) }, res[t[6]]);
			Assert.Equal(new[] { 1, 2, 1, 1, 0 }, l.Cursores);   // tierra y DAT_004c7e80 donde las dejó la última búsqueda; las demás en el centinela
		}

		[Fact]
		public void ContarAdentroCuentaElEnlaceDeRol7()
		{
			var (l, t) = Armar();
			t[13].Dentro = t[1];
			t[15].Dentro = t[1];
			t[14].Dentro = t[2];
			Assert.Equal(2, l.ContarAdentro(t[1]));
			Assert.Equal(1, l.ContarAdentro(t[2]));
			Assert.Equal(0, l.ContarAdentro(t[0]));
			Assert.Equal(3, l.Cursores[ListasObjetos.Adentro]);
		}
	}
}
