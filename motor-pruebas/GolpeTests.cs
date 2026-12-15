using System.Collections.Generic;
using System.IO;
using OpenArsenal.Motor.Archivos;
using OpenArsenal.Motor.Unidades;
using Xunit;
using Unidad = OpenArsenal.Motor.Unidades.Unidad;
using Edificio = OpenArsenal.Motor.Unidades.Edificio;

namespace OpenArsenal.Motor.Tests
{
	// Casos medidos en el exe (FUN_00419724 sobre objetos reales; el barrido es diferencial/prueba_golpe.py).
	public class GolpeTests
	{
		static Mundo MarketGarden()
		{
			for (var d = new DirectoryInfo(System.AppContext.BaseDirectory); d != null; d = d.Parent)
			{
				var f = Path.Combine(d.FullName, "recursos", "V2", "mapas", "market garden.agf");
				if (File.Exists(f))
					return new Mundo(Escenario.Leer(f));
			}

			Assert.Fail("falta recursos/V2/mapas/market garden.agf (submódulo privado)");
			return null;
		}

		static Unidad Nueva(Mundo m, int tipo, int dueno, int x, int y) =>
			new(tipo, new Movil(m, new Ocupacion(), tipo, x, y, ocupar: false) { Dueno = dueno }) { Dueno = dueno };

		[ConRecursosFact]
		public void BajaDeLaCuartaParteDiceDolorYElAtacanteAnotaXp()
		{
			var m = MarketGarden();
			var v = Nueva(m, 46, 0, 80, 50);
			v.Vida = 11;
			v.Movil.Banderas = (Movil.Estado)0x8000;
			v.Xp.Restaurar(2, 1778, 0, 0);
			var a = Nueva(m, 48, 5, 78, 49);
			a.Xp.Restaurar(4, 605, 1, 517);
			var ev = new List<string>();
			v.Reportar = (_, _) => ev.Add("reporte");
			v.Golpe(9, a, new Unidad.EfectosGolpe
			{
				Guerra = (_, _) => true, Voz = (u, id, c) => ev.Add($"voz {id} {string.Join('/', c)}"),
			});
			Assert.Equal((6, 1783, 3), (v.Vida, v.Xp.XpDef, v.Xp.NivelDef));
			Assert.Equal((518, 2), (a.Xp.XpOf, a.Xp.NivelOf));
			Assert.Same(a, v.Trabajos.Enlace<Unidad>(0x17));
			Assert.Equal(new[] { "voz 10 ", "reporte" }, ev);   // el Air Fighter (46) no tiene conjunto de daño
		}

		// Conjuntos de voz del golpe: dolor = vslot 0x270 de la víctima (tabla de unidades +0x4a), derribo = vslot 0x26c del atacante (+0x46);
		// clips de docs/voces-unidades.csv (conjuntos-sonido.py sobre el inicializador FUN_0041b3d6 del exe)
		[ConRecursosFact]
		public void LaVozDelGolpeUsaElConjuntoDeLaVictimaYElDelAtacante()
		{
			var m = MarketGarden();
			var v = Nueva(m, 10, 0, 80, 50);
			var a = Nueva(m, 9, 1, 81, 50);
			var ev = new List<string>();
			var efectos = new Unidad.EfectosGolpe { Voz = (u, id, c) => ev.Add($"{(u == a ? "a" : "v")} {id} {string.Join('/', c)}") };
			v.Vida = v.VidaMax >> 1;
			v.Golpe(10, a, efectos);
			v.Vida = 1;
			v.Golpe(100, a, efectos);
			Assert.Equal(new[] { "v 10 tan2 aie1/tan2 aie2/tan2 aie3", "a 75 tan1 xtr2/tan1 xtr4" }, ev);
		}

		[ConRecursosFact]
		public void SinGuerraNoHayXpOfensivaNiAnotacion()
		{
			var m = MarketGarden();
			var v = Nueva(m, 9, 0, 80, 50);
			v.Vida = v.VidaMax;
			var a = Nueva(m, 9, 1, 81, 50);
			v.Golpe(100, a, new Unidad.EfectosGolpe());
			Assert.True(v.Vida < v.VidaMax);
			Assert.Equal(0, a.Xp.XpOf);
			Assert.Null(v.Trabajos.Enlace<Unidad>(5));
		}

		// GOLPE A UN EDIFICIO (FUN_0040bff2), casos medidos en el exe (diferencial/prueba_golpe_edificio.py): la rotonda (blindaje 50) baja de
		// 213 a 209, ya bajo la mitad de 600 se incendia (fuego chico 0x314: 4 partes, +0x30 |= 0x800000, atacante en el enlace 0x19) y el
		// atacante gana 8 · 40 / 100 de XP ofensiva; el búnker con campamento registra al atacante en sus avistamientos.
		[ConRecursosFact]
		public void EdificioBajoLaMitadSeIncendiaYElAtacanteGanaXp()
		{
			var m = MarketGarden();
			var e = new Edificio(8, 83, 61) { Vida = 213, Banderas = 0x82, Dueno = 3 };
			var a = Nueva(m, 37, 5, 78, 57);
			a.Xp.Restaurar(0, 0, 0, 862);
			var ev = new List<string>();
			var avistados = new List<Unidad>();
			e.Golpe(8, a, new Edificio.EfectosGolpe
			{
				Mundo = m, Guerra = (_, _) => true, Morir = _ => ev.Add("muere"), Avistar = (_, x) => avistados.Add((Unidad)x), Aviso = _ => ev.Add("aviso"),
			});
			Assert.Equal((209, 0x800082u, 863, 1), (e.Vida, e.Banderas, a.Xp.XpOf, a.Xp.NivelOf));
			Assert.Equal(new[] { (5, (object)a), (0x19, a) }, e.Trabajos.Enlaces());
			Assert.Equal(4, e.Partes.Count);
			Assert.Equal(new[] { "aviso" }, ev);
		}

		[ConRecursosFact]
		public void EdificioDestruidoPuntuaYMuere()
		{
			var m = MarketGarden();
			var e = new Edificio(3, 116, 145) { Vida = 137, Banderas = 0x1800002, Dueno = 3 };
			var a = Nueva(m, 38, 6, 122, 140);
			a.Xp.Restaurar(0, 0, 1, 2962);
			a.Movil.Banderas = (Movil.Estado)4;
			var ev = new List<string>();
			e.Golpe(515, a, new Edificio.EfectosGolpe
			{
				Mundo = m, Guerra = (_, _) => true, Morir = _ => ev.Add("muere"), Puntuacion = (_, _) => ev.Add("puntua"), Aviso = _ => ev.Add("aviso"),
			});
			Assert.Equal((0, 3054, 2), (e.Vida, a.Xp.XpOf, a.Xp.NivelOf));
			Assert.Equal(new[] { "puntua", "muere", "aviso" }, ev);
		}
	}
}
