using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Motor.Archivos;
using OpenArsenal.Motor.Unidades;
using Xunit;

namespace OpenArsenal.Motor.Tests
{
	/// <summary>Contratos de una unidad de tierra comparados con el exe: lo que el constructor (FUN_00417936) y el alta 0x268 (FUN_0042c37a) le dejan
	/// al nacer (torreta +0x70, vacío +0x30 &amp; 0x40, vida +0x26, combustible +0x52 y sprite +0x14 de la tabla de unidades) y los tiles que su conjunto
	/// de pasabilidad (FUN_0041b3d6, +0x50 del registro) admite. Datos: CAPTURA=motor-pruebas/datos/constructores-exe.json diferencial/prueba_constructores.py EXE
	/// y CAPTURA=motor-pruebas/datos/pasabilidad-exe.json diferencial/prueba_pasabilidad.py EXE.</summary>
	static class NaceDelConstructor
	{
		sealed record Fila(int tipo, int torreta, int vacio, int sprite, int combustible, int vida);
		sealed record Tiles(int tipo, int[] tiles);

		static DirectoryInfo Raiz()
		{
			var d = new DirectoryInfo(AppContext.BaseDirectory);
			while (!File.Exists(Path.Combine(d.FullName, "motor-pruebas", "datos", "constructores-exe.json")))
				d = d.Parent;
			return d;
		}

		static T[] Datos<T>(string archivo) =>
			JsonSerializer.Deserialize<T[]>(File.ReadAllText(Path.Combine(Raiz().FullName, "motor-pruebas", "datos", archivo)));

		static Partida PartidaDe04()
		{
			var raiz = new DirectoryInfo(AppContext.BaseDirectory);
			while (!File.Exists(Path.Combine(raiz.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam")))
				raiz = raiz.Parent;
			return new Partida(Escenario.Leer(Path.Combine(raiz.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam")));
		}

		public static void Torreta(int tipo)
		{
			var f = Datos<Fila>("constructores-exe.json");
			Assert.Equal(55, f.Length);
			Assert.Equal(tipo, f[tipo].tipo);
			Assert.Equal(f[tipo].torreta, OpenArsenal.Motor.Unidades.Unidad.TorretaInicial(tipo));
			Assert.Equal(f[tipo].vacio != 0, OpenArsenal.Motor.Unidades.Unidad.NaceVacio(tipo));
		}

		public static void Tabla(int tipo)
		{
			var f = Datos<Fila>("constructores-exe.json")[tipo];
			var u = ((IPartidaFabrica)PartidaDe04()).CrearUnidad(tipo, 4, 4, 13 | 8 << 8, 0);
			Assert.Equal(f.vida, u.Vida);
			Assert.Equal(f.sprite, u.Sprite);
			Assert.Equal(f.combustible, (int)u.Movil.Combustible);
		}

		public static void Pasabilidad(int tipo)
		{
			var admite = Datos<Tiles>("pasabilidad-exe.json")[tipo].tiles.ToHashSet();
			Assert.NotEmpty(admite);   // todo tipo de tierra tiene conjunto
			var mundo = PartidaDe04().Mundo;
			var sobran = Enumerable.Range(0, 0x200).Where(t => mundo.PasableTile(tipo, t) && !admite.Contains(t)).ToArray();
			var faltan = Enumerable.Range(0, 0x200).Where(t => !mundo.PasableTile(tipo, t) && admite.Contains(t)).ToArray();
			Assert.True(sobran.Length == 0 && faltan.Length == 0,
				$"tipo {tipo}: pasa donde el exe no ({string.Join(",", sobran.Take(8))}) o no pasa donde el exe sí ({string.Join(",", faltan.Take(8))})");
		}
	}
}
