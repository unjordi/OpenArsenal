using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Presentacion.Vista;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Vista
{
	// Huella de colocación contra el exe: datos/huella.json lo genera `herramientas/vista-capas.py <exe> huella` (FUN_00458af2 con un
	// objeto falso a colocar: lado, tipo y celdas válidas al azar, finanzas alrededor del costo real del tipo, ícono y editor al azar;
	// rectángulos y sprites anotados en orden).
	public class PutBuildShapeTests
	{
		sealed record Caso(int n, int tipo, int x, int y, uint finanzas, uint costo, int icono, bool editor, int[][] validas, int[][] llamadas, int capa);

		static Caso[] Casos() => JsonSerializer.Deserialize<Caso[]>(File.ReadAllText(Path.Combine(System.AppContext.BaseDirectory, "Vista", "datos", "huella.json")));

		static string[] Remake(Caso c)
		{
			var (t, s) = PutBuildShape.Dibujar(c.n, c.x, c.y, c.finanzas, c.costo, c.editor, c.icono != 0,
				(dx, dy) => c.validas.Any(v => v[0] == dx && v[1] == dy));
			return t.Select(r => $"0,{r.X},{r.Y},{r.Ancho},{r.Alto},{r.Color}").Concat(s.Select(d => $"1,{d.Indice},{d.X},{d.Y},{d.Dueno}")).ToArray();
		}

		[Fact]
		public void LaHuellaSePintaComoEnElExe()
		{
			var casos = Casos();
			Assert.Contains(casos, c => c.editor);
			Assert.NotEmpty(casos);
			Assert.Contains(casos, c => !c.editor && c.finanzas < c.costo);    // sin fondos
			Assert.Contains(casos, c => !c.editor && c.finanzas >= c.costo);
			Assert.Contains(casos, c => c.validas.Length == 0);                // ninguna celda válida
			Assert.Contains(casos, c => c.validas.Length > 0);
			Assert.All(casos, c => Assert.Equal(c.capa, PutBuildShape.Capa));   // la lista de dibujo que le pone su constructor en el exe
			foreach (var c in casos)
				Assert.Equal(c.llamadas.Select(l => string.Join(",", l)), Remake(c));
		}
	}
}
