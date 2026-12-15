using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Logica.Interfaz;
using Xunit;

namespace OpenArsenal.Logica.Tests
{
	// FUN_0047c6d3 contra el exe: datos/suavizado.json lo vuelca `VOLCAR=logica-pruebas/datos/suavizado.json python3 diferencial/prueba_suavizado.py $EXE`
	// ([tabla, restante, velocidad, velocidad nueva del exe] sobre la rejilla de restantes y velocidades de los dos sentidos, con ceros y bordes).
	public class SuavizadoTests
	{
		static readonly short[][] Tablas = { Suavizado.Ventana, Suavizado.Conteo };

		/// <summary>Una ventana que se desliza o el conteo del bono acelera, frena o se detiene como el exe: con lo que falta delante acelera un escalón mientras la
		/// distancia de frenado alcance, y sin distancia o en sentido contrario frena al escalón anterior.</summary>
		[Fact]
		public void ElMovimientoSuavizadoEsElDelExe()
		{
			var casos = JsonSerializer.Deserialize<int[][]>(File.ReadAllText(Path.Combine(System.AppContext.BaseDirectory, "datos", "suavizado.json")));
			foreach (var c in casos)
				Assert.True(Suavizado.Paso(Tablas[c[0]], c[1], c[2]) == c[3], $"tabla {c[0]}, restante {c[1]}, velocidad {c[2]}: exe {c[3]}");
			// el volcado ejerce las tres salidas: acelera, mantiene o frena (a cero incluido) y el sentido contrario
			Assert.Contains(casos, c => c[1] != 0 && c[2] >= 0 && c[3] > c[2]);
			Assert.Contains(casos, c => c[2] != 0 && c[3] == 0);
			Assert.Contains(casos, c => c[1] * c[2] < 0 && System.Math.Abs(c[3]) < System.Math.Abs(c[2]));
			Assert.Contains(casos, c => c[1] != 0 && c[1] * c[2] > 0 && c[3] == c[2]);
		}
	}
}
