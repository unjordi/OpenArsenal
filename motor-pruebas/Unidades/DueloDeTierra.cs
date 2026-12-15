using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Motor.Archivos;
using OpenArsenal.Motor.Unidades;
using Xunit;

namespace OpenArsenal.Motor.Tests
{
	/// <summary>Una unidad de tierra, del dueño 4 en la celda (13, 8), contra un tanque del dueño 3 dos celdas a la derecha (un Medium Tank
	/// si ella es el tanque), en guerra y con el otro en el enlace 0: arma, alcance, blancos, daño, experiencia, recarga y muerte tick a tick. Cada 25
	/// ticks, la fila «unidades» de A y B (id, celda, posición, vida, combustible, sprite, banderas, rumbo, torreta, recarga, XP, trabajos y enlaces) es la
	/// del exe. Datos: DUELO_CELDA=13,8 CAPTURA_DUELO=motor-pruebas/datos/duelos/&lt;tipo&gt;.json CAPTURA_CADA=25 diferencial/prueba_duelo.py EXE 300 &lt;tipo&gt; 9
	/// (o 8 si el tipo es el 9); con `celdaB` (la celda x | y << 8 de B) y `carpeta` (datos/<carpeta>/<tipo>.json), el duelo con B en otra celda (DUELO_CELDA=<xa>,<ya> DUELO_CELDA_B=<xb>,<yb>); con `multi` (0–2), DUELO_SIN_ENLACE=1 y DUELO_EXTRA, 600 ticks, fila cada 50, datos/multiunidad/<tipo>-<n>.json (enemigos a 12 y 15 celdas, más de dos unidades, un aliado); con `humano` (con `formacion`), el mismo caso con los dos del jugador local (dueño 2): la orden sí empuja GoGroup y se mueven (DUELO_DUENOS=2,2) y datos/formacion-humano/<tipo>-0x<comando>.json; con `grupo`, DUELO_SIN_BLANCO=1 DUELO_DUENOS=4,4 DUELO_CELDA=13,8 DUELO_VARS_A=2:4106,0x1c:10 DUELO_PILA_A=6 y datos/gogroup/<tipo>.json; con `orden`, DUELO_SIN_BLANCO=1 DUELO_DUENOS=5,5 DUELO_CELDA=58,252 DUELO_ORDEN=<comando>,<arg>,5 100 ticks, fila cada 20 y los datos en datos/ordenes/<tipo>-<comando>.json; con `escenario` (0–2), DUELO_SIN_ENLACE=1 DUELO_CELDA=<A> DUELO_CELDA_B=<B> DUELO_DUENOS=<a,b> 600 ticks, fila cada 50 y los datos en datos/escenarios/<tipo>-<n>.json (otros claros, otros dueños, B a 5, 9 y 2 celdas); con `formacion`, DUELO_SIN_BLANCO=1 DUELO_DUENOS=4,4 DUELO_CELDA=13,8 DUELO_FORMACION=<0x2a|0x29>,3092,5 y datos/formacion/<tipo>-0x<comando>.json; con `sinEnlace`, DUELO_SIN_ENLACE=1 DUELO_CELDA=13,8 y datos/barrido/<tipo>.json; con `patrulla`, DUELO_SIN_BLANCO=1 DUELO_CELDA=13,8 DUELO_BANDERAS_A=0x40000 DUELO_VARS_A=4:3336,0x1d:0 DUELO_PILA_A=0x34 y datos/conducta/4-patrulla.json; con `refineria`, DUELO_SIN_BLANCO=1 DUELO_DUENOS=2,2 DUELO_CELDA=107,101 DUELO_REFINERIA=759,300 y datos/servicio/<tipo>.json; con `carpeta` = "blancos", el mismo duelo contra un Destroyer (22), un Fighter posado (30) y un Submarine (21) con el nombre <tipo>-<tipoB>.json; con `archivo`, tres orígenes (4,12), (3,31) y (24,2) —A ahí y B dos celdas a la derecha— cada uno con un bosque, un muro y agua como destino (DUELO_CELDA=<origen> DUELO_IR=<destino>, datos/ir-origenes/<tipo>-<origen>-<terreno>.json); con `terreno`, DUELO_IR a un bosque (13,11), un muro (13,7) o agua (21,9) y datos/ir-terreno/<tipo>-<terreno>.json; con `ir`, DUELO_SIN_BLANCO=1 DUELO_IR=20,12 CAPTURA_CADA=15 … 150 y los datos en datos/ir/.</summary>
	static class DueloDeTierra
	{
		sealed record Captura(int tipoA, int tipoB, Tick[] estados);
		sealed record Tick(int tick, string[] unidades, string[] efectos = null, string[] vuelo = null, int[][] destino = null, string[] avisos = null);

		public static void Verificar(int tipo, bool ir = false, string terreno = null, int dx = 20, int dy = 12, int ox = 13, int oy = 8, string archivo = null, string carpeta = null, int refineria = 0, int combustible = 0, bool patrulla = false, bool sinEnlace = false, int formacion = 0, int formacionTick = 5, int escenario = -1, string orden = null, bool grupo = false, bool humano = false, int multi = -1, int? celdaB = null, string alianza = null, int? duenoB = null, string estadoB = null, int? duenoA = null)
		{
			var raiz = new DirectoryInfo(AppContext.BaseDirectory);
			while (!File.Exists(Path.Combine(raiz.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam")))
				raiz = raiz.Parent;
			var datos = JsonSerializer.Deserialize<Captura>(File.ReadAllText(Path.Combine(raiz.FullName, "motor-pruebas", "datos", multi >= 0 ? "multiunidad" : humano ? "formacion-humano" : grupo ? "gogroup" : orden != null ? carpeta ?? "ordenes" : escenario >= 0 ? "escenarios" : formacion != 0 ? "formacion" : refineria != 0 ? "servicio" : sinEnlace ? (carpeta ?? "barrido") : patrulla ? "conducta" : carpeta ?? (archivo != null ? "ir-origenes" : terreno != null ? "ir-terreno" : ir ? "ir" : "duelos"), archivo ?? (multi >= 0 ? $"{tipo}-{multi}.json" : humano ? $"{tipo}-0x{formacion:x}.json" : grupo ? $"{tipo}.json" : orden != null ? $"{tipo}-{orden.Split(',')[0]}.json" : escenario >= 0 ? $"{tipo}-{escenario}.json" : formacion != 0 ? $"{tipo}-0x{formacion:x}.json" : patrulla ? $"{tipo}-patrulla.json" : terreno != null ? $"{tipo}-{terreno}.json" : $"{tipo}.json"))));
			Assert.Equal(tipo, datos.tipoA);
			var v2 = Path.Combine(raiz.FullName, "recursos", "V2");
			var p = new Partida(Escenario.Leer(Path.Combine(v2, "partidas", "partida04-unjordi.gam")), new[] { Camion.RolMina, Camion.RolFundicion },
				BasesNombres.Leer(Path.Combine(v2, "datos", "nombres")));
			var da = duenoA ?? (multi >= 0 ? Multi[multi].DuenoA : humano ? 2 : grupo ? 4 : orden != null ? (carpeta == "ordenes3" ? 3 : 5) : refineria != 0 ? 2 : escenario >= 0 ? Escenarios[escenario].DuenoA : 4);
			var db = duenoB ?? (multi >= 0 ? Multi[multi].DuenoB : humano ? 2 : grupo ? 4 : orden != null ? (carpeta == "ordenes3" ? 3 : 5) : refineria != 0 ? 2 : escenario >= 0 ? Escenarios[escenario].DuenoB : formacion != 0 ? 4 : 3);
			if (escenario >= 0)
				(ox, oy) = Escenarios[escenario].A;
			else if (orden != null)
				(ox, oy) = carpeta == "ordenes3" ? (24, 164) : carpeta is "abordar" or "abordar-estado" ? (ox, oy) : (58, 252);   // abordar: A y B en la celda que se pasa (la unidad en tierra junto al muelle, el transporte en el agua frente a él)   // ordenes3: otro claro y otro dueño (3, con la refinería 901 y el HQ 118)
			else if (multi >= 0)
				(ox, oy) = Multi[multi].A;
			var (bx, by) = multi >= 0 ? Multi[multi].B : escenario >= 0 ? Escenarios[escenario].B : (ox + 2, oy);
			var a = ((IPartidaFabrica)p).CrearUnidad(datos.tipoA, da, da, ox | oy << 8, 0);
			var b = ((IPartidaFabrica)p).CrearUnidad(datos.tipoB, db, db, celdaB ?? bx | by << 8, 0);
			if (alianza != null)   // esos dos dueños aliados (bit 0 de la matriz, en los dos sentidos)
			{
				var av = alianza.Split(',').Select(int.Parse).ToArray();
				p.Diplomacia[av[0] * 8 + av[1]] |= 1;
				p.Diplomacia[av[1] * 8 + av[0]] |= 1;
			}
			if (multi >= 0)   // más unidades creadas tras A y B; las de otro dueño, en guerra con el de A
				foreach (var ex in Multi[multi].Extras)
				{
					((IPartidaFabrica)p).CrearUnidad(ex.Tipo, ex.Dueno, ex.Dueno, ex.X | ex.Y << 8, 0);
					if (ex.Dueno != da)
					{
						p.Diplomacia[da * 8 + ex.Dueno] |= 2;
						p.Diplomacia[ex.Dueno * 8 + da] |= 2;
					}
				}
			if (refineria != 0)   // A, con poco combustible, va a repostar a esa refinería de su dueño (FUN_0042dfd7 → GoDest y trabajo 0x28); B es del mismo dueño y no hay guerra
			{
				a.Movil.Combustible = combustible;
				a.IrARefineria(a, p.EdificiosPorId[(uint)refineria]);
			}
			else if (grupo)   // A, con el trabajo GoGroup (6) y sus variables de puesto (2 = la celda (16, 10) con los bytes cambiados) y rumbo (0x1c = 10): va a su puesto como si la orden de formación lo hubiera empujado; sin guerra
			{
				a.Trabajos.Fijar(2, 4106);
				a.Trabajos.Fijar(0x1c, 10);
				a.Trabajos.Empujar(6);
			}
			else if (orden != null)   // A y B del mismo dueño (5), sin guerra, en (58, 252) y (60, 252): el jugador da la orden a A (comando,arg[,tick]; arg = celda, id de objeto o B) al empezar el tick
			{
				var ov = orden.Split(',');
				int Num(string z) => System.Convert.ToInt32(z, z.StartsWith("0x") ? 16 : 10);
				int cmd = Num(ov[0]), tOrd = ov.Length > 2 ? Num(ov[2]) : 5;
				var t0 = 0;
				p.AlEmpezarTick = () =>
				{
					if (t0++ != tOrd)
						return;
					var celdaOrd = cmd is 8 or 0xf or 0x10 or 0x28;
					var arg = ov[1] == "B" ? (int)b.Id : Num(ov[1]);
					if (estadoB != null)   // banderas +0x30 | palabras +0x20 y +0x22 | variable 1 de B (un transporte lleno o atracado), puestas justo antes de la orden: el transporte las repone cada tick
					{
						var eb = estadoB.Split(':').Select(z => System.Convert.ToInt32(z, z.StartsWith("0x") ? 16 : 10)).ToArray();
						b.Movil.Banderas |= (Movil.Estado)eb[0];
						b.Movil.Palabras = new Logica.Unidades.EstadoObjeto { Actual = (ushort)eb[1], Anterior = (ushort)eb[1] };
						if (eb[2] != 0)
							b.Trabajos.Fijar(1, eb[2]);
					}
					p.OrdenDeGrupo(cmd, celdaOrd ? arg : 0, celdaOrd ? null : p.PorId((uint)arg), new System.Collections.Generic.List<object> { p.PorId(a.Id) });
				};
			}
			else if (formacion != 0)   // A y B del mismo dueño, sin guerra: la selección {A, B} recibe la orden de formación (0x2a mover, 0x29 girar) a la celda (20, 12) al empezar el tick 5
			{
				var t0 = 0;
				p.AlEmpezarTick = () =>
				{
					if (t0++ == formacionTick)
						p.OrdenFormacion(new System.Collections.Generic.List<object> { p.PorId(a.Id), p.PorId(b.Id) }, 20 | 12 << 8, formacion);
				};
			}
			else if (patrulla)   // el jeep en patrulla (comando 0x1008): bandera 0x40000, variables 4 = su celda con los bytes cambiados y 0x1d = 0, trabajo 0x34; sin guerra
			{
				a.Movil.Banderas |= (Movil.Estado)0x40000;
				a.Trabajos.Fijar(4, (ox | oy << 8) << 8 & 0xff00 | (ox | oy << 8) >> 8);
				a.Trabajos.Fijar(0x1d, 0);
				a.Trabajos.Empujar(0x34);
			}
			else if (ir || terreno != null)   // sin guerra ni blanco: A recibe la orden de ir a la celda (dx, dy): meta y trabajo 1 (vslot 0x1b8)
			{
				a.Movil.Destino = dx | dy << 8;
				a.Trabajos.Empujar(1);
			}
			else
			{
				p.Diplomacia[db * 8 + da] |= 2;
				p.Diplomacia[da * 8 + db] |= 2;
				if (!sinEnlace)   // en guerra pero sin blanco fijado: lo hallan por su barrido
				{
					a.Trabajos.Enlazar(0, b.Movil);
					b.Trabajos.Enlazar(0, a.Movil);
				}
			}
			var siguiente = 0;
			var avisosMotor = new List<string>();
			for (var t = 1; t <= datos.estados.Last().tick; t++)
			{
				p.Tick();
				avisosMotor.AddRange(p.AvisosDelTick.Select(a => $"{a.Id} {a.Dueno} {a.Vida} {a.Lugar} {a.Retardo}"));
				if (t != datos.estados[siguiente].tick)
					continue;
				var exe = datos.estados[siguiente++].unidades.Where(l => uint.Parse(l.Split(' ')[0]) >= p.PrimerIdCreado).ToArray();
				var mio = p.Unidades.Where(u => u.Id >= p.PrimerIdCreado).OrderBy(u => u.Id).Select(Fila).ToArray();
				Assert.True(exe.SequenceEqual(mio), $"tipo {tipo} tick {t}:\n  exe   {string.Join(" || ", exe)}\n  motor {string.Join(" || ", mio)}");
				if (datos.estados[siguiente - 1].vuelo is { Length: > 0 } vu)   // los aviones en vuelo (fila «vuelo»): id, vida, banderas, velocidad, posición, espera, combustible, etapa, altura y sprite
				{
					var vMotor = p.EstadoVuelo().Select(v => $"{v.Id} {v.Vida} {(uint)v.Banderas} {v.Velocidad} {v.Px} {v.Py} {v.Espera} {v.Combustible} {v.Etapa} {v.Altura} {v.Sprite}").ToArray();
					Assert.True(vu.SequenceEqual(vMotor), $"tipo {tipo} tick {t} vuelo:\n  exe   {string.Join(" | ", vu)}\n  motor {string.Join(" | ", vMotor)}");
				}
				if (datos.estados[siguiente - 1].avisos is { } av)   // los avisos de cada tick (el 0x366 de una orden de mover que no halla ruta), acumulados
					Assert.True(av.SequenceEqual(avisosMotor), $"tipo {tipo} tick {t} avisos: exe {string.Join(",", av)} motor {string.Join(",", avisosMotor)}");
				if (datos.estados[siguiente - 1].destino is { Length: > 0 } dest && orden != null)   // las palabras +0x20/+0x22 del objeto destino de la orden (la que ponen 0x14, 0x24, 0x25…)
				{
					var ov2 = orden.Split(',');
					var idD = ov2[1] == "B" ? (int)b.Id : System.Convert.ToInt32(ov2[1], ov2[1].StartsWith("0x") ? 16 : 10);
					var (w20, w22) = p.EdificiosPorId.TryGetValue((uint)idD, out var edD) ? ((int)edD.Palabra20, (int)edD.Palabra22)
						: (idD == (int)b.Id ? ((int)b.Movil.Palabras.Actual, (int)b.Movil.Palabras.Anterior) : (-1, -1));
					Assert.True(dest[0].SequenceEqual(new[] { w20, w22 }), $"tipo {tipo} tick {t} palabras del destino: exe {string.Join(",", dest[0])} motor {w20},{w22}");
				}
				if (datos.estados[siguiente - 1].efectos is { } ef)   // lo que deja al morir: los efectos globales (humo, escombros, fuego) y su orden
				{
					var efMotor = p.EfectosGlobales.Select(e => $"{e.Tipo} {e.Sprite} {e.X} {e.Y} {e.Espera} {e.Restantes} {e.Banderas}").ToArray();
					Assert.True(ef.SequenceEqual(efMotor), $"tipo {tipo} tick {t} efectos:\n  exe   {string.Join(" | ", ef)}\n  motor {string.Join(" | ", efMotor)}");
				}
			}

			Assert.Equal(datos.estados.Length, siguiente);
			// lo que el exe hace con la orden no cae en una función sin portar; única excepción: abordar (0xc) a algo que no es un transporte, que el Motor
			// marca como frontera (OrdenAbordar) aunque el exe no haga nada visible en este escenario (sin muelle)
			Assert.Equal((0, orden != null && carpeta is not ("abordar" or "abordar-estado") && System.Convert.ToInt32(orden.Split(',')[0], 16) == 0xc ? 1 : 0), (p.FronteraCombate, p.FronteraOrdenes));
		}

		// (celda de A, celda de B, dueño de A, dueño de B): B a 5, 9 y 2 celdas (esta en diagonal); otros claros y otros dueños
		static readonly ((int X, int Y) A, (int X, int Y) B, int DuenoA, int DuenoB)[] Escenarios =
		{
			((107, 101), (112, 101), 2, 5),
			((24, 164), (33, 164), 3, 6),
			((4, 12), (6, 14), 1, 7),
		};

		// (A, B, dueños, unidades de más: tipo, dueño, x, y): el enemigo a 12 y 15 celdas; B a 3, otro a 4 y un aliado; B a 12, otro a 15 en vertical y un tercero a 6
		static readonly ((int X, int Y) A, (int X, int Y) B, int DuenoA, int DuenoB, (int Tipo, int Dueno, int X, int Y)[] Extras)[] Multi =
		{
			((107, 101), (119, 101), 2, 5, new[] { (8, 5, 122, 101) }),
			((24, 164), (27, 164), 3, 6, new[] { (8, 6, 24, 168), (9, 3, 22, 164) }),
			((4, 12), (16, 12), 1, 7, new[] { (8, 7, 4, 27), (2, 7, 10, 12) }),
		};

		internal static string Fila(OpenArsenal.Motor.Unidades.Unidad u)
		{
			var m = u.Movil;
			return $"{u.Id} {m.Celda & 0xff} {m.Celda >> 8} {m.Px} {m.Py} {u.Vida} {m.Combustible} {u.Sprite} {u.Nombre} {(uint)m.Banderas} " +
				$"{m.RumboDeseado} {m.Rumbo} {m.EsperaGiro} {u.Torreta} {u.Recarga} {u.EsperaTorreta} {u.CuentaBarrido} {u.Xp.NivelOf} {u.Xp.XpOf} {u.Xp.NivelDef} {u.Xp.XpDef} " +
				$"{(u.Tipo is 21 or 44 ? $"{u.RecargaTorpedo & 0xff} {(u.RecargaTorpedo >> 8) & 0xff} 0 0" : $"{u.Lanzador} {u.EsperaLanzador} {u.RecargaMisil} {u.EsperaMisil}")} {u.RecargaCarga} {(u.Tipo < 45 ? m.Destino : 0)} " +
				$"{string.Join("/", u.Trabajos.Pila())};{string.Join("/", u.Trabajos.Variables().Select(v => $"{v.Clave}={v.Valor}"))};" +
				string.Join("/", u.Trabajos.Enlaces().Select(e => $"{e.Rol}:{e.Objeto switch { OpenArsenal.Motor.Unidades.Edificio b => b.Id, Movil mv => mv.IdObjeto, OpenArsenal.Motor.Unidades.Unidad uu => uu.Id, Quieto q => q.Id, OpenArsenal.Motor.Unidades.Avion av => av.Id, Camion cm => cm.Id, _ => 0u }}"));
		}
	}
}
