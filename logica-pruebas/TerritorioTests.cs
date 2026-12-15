using OpenArsenal.Logica.Terreno;
using Xunit;

namespace OpenArsenal.Logica.Tests
{
	public class TerritorioTests
	{
		static Territorio Nuevo() => new Territorio(20, 20, (x, y) => x >= 0 && y >= 0 && x < 20 && y < 20);

		// FUN_0040a712 contra el exe: datos/territorio-reclamar.json lo vuelca `VOLCAR=logica-pruebas/datos/territorio-reclamar.json python3
		// diferencial/prueba_territorio_reclamar.py $EXE` ([ancho, alto, [[dueño, x, y, n]…], dueño de cada celda (0xff libre), cuenta de los 8 dueños]).
		/// <summary>Un edificio que reclama su huella n×n la sobrescribe con su dueño (también al otro lado del borde del mapa) y ajusta el contador de celdas de cada
		/// dueño, como el exe, sobre secuencias de reclamos que se pisan.</summary>
		[Fact]
		public void ReclamarLaHuellaEsComoElExe()
		{
			var casos = System.Text.Json.JsonSerializer.Deserialize<System.Text.Json.JsonElement[][]>(System.IO.File.ReadAllText(
				System.IO.Path.Combine(System.AppContext.BaseDirectory, "datos", "territorio-reclamar.json")));
			Assert.NotEmpty(casos);
			static int[] V(System.Text.Json.JsonElement e) => System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(e.EnumerateArray(), v => v.GetInt32()));
			var pisados = 0;
			foreach (var c in casos)
			{
				int w = c[0].GetInt32(), h = c[1].GetInt32();
				var t = new Territorio(w, h);
				foreach (var r in c[2].EnumerateArray())
				{
					var v = V(r);
					t.Reclamar(v[0], v[1], v[2], v[3]);
				}

				var celdas = V(c[3]); var cuentas = V(c[4]);
				for (var y = 0; y < h; y++)
					for (var x = 0; x < w; x++)
						Assert.True(t.Dueno(x, y) == (celdas[x + y * w] == 0xff ? -1 : celdas[x + y * w]), $"celda ({x},{y}): remake {t.Dueno(x, y)}, exe {celdas[x + y * w]}");
				for (var j = 0; j < 8; j++)
					Assert.True(t.Cuenta(j) == cuentas[j], $"cuenta del dueño {j}: remake {t.Cuenta(j)}, exe {cuentas[j]}");
				if (c[2].GetArrayLength() > 1 && System.Linq.Enumerable.Any(cuentas, n => n < 0) == false)
					pisados++;
			}

			Assert.True(pisados > 20, $"sin ejercer: {pisados} secuencias con reclamos que se pisan");
		}

		[Fact]
		public void ReclamarAvisaCadaCeldaYRespetaAlAjeno()
		{
			var t = Nuevo();
			var cambios = 0;
			t.Cambio += (x, y) => cambios++;
			t.Reclamar(1, 0, 0, 3);
			Assert.Equal(9, cambios);
			t.Reclamar(0, 1, 1, 3, respetarAjeno: true);
			Assert.Equal(1, t.Dueno(1, 1));
			Assert.Equal(0, t.Dueno(3, 3));
		}

		[Fact]
		public void ReinundarSimultaneoElPrimeroGanaYAnillos()
		{
			var t = Nuevo();
			// dos edificios 1×1 en (5,5) y (9,5), tierra en todo el mapa, 2 anillos (FUN_0040a8be)
			t.Reinundar(new[] { (0, 5, 5, 1), (1, 9, 5, 1) }, 2, (x, y) => 2);
			Assert.Equal(0, t.Dueno(7, 5));    // a distancia 2 de los dos: llega primero la semilla del 0 (orden de fuentes)
			Assert.Equal(1, t.Dueno(8, 5));
			Assert.Equal(0, t.Dueno(3, 5));    // anillo 2
			Assert.Equal(-1, t.Dueno(2, 5));   // anillo 3: fuera
			Assert.Equal(25, t.Cuenta(0));      // su cuadro 5×5 completo (la columna x = 7 disputada es suya)
			Assert.Equal(20, t.Cuenta(1));
		}

		[Fact]
		public void ReinundarLiberaAisladasSinDescontarYLimpiaLaZona()
		{
			var t = Nuevo();
			t.Reclamar(3, 0, 0, 2);            // territorio viejo del 3 dentro de la zona
			var antes = t.Cuenta(3);
			// edificio 1×1 del 0 rodeado de agua salvo él mismo: su celda queda AISLADA → libre, pero el contador no baja
			t.Reinundar(new[] { (0, 10, 10, 1) }, 6, (x, y) => (x == 10 && y == 10) ? 2 : 0, (0, 0, 15, 15));
			Assert.Equal(-1, t.Dueno(10, 10));
			Assert.Equal(1, t.Cuenta(0));
			Assert.Equal(-1, t.Dueno(0, 0));   // zona limpia (FUN_0040aae1): el viejo del 3 se borra y SÍ descuenta
			Assert.Equal(antes - 4, t.Cuenta(3));
		}
	}
}
