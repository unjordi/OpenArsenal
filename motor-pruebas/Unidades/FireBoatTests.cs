using System.IO;
using OpenArsenal.Motor.Archivos;
using OpenArsenal.Motor.Unidades;
using Xunit;
using Unidad = OpenArsenal.Motor.Unidades.Unidad;
using Edificio = OpenArsenal.Motor.Unidades.Edificio;

namespace OpenArsenal.Motor.Tests
{
	// APAGAR (diferencial: DUELO_CELDA=102,100 DUELO_DUENOS=2,3 DUELO_APAGAR=759,200,0x100 prueba_duelo.py … 400 20 2): el Fire Boat del dueño 2
	// junto a su refinería 759 (vida 200, en llamas) la halla en su ocio (FUN_004733a2), la ordena apagar (0x2d8: enlace 3, trabajo 0x43) y,
	// a tiro, la riega (enlace 0, ocioso); el agua apaga el fuego en el tick 43 y luego la repara 2 cada 5 ticks. Valores medidos en el exe.
	public class FireBoatTests
	{
		static (Partida, Unidad, Edificio) Escenario()
		{
			var raiz = new DirectoryInfo(System.AppContext.BaseDirectory);
			while (raiz != null && !File.Exists(Path.Combine(raiz.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam")))
				raiz = raiz.Parent;
			Assert.True(raiz != null, "falta recursos/V2");
			var v2 = Path.Combine(raiz.FullName, "recursos", "V2");
			var p = new Partida(Archivos.Escenario.Leer(Path.Combine(v2, "partidas", "partida04-unjordi.gam")), new[] { Camion.RolMina, Camion.RolFundicion },
				BasesNombres.Leer(Path.Combine(v2, "datos", "nombres")));
			var a = ((IPartidaFabrica)p).CrearUnidad(20, 2, 2, 102 | 100 << 8, 0);
			var b = ((IPartidaFabrica)p).CrearUnidad(2, 3, 3, 104 | 100 << 8, 0);
			p.Diplomacia[3 * 8 + 2] |= 2;
			p.Diplomacia[2 * 8 + 3] |= 2;
			var r = p.EdificiosPorId[759];
			r.Vida = 200;
			r.Banderas |= 0x100u << 16;
			return (p, a, r);
		}

		// Datos: DUELO_CELDA=102,100 DUELO_DUENOS=2,3 DUELO_APAGAR=759,200,0x100 VOLCAR=motor-pruebas/datos/duelos-mar/fireboat-apaga.json VOLCAR_TICKS=1,2,43,44,399 diferencial/prueba_duelo.py EXE 399 20 2
		// (las filas del exe traen unidades y proyectiles; la vida y el fuego de la refinería, no: esos valores quedan medidos del exe en el comentario de arriba).
		[ConRecursosFact]
		public void ElFireBoatApagaYRiegaSuRefineriaComoElExe()
		{
			var (p, _, r) = Escenario();
			DueloDelExe.Verificar(p, "fireboat-apaga");
			Assert.Equal((0u, 336), (r.Banderas >> 16 & 0x180, r.Vida));   // apagada en el tick 43 y reparada mientras la riega
		}

		// FIRE BOAT (20; DUELO_EN=205,40 prueba_duelo.py 1500 20 27): su ocio (0x398 → 0x480 = FUN_0042f72b; 0x470 = FUN_00419d75) busca
		// incendios (0x498 = FUN_004733a2: con 5000 o más de finanzas recorre la espiral hasta 288; sin hallazgo la cuenta +0x4f vuelve a 50)
		// y luego cuenta la variable 8 desde 250 (0x46c = FUN_0042f661): ocioso desde el tick 1; la variable 8 llega a 0 en el 250.
				// Datos: DUELO_CELDA=205,40 VOLCAR=motor-pruebas/datos/duelos-mar/fireboat-busca.json VOLCAR_TICKS=1,100,280 diferencial/prueba_duelo.py EXE 280 20 27
[ConRecursosFact]
		public void ElFireBoatBuscaIncendiosComoElExe()
		{
			var (p, _, _) = PartidaDelExe.Duelo(20, 27, 205 | 40 << 8);
			DueloDelExe.Verificar(p, "fireboat-busca");
		}
	}
}
