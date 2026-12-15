using System.IO;
using System.Linq;
using OpenArsenal.Motor;
using OpenArsenal.Motor.Archivos;
using OpenArsenal.Motor.Unidades;
using Xunit;
using Unidad = OpenArsenal.Motor.Unidades.Unidad;

namespace OpenArsenal.Motor.Tests
{
	// OBRA DEL BULLDOZER (orden 0x498 = FUN_0040f8a7, trabajos 0xe/0xd/0xf, aborto 0x1ac = FUN_0041068e), con valores medidos contra el exe
	// (prueba_duelo.py con DUELO_OBRA=0,3,2 … 0 5: el bulldozer del dueño 4 en (13, 8) construye una casa con la esquina en (16, 10)).
	public class BulldozerObraTests
	{
		static (Partida, Unidad) Obra(int celdaA = 13 | 8 << 8)
		{
			var raiz = new DirectoryInfo(System.AppContext.BaseDirectory);
			while (raiz != null && !File.Exists(Path.Combine(raiz.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam")))
				raiz = raiz.Parent;
			Assert.NotNull(raiz);
			var v2 = Path.Combine(raiz.FullName, "recursos", "V2");
			var p = new Partida(Escenario.Leer(Path.Combine(v2, "partidas", "partida04-unjordi.gam")), new[] { Camion.RolMina, Camion.RolFundicion },
				BasesNombres.Leer(Path.Combine(v2, "datos", "nombres")));
			var a = ((IPartidaFabrica)p).CrearUnidad(0, 4, 4, celdaA, 0);
			var b = ((IPartidaFabrica)p).CrearUnidad(5, 3, 3, celdaA + 2, 0);
			p.Diplomacia[3 * 8 + 4] |= 2;
			p.Diplomacia[4 * 8 + 3] |= 2;
			a.Trabajos.Enlazar(0, b.Movil);
			b.Trabajos.Enlazar(0, a.Movil);
			return (p, a);
		}

		static string Estado(Partida p, Unidad a, int x = 16, int y = 10) =>
			$"{p.Finanzas[4]} {a.Movil.Celda & 0xff},{a.Movil.Celda >> 8} {string.Join("/", a.Trabajos.Pila())};" +
			$"{string.Join("/", a.Trabajos.Variables().Select(v => $"{v.Clave}={v.Valor}"))} banderas={p.EfectosGlobales.Count(e => e.Tipo == 2)} " +
			$"marcadas={Enumerable.Range(0, 3).Sum(j => Enumerable.Range(0, 3).Count(i => (p.Mundo.Celda(x + i, y + j) & 0x100) != 0))} " +
			$"construibles={Enumerable.Range(0, 3).Sum(j => Enumerable.Range(0, 3).Count(i => (p.Mundo.Celda(x + i, y + j) & 0x800) != 0))}";

		// La orden cobra la casa (1000), apila 0xe/0xf/0x10 y planta 9 banderas quitando 0x800 a la huella; 0xe y 0xd recorren la espiral
		// alrededor del sitio (variables 7 y 0x1a) y, con la zona en banda ≤ 4, 0xf marca 0x100 celda por celda: en el tick 969 va en la
		// celda 8 (variable 0x1a), un tick antes de construir (0x10).
		[ConRecursosFact]
		public void RecorreLaHuellaComoElExe()
		{
			var (p, a) = Obra();
			a.OrdenObra(0, 16, 10);
			Assert.Equal("19000 13,8 14/15/16;26=0/1=4106/11=0 banderas=9 marcadas=0 construibles=0", Estado(p, a));
			while (p.Ticks < 300)
				p.Tick();
			Assert.Equal("19000 17,12 1/14/15/16;7=4/26=6/1=4106/11=0 banderas=9 marcadas=0 construibles=0", Estado(p, a));
			while (p.Ticks < 969)
				p.Tick();
			Assert.Equal("19000 18,10 15/16;26=8/1=4106/11=0 banderas=9 marcadas=8 construibles=0", Estado(p, a));
			Assert.Equal(0, p.FronteraCombate);
		}

		// prueba_duelo.py con DUELO_EN=178,4 DUELO_OBRA=0,3,2 DUELO_ALIADO=6: el GoDest de 0xe no halla ruta en el tick 2 y aborta por la 0x1ac
		// del bulldozer (FUN_0041068e): quita las 9 banderas, devuelve 0x800 y quita 0x100 a la huella, reembolsa los 1000 y vacía la obra.
		[ConRecursosFact]
		public void AlAbortarDevuelveElCostoYLaHuella()
		{
			var (p, a) = Obra(178 | 4 << 8);
			p.Diplomacia[4 * 8 + 6] |= 1;
			a.OrdenObra(0, 181, 6);
			p.Tick();
			Assert.Equal("19000 178,4 1/14/15/16;7=1/26=6/1=46342/11=0 banderas=9 marcadas=2 construibles=0", Estado(p, a, 181, 6));
			p.Tick();
			Assert.Equal("20000 178,4 ; banderas=0 marcadas=0 construibles=9", Estado(p, a, 181, 6));
		}

		// 0x10 (FUN_0040ffbb) en el tick 970: quita banderas y 0x100, borra la obra y crea la casa (FUN_00409c73): el último id repartido
		// (FUN_0045471e; las fábricas del archivo producen antes otras unidades), al frente de la lista de edificios, 2 civiles y espera 10, la máscara de la casa (4 celdas) con 0x100 y la
		// huella sin 0x800; el bulldozer queda sin trabajo ni variables de obra (la casa no encadena nada).
		[ConRecursosFact]
		public void ConstruyeLaCasaComoElExe()
		{
			var (p, a) = Obra();
			a.OrdenObra(0, 16, 10);
			while (p.Ticks < 971)
				p.Tick();
			var casa = p.Edificios[0];
			Assert.Equal((0, 16, 10, 4, 4, p.SiguienteId - 1, 2), (casa.Tipo, casa.X, casa.Y, casa.Dueno, casa.DuenoOriginal, casa.Id, casa.Cantidad));
			Assert.Equal(10, casa.Trabajos.Leer(0x14));
			Assert.Contains(p.Casas, c => c.Id == casa.Id);
			Assert.Equal("19000", Estado(p, a).Split(' ')[0]);
			Assert.EndsWith("banderas=0 marcadas=4 construibles=0", Estado(p, a));
			Assert.False(a.Trabajos.TryLeer(0xb, out _));
			Assert.Equal(0, p.FronteraCombate);
		}

		// La rotonda que el bulldozer termina en el tick 970 (DUELO_OBRA=8,3,2 … 0 5): al activarse (0x29c = FUN_004167a2) saca un rumbo
		// al azar de 16 del generador del exe y su 0x338 (FUN_00416768) crea la parte giratoria 0x7f con ese rumbo: 11 (el sorteo del exe y del Motor coinciden).
		[ConRecursosFact]
		public void LaRotondaNuevaGiraAlAzarComoElExe()
		{
			var (p, a) = Obra();
			a.OrdenObra(8, 16, 10);
			while (p.Ticks < 971)
				p.Tick();
			var r = p.Edificios[0];
			Assert.Equal((8, 16, 10), (r.Tipo, r.X, r.Y));
			Assert.Equal(new[] { (0x7f, 11, 11) }, r.Partes.Select(x => ((int)x.Tipo, (int)x.Ini, (int)x.Fin)));
		}

		// La casa terminada en la misma obra (DUELO_OBRA=0,3,2) no lleva parte giratoria: su 0x29c no la crea.
		[ConRecursosFact]
		public void LaCasaNuevaNoLlevaParteGiratoria()
		{
			var (p, a) = Obra();
			a.OrdenObra(0, 16, 10);
			while (p.Ticks < 971)
				p.Tick();
			var casa = p.Edificios[0];
			Assert.Equal((0, 16, 10), (casa.Tipo, casa.X, casa.Y));
			Assert.DoesNotContain(casa.Partes, x => x.Tipo == 0x7f);
		}

		// ASALTO (trabajo 0x37 → 0x418 = FUN_004102c8) sin grupo: aborta (0x1ac) y queda sin trabajo; no es frontera.
		[ConRecursosFact]
		public void ElAsaltoSinGrupoAborta()
		{
			var (p, a) = Obra();
			a.Trabajos.Empujar(0x37);
			p.Tick();
			Assert.Equal(Unidades.Trabajos.NoJob, a.Trabajos.Actual);
			Assert.Equal(0, p.FronteraCombate);
		}

		// TOMA DEL HQ 118 (dueño 3, esquina (233, 152), entrada (237, 156)) por el bulldozer del dueño 4 puesto en la entrada, en guerra
		// (prueba_duelo.py con DUELO_CELDA=237,156 DUELO_TOMA=118 … 0 5): la orden 0x300 aborta y
		// apila GoDest → InitCapt 0x3f → GoIn 0x3c → Capture 0x3e → GoOut 0x3d con el HQ en el enlace 4 y la entrada como meta. En Capture el
		// HQ pasa al dueño 4 (0x2c0 = FUN_00461d69: no son aliados; el 4 no es su dueño original) con lo investigado del 3 unido al del 4.
		[ConRecursosFact]
		public void LaTomaDelHQLoPasaAlCaptor()
		{
			var (p, a) = Obra(237 | 156 << 8);
			var hq = p.EdificiosPorId[118];
			a.TomarHQ(hq);
			Assert.Equal(new[] { 1, 0x3f, 0x3c, 0x3e, 0x3d }, a.Trabajos.Pila());
			Assert.Same(hq, a.Trabajos.Enlace<Unidades.Edificio>(4));
			Assert.Equal(237 | 156 << 8, a.Movil.Destino);
			for (var t = 0; t < 1500 && a.Trabajos.Actual != 0x3d; t++)
				p.Tick();
			Assert.Equal(0x3d, a.Trabajos.Actual);
			Assert.Equal((4, 3, 0xff), (hq.Dueno, hq.DuenoOriginal, hq.Encargo));
			Assert.Equal(3, a.DuenoOriginal);
			Assert.Equal(0, p.FronteraCombate);
		}

		// 0x288 del edificio nuevo (FUN_0040a423) sobre una unidad del archivo que no corre en el Motor (Quieto de tierra): su 0x3a4
		// (FUN_0042c44d) la lleva a la primera celda de la espiral alrededor de su +0x5c transitable y vacía, y la celda queda del edificio.
		[ConRecursosFact]
		public void ElEdificioNuevoReubicaALaUnidadQueEstabaEnSuHuella()
		{
			var (p, _) = Obra();
			var q = p.Tierra.OfType<Quieto>().First(o => o.EsUnidad && o.Tipo is > 1 and <= 18);
			var antes = q.Celda;
			var casa = p.CrearEdificio(0, q.Dueno, q.Dueno, antes & 0xff, antes >> 8);
			Assert.NotEqual(antes, q.Celda);
			Assert.Same(casa.Objeto, p.Ocupacion.En(antes));
			Assert.Same(q, p.Ocupacion.En(q.Celda));
			Assert.True(p.Mundo.Pasable(q.Tipo, q.Celda & 0xff, q.Celda >> 8));
			Assert.Equal((q.Celda & 0xff) * 24 + 12, q.Px);
		}

		// FUERZA 0x10c de un transporte del archivo (FUN_00466542): el portaaviones 1992 (tipo 26, sin +0x30 & 0x40) lleva 8 aviones en la
		// lista de adentro con su enlace 7; su fuerza = la de su carga / 2 + la suya (FUN_00419890). Al soltar la carga (enlace 7), baja
		// exactamente la mitad de la fuerza de esos 8.
		[ConRecursosFact]
		public void LaFuerzaDelPortaavionesSumaSuCarga()
		{
			var (p, _) = Obra();
			var porta = (Quieto)p.Objetos[1992];
			var carga = p.Adentro.Where(u => u.Trabajos.Enlace<object>(7) is Quieto q && q.Id == 1992).ToList();
			Assert.Equal(8, carga.Count);
			var suma = carga.Sum(u => p.Fuerza(u));
			Assert.True(suma > 1);
			var con = p.Fuerza(porta);
			var i = p.Adentro.IndexOf(carga[0]);
			foreach (var u in carga)
				u.Trabajos.Desenlazar(7);
			if (i > 0)   // sin enlace 7 se arrastra el del anterior (FUN_00419040): que el anterior no sea el portaaviones
				Assert.False(p.Adentro.Take(i).LastOrDefault(u => u.Trabajos.Enlace<object>(7) != null)?.Trabajos.Enlace<object>(7) is Quieto { Id: 1992 });
			var sin = p.Fuerza(porta);
			Assert.Equal(suma / 2, con - sin);
			Assert.Equal(0, p.FronteraCombate);
		}

		// NIEBLA del jugador local (0x190 del edificio nuevo = FUN_0041b0c3 → FUN_00431552): con el dueño 4 aliado del humano del archivo
		// (el 2, el jugador local), la casa construida en el tick 970 explora el disco de radio 6 alrededor de su centro (17, 11), que en la
		// partida 04 está todo sin explorar (bits 0xf000); sin la alianza, no.
		[ConRecursosTheory]
		[InlineData(true)]
		[InlineData(false)]
		public void LaCasaDeUnAliadoDelLocalExploraAlrededor(bool aliado)
		{
			var (p, a) = Obra();
			Assert.Equal(2, p.Humano);
			if (aliado)
				p.Diplomacia[4 * 8 + 2] |= 1;
			int SinExplorar() => Enumerable.Range(0, Logica.Terreno.Disco.Hasta[6] + 1)
				.Count(k => (p.Mundo.Celda(17 + Logica.Terreno.Disco.Celdas[k].X, 11 + Logica.Terreno.Disco.Celdas[k].Y) & 0xf000) != 0);
			Assert.Equal(129, SinExplorar());
			a.OrdenObra(0, 16, 10);
			while (p.Ticks < 971)
				p.Tick();
			Assert.Equal(0, p.Edificios[0].Tipo);
			Assert.Equal(aliado ? 0 : 129, SinExplorar());
		}

		// CENSO DE CONVERSIÓN (FUN_00461377 → 0x144 = FUN_00454ccf, 0x2c0 = FUN_00461244), medido en el exe con prueba_duelo.py y
		// DUELO_OBRA=0,3,2: la casa que el bulldozer del dueño 4 termina en el tick 970 junto a la DCA del dueño 3 (en guerra con el 4 y sin
		// fuerza propia alrededor) pasa al dueño 3 en su primer abono, el recuento del tick 1247: su abono de 100 va al 3 (116148 → 116248) y
		// el 4 conserva 19000. Sin la guerra (contraprueba sin medir en el exe) no hay enemigos: la casa sigue del 4 y el abono se recorta a su
		// tope (6000).
		[ConRecursosTheory]
		[InlineData(true)]
		[InlineData(false)]
		public void LaCasaPasaAlEnemigoQueLaRodea(bool guerra)
		{
			var (p, a) = Obra();
			if (!guerra)
				(p.Diplomacia[3 * 8 + 4], p.Diplomacia[4 * 8 + 3]) = (0, 0);
			a.OrdenObra(0, 16, 10);
			while (p.Ticks < 1248)
				p.Tick();
			var casa = p.Edificios.First(e => e.Tipo == 0 && e.X == 16 && e.Y == 10);
			if (guerra)
			{
				Assert.Equal(3, casa.Dueno);
				Assert.Equal((104448, 19000), (p.Finanzas[3], p.Finanzas[4]));   // exe en el tick 1248 (prueba_duelo DUELO_OBRA=0,3,2)
			}
			else
			{
				Assert.Equal(4, casa.Dueno);
				Assert.Equal(6000, p.Finanzas[4]);
			}
		}
	}
}
