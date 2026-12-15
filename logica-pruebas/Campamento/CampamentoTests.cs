using System.Collections.Generic;
using System.Linq;
using OpenArsenal.Logica.Campamento;
using OpenArsenal.Logica.Construccion;
using OpenArsenal.Logica.Economia;
using OpenArsenal.Logica.Terreno;
using OpenArsenal.Logica;
using Xunit;

namespace OpenArsenal.Logica.Tests
{
	// Banco «Campamento» (módulo de reglas logica/Campamento): fórmulas de la IA, cupos y producción, decisiones de la rotonda, distancia toroidal, nombres de ciudad y azar del exe. Oráculos: prueba_partida_todos.py, prueba_ciudades.py, prueba_azar.py (herramientas/cierre-pasos.py --banco modulo-reglas/campamento).
	public class CampamentoTests
	{
		sealed class AzarFijo : IAzar { readonly int v; public AzarFijo(int v) { this.v = v; } public int Siguiente(int max) => v % max; }

		// datos/escala-fuerzas.json: `VOLCAR=logica-pruebas/datos/escala-fuerzas.json diferencial/prueba_escala_fuerzas.py <exe> 200`: FUN_00423277 con la cautela
		// (registro +0x3d) 0/1/2 y fuerzas al azar.
		[Fact]
		public void LaCautelaEscalaLasFuerzasComoElExe()
		{
			using var doc = System.Text.Json.JsonDocument.Parse(System.IO.File.ReadAllText(System.IO.Path.Combine(System.AppContext.BaseDirectory, "datos", "escala-fuerzas.json")));
			var casos = doc.RootElement.EnumerateArray().ToList();
			Assert.NotEmpty(casos);
			foreach (var c in casos)
				Assert.Equal((c.GetProperty("propiaFinal").GetInt32(), c.GetProperty("amenazaFinal").GetInt32()),
					IA.EscalarFuerzas(c.GetProperty("cautela").GetInt32(), c.GetProperty("propia").GetInt32(), c.GetProperty("amenaza").GetInt32()));
			Assert.Equal(new[] { 0, 1, 2 }, casos.Select(c => c.GetProperty("cautela").GetInt32()).Distinct().OrderBy(x => x));
		}
	
		// FUN_004232ba (fase 7): fuerza propia de los grupos a < 15, los LISTOS aportan un tercio extra; umbral en unidades de 50

		// FUN_00425ef7: candidatas del plan

		sealed class Cola : IAzar
		{
			readonly Queue<int> q;
			public readonly List<int> Pedidos = new();
			public Cola(params int[] v) { q = new Queue<int>(v); }
			public int Siguiente(int max) { Pedidos.Add(max); return q.Dequeue(); }
		}

		[Fact]
		public void ListaPorRegion()
		{
			var a = new Cola(1);
			var l = NombresCiudad.Lista(2, a);
			Assert.Equal(new[] { 6 }, a.Pedidos);
			Assert.Equal("Durban", l[0]);
			var b = new Cola(16);
			var m = NombresCiudad.Lista(0, b);
			Assert.Equal(new[] { 19 }, b.Pedidos);
			Assert.Contains(" Santiago", m);         // sin recortar el espacio
			Assert.Equal("Oslo", NombresCiudad.Lista(1, new Cola(0))[0]);
		}

		[Fact]
		public void RepartirAlAzarSinRepetirYCortaA17()
		{
			var l = new List<string> { "A", "Bcdefghijklmnopqrstuv", "C" };
			var a = new Cola(1, 0, 0);
			var r = NombresCiudad.Repartir(4, l, a);
			Assert.Equal(new[] { 3, 2, 1 }, a.Pedidos);
			Assert.Equal(new[] { "Bcdefghijklmnopqr", "A", "C", null }, r);
		}

		static CostoProduccion? Tanque(string t) => t == "medium-tank" ? new CostoProduccion(3, 100, 50, 10) : (CostoProduccion?)null;
	
		[Fact]
		public void AsequibleExigeMasQueCadaCostoYQueEstePermitido()
		{
			var c = new CostoProduccion(10, 5000, 4000, 1000);          // FUN_0040ae3a: estrictamente mayor en los tres
			Assert.True(Asequibilidad.Asequible(10, true, c, 5001, 4001, 1001));
			Assert.False(Asequibilidad.Asequible(10, true, c, 5000, 4001, 1001));   // finanzas justas: no alcanza
			Assert.False(Asequibilidad.Asequible(10, true, c, 5001, 4000, 1001));   // metal justo
			Assert.False(Asequibilidad.Asequible(10, true, c, 5001, 4001, 1000));   // combustible justo
			Assert.False(Asequibilidad.Asequible(10, false, c, 9999, 9999, 9999));  // sin la investigación (vslot 0x138)
			Assert.False(Asequibilidad.Asequible(255, true, c, 9999, 9999, 9999));  // sin tipo
		}

		[Fact]
		public void ClasificarBlancoRotonda_PorTipo()
		{
			Assert.Equal(Decisiones.BlancoRotonda.A, Decisiones.ClasificarBlancoRotonda(1, false));
			Assert.Equal(Decisiones.BlancoRotonda.A, Decisiones.ClasificarBlancoRotonda(9, true));
			Assert.Equal(Decisiones.BlancoRotonda.Ninguno, Decisiones.ClasificarBlancoRotonda(10, false));  // HQ
			Assert.Equal(Decisiones.BlancoRotonda.Ninguno, Decisiones.ClasificarBlancoRotonda(12, true));   // mina
			Assert.Equal(Decisiones.BlancoRotonda.ArmaMontadaA, Decisiones.ClasificarBlancoRotonda(8, true)); // rotonde con arma
			Assert.Equal(Decisiones.BlancoRotonda.B, Decisiones.ClasificarBlancoRotonda(0, false));         // casa
		}

		[Theory]
		[InlineData(0, new[] { 417, 128, 257, 466, 927, 714, 539, 914 }, 1046162796)]
		[InlineData(0x124e, new[] { 883, 722, 579, 302, 47, 384, 771, 230 }, 580508520)]
		public void SecuenciaComoElExe(int semilla, int[] mil, int grande)
		{
			var a = new AzarExe(semilla);
			Assert.Equal(mil, Enumerable.Range(0, 8).Select(_ => a.Siguiente(1000)));
			Assert.Equal(grande, a.Siguiente(int.MaxValue));
		}

		[Fact]
		public void TopeMenorQueDosNoAvanza()
		{
			var a = new AzarExe(0);
			Assert.Equal((0, 0, 0), (a.Siguiente(1), a.Siguiente(0), a.Siguiente(-5)));
			Assert.Equal(417, a.Siguiente(1000));
		}

		[Fact]
		public void ElEstadoSeGuardaYSeRestaura()
		{
			var a = new AzarExe(0x124e);
			a.Siguiente(10);
			var b = new AzarExe(99);
			b.Restaurar(a.Estado());
			Assert.Equal(Enumerable.Range(0, 20).Select(_ => a.Siguiente(97)).ToArray(), Enumerable.Range(0, 20).Select(_ => b.Siguiente(97)).ToArray());
		}

		[Fact]
		public void LaPurgaDeAvistamientosQuitaSoloLoQueYaNoEsEnemigo()
		{
			var lista = new System.Collections.Generic.List<int> { 1, 2, 3, 4 };
			Avistamientos<int>.Purgar(lista, u => u % 2 == 0);
			Assert.Equal(new[] { 2, 4 }, lista);
			Avistamientos<int>.Purgar(lista, u => true);
			Assert.Equal(new[] { 2, 4 }, lista);
		}

		// datos/proximo-aereo.json: `VOLCAR=logica-pruebas/datos/proximo-aereo.json diferencial/prueba_proximo_aereo.py <exe> 300`: la fase 6 (FUN_00423f06) de un campamento de la
		// partida 04 con pesados y tácticos en sus grupos de aeródromo y combustible al azar; el intervalo es el tope que el exe le pide al azar (FUN_00471b0f).
		[Fact]
		public void ElIntervaloDeLaIncursionAereaEsElDelExe()
		{
			using var doc = System.Text.Json.JsonDocument.Parse(System.IO.File.ReadAllText(System.IO.Path.Combine(System.AppContext.BaseDirectory, "datos", "proximo-aereo.json")));
			var casos = doc.RootElement.EnumerateArray().ToList();
			Assert.NotEmpty(casos);
			foreach (var c in casos)
			{
				var n = c.GetProperty("pesados").GetInt32() + c.GetProperty("tacticos").GetInt32() / 2;
				var pedido = -1;
				var devuelto = IA.ProximoAereo(n, c.GetProperty("combustible").GetInt32(), tope => { pedido = tope; return 0; });
				Assert.Equal(c.GetProperty("intervalo").GetInt32(), pedido);
				Assert.Equal(pedido, devuelto);
			}

			Assert.Equal(new[] { 120, 240, 360, 480, 600 }, casos.Select(c => c.GetProperty("intervalo").GetInt32()).Distinct().OrderBy(x => x));
		}

[Fact]
		public void CandidatosProduccion_ReemplazaOAgrega()
		{
			// tipos 5 (clase 7, fuego 10), 6 (clase 7, fuego 30) → 6 reemplaza a 5; 7 (clase 7, fuego 20) no supera a 6 → se AGREGA
			var c = IA.CandidatosProduccion(new[] { (5, 7, 10), (6, 7, 30), (7, 7, 20), (8, 9, 5) });
			Assert.Equal(new[] { (6, 7), (7, 7), (8, 9) }, c.ToArray());
			// tope de 20 entradas
			Assert.Equal(20, IA.CandidatosProduccion(Enumerable.Range(0, 30).Select(k => (k, k, 1))).Count);
		}

[Fact]
		public void ElegirProduccion_BolsasDelExe()
		{
			var cand = new[] { (1, 2), (8, 5) };  // tipo 1 (camión, clase 2) y tipo 8 (clase 5)
			var g = new[] { ((System.Collections.Generic.IReadOnlyList<(int, int, int, int)>)new[] { (2, 3, 1, 0), (5, 4, 2, 1) }, false) };
			// mínimo: tipo 1 → (1−0)·2 = 2 entradas; tipo 8 → 2−1 = 1 → bolsa [1, 1, 8]: índice 2 → 8, índice 0 → 1
			Assert.Equal(8, IA.ElegirProduccion(cand, g, _ => 0, new AzarFijo(2)));
			Assert.Equal(1, IA.ElegirProduccion(cand, g, _ => 0, new AzarFijo(0)));
			// lo que ya producen otras fábricas se descuenta: con 1 camión en curso el mínimo del tipo 1 es 0 → bolsa [8] → siempre 8
			Assert.Equal(8, IA.ElegirProduccion(cand, g, t => t == 1 ? 1 : 0, new AzarFijo(5)));
			// mínimos cubiertos → bolsa del ALTO: tipo 1 → 3−1 = 2, tipo 8 → 4−2 = 2 (sin ×2) → [1, 1, 8, 8]
			var cubiertos = new[] { ((System.Collections.Generic.IReadOnlyList<(int, int, int, int)>)new[] { (2, 3, 1, 1), (5, 4, 2, 2) }, false) };
			Assert.Equal(8, IA.ElegirProduccion(cand, cubiertos, _ => 0, new AzarFijo(3)));
			// forzar el mínimo (+0x33 & 4): el alto usa el mínimo → nada que producir
			var forzado = new[] { ((System.Collections.Generic.IReadOnlyList<(int, int, int, int)>)new[] { (2, 3, 1, 1), (5, 4, 2, 2) }, true) };
			Assert.Null(IA.ElegirProduccion(cand, forzado, _ => 0, new AzarFijo(0)));
			// un grupo sin cupos abiertos de las clases candidatas no aporta
			var lleno = new[] { ((System.Collections.Generic.IReadOnlyList<(int, int, int, int)>)new[] { (2, 3, 1, 3), (9, 5, 5, 0) }, false) };
			Assert.Null(IA.ElegirProduccion(cand, lleno, _ => 0, new AzarFijo(0)));
			// tope de 100 entradas por bolsa
			var enorme = new[] { ((System.Collections.Generic.IReadOnlyList<(int, int, int, int)>)new[] { (2, 250, 200, 0) }, false) };
			Assert.Equal(1, IA.ElegirProduccion(new[] { (1, 2) }, enorme, _ => 0, new AzarFijo(99)));
		}
	}
}
