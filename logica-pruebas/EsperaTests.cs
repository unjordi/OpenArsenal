using System.Collections.Generic;
using OpenArsenal.Logica.Unidades;
using Xunit;

namespace OpenArsenal.Logica.Tests
{
	public class EsperaTests
	{
		sealed class Objeto : IPilaTrabajos
		{
			public readonly Dictionary<int, int> Vars = new();
			public readonly List<int> Pila = new();
			public bool EsUnidad { get; set; } = true;
			public byte Banderas33 { get; set; }
			public int Leer(int v) => Vars.TryGetValue(v, out var x) ? x : 0;
			public void Poner(int v, int x) => Vars[v] = x;
			public void Borrar(int v) => Vars.Remove(v);
			public void Empujar(int t) => Pila.Add(t);
			public void Sacar() => Pila.RemoveAt(Pila.Count - 1);
		}

		[Fact]
		public void EsperaNTicksYLuegoSacaElTrabajo()
		{
			var o = new Objeto { Banderas33 = 0x81 };
			o.Pila.Add(9);
			Espera.Ordenar(o, 2);
			Assert.Equal(new[] { 9, 4 }, o.Pila);
			Assert.Equal(2, o.Vars[0x14]);
			Espera.Paso(o);   // 2 → 1
			Espera.Paso(o);   // 1 → 0
			Assert.Equal(0, o.Vars[0x14]);
			Assert.Equal(0x83, o.Banderas33);           // esperando: +0x33 | 2, sin tocar los demás bits
			Assert.Equal(new[] { 9, 4 }, o.Pila);
			Espera.Paso(o);   // 0 → termina
			Assert.False(o.Vars.ContainsKey(0x14));
			Assert.Equal(new[] { 9 }, o.Pila);
			Assert.Equal(0x81, o.Banderas33);
		}

		[Fact]
		public void UnEdificioEsperaSinTocarLaBandera()
		{
			var o = new Objeto { EsUnidad = false, Banderas33 = 0 };
			Espera.Ordenar(o, 1);
			Espera.Paso(o);
			Assert.Equal(0, o.Banderas33);
			Espera.Paso(o);
			Assert.Empty(o.Pila);
			var e = new Objeto { EsUnidad = false, Banderas33 = 2 };
			Espera.Ordenar(e, 0);
			Espera.Paso(e);
			Assert.Equal(2, e.Banderas33);
		}
	}
}
