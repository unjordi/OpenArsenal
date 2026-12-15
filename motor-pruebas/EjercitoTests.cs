using System.Linq;
using Xunit;

namespace OpenArsenal.Motor.Tests
{
	// Ejército inicial de la CPU al empezar con rangos (Partida.DesplegarEjercito = FUN_0044f203; diferencial EJERCITO=1 … 1500 iguales).
	// Partida 04: jefes de la CPU con rango 11 (campamentos 3 y 5) y 15 (6 y 7); el humano (2) y los ausentes (0, 1, 4) no despliegan.
	public class EjercitoTests
	{
		static Partida Partida04() => (Partida)typeof(OrdenesTests).GetMethod("Partida04", System.Reflection.BindingFlags.NonPublic
			| System.Reflection.BindingFlags.Static).Invoke(null, new object[] { (System.Action<Partida>)(_ => { }), null });

		// Cada CPU presente recibe todo su ejército alrededor de su HQ y nadie más recibe nada. Valores del exe.
		[ConRecursosFact]
		public void SoloLasCpuPresentesDesplieganSuEjercito()
		{
			var p = Partida04();
			var id0 = p.SiguienteId;
			p.DesplegarEjercito();
			var nuevas = p.Unidades.Where(u => u.Id >= id0).ToList();
			Assert.Equal(new[] { (3, 25), (5, 25), (6, 45), (7, 45) }, nuevas.GroupBy(u => u.Dueno).OrderBy(g => g.Key).Select(g => (g.Key, g.Count())));
			Assert.All(nuevas, u => Assert.Contains(u, p.Tierra.Select(o => o is Unidades.Camion c ? c.Cuerpo : o as Unidades.Unidad)));
		}

		// La primera unidad del campamento 3 (rango 11: defensivo 3, ofensivo 3) es un Gas Truck en la celda del HQ con el defensivo y su
		// XP (FUN_00419ada) pero sin ofensivo (no es armada); el Medium Tank 2474 lleva los dos. Nombre de la base de su nación. Valores del exe.
		[ConRecursosFact]
		public void CadaUnidadNaceConElNivelDeSuRango()
		{
			var p = Partida04();
			p.DesplegarEjercito();
			var g = p.Unidades.Single(u => u.Id == 2463);
			Assert.Equal((2, 237 | 156 << 8, 3, 424), (g.Tipo, g.Movil.Celda, g.Dueno, g.Nombre));
			Assert.Equal((3, 80, 0, 0), (g.Xp.NivelDef, g.Xp.XpDef, g.Xp.NivelOf, g.Xp.XpOf));
			var t = p.Unidades.Single(u => u.Id == 2474);
			Assert.Equal((10, 237 | 158 << 8), (t.Tipo, t.Movil.Celda));
			Assert.Equal((3, 240, 3, 384), (t.Xp.NivelDef, t.Xp.XpDef, t.Xp.NivelOf, t.Xp.XpOf));
		}

		// Los veteranos del perfil del humano (FUN_0044f117) salen con el comando 0x19 y la sesión local los crea al empezar el ciclo
		// siguiente (FUN_0044d6e9): antes del tick no hay ninguno; después, cada uno con su tipo y sus niveles, en celdas distintas de tierra
		// a lo más a 15 del HQ del humano, en la lista de tierra; el nombre de la lista se conserva y el 0 o el que queda fuera se sortea.
		[ConRecursosFact]
		public void LosVeteranosDelHumanoLleganAlCicloSiguiente()
		{
			var p = Partida04();
			var id0 = p.SiguienteId;
			p.DesplegarVeteranos(new (byte, byte, byte, ushort)[] { (9, 2, 1, 5), (4, 0, 3, 0), (10, 4, 4, 9999) });
			Assert.DoesNotContain(p.Unidades, u => u.Id >= id0);
			Assert.Equal(3, p.VeteranosPendientes.Count);
			p.Tick();
			var v = p.Unidades.Where(u => u.Id >= id0 && u.Dueno == 2).OrderBy(u => u.Id).ToList();
			Assert.Equal(new[] { (9, 1, 2), (4, 3, 0), (10, 4, 4) }, v.Select(u => (u.Tipo, u.Xp.NivelDef, u.Xp.NivelOf)));
			Assert.Equal(5, v[0].Nombre);
			Assert.NotEqual(0, v[1].Nombre);
			Assert.NotEqual(9999, v[2].Nombre);
			Assert.Equal(3, v.Select(u => u.Movil.Celda).Distinct().Count());
			var hq = p.EntradaHqDe(2);
			Assert.All(v, u =>
			{
				int x = u.Movil.Celda & 0xff, y = u.Movil.Celda >> 8 & 0xff;
				Assert.True(p.Mundo.Pasable(1, x, y));
				Assert.True(p.Mundo.Distancia(x, y, hq & 0xff, hq >> 8 & 0xff) <= 15);
				Assert.Contains(u, p.Tierra.Select(o => o is Unidades.Camion c ? c.Cuerpo : o as Unidades.Unidad));
			});
			Assert.Empty(p.VeteranosPendientes);
		}
	}
}
