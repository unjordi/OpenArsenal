using System.Collections.Generic;
using System.Linq;
using OpenArsenal.Motor.Archivos;
using OpenArsenal.Motor.Unidades;
using Unidad = OpenArsenal.Motor.Unidades.Unidad;

namespace OpenArsenal.Motor
{
	// LA IA DEL CAMPAMENTO, FASE 6 Y EL DESPACHO: fuerza, grupos de ataque, incursiones, blancos y repliegue.
	public sealed partial class Partida
	{
		/// <summary>0x1a8 del campamento = FUN_00426757, el despachador de la IA de <paramref name="dueno"/> (en el exe lo corre el recuento; aquí
		/// quien maneja la partida, como Fase6). Si el campamento no está derrotado (registro 0x4c8504 &amp; 4, FUN_00410f89): saca de su lista de
		/// avistados +0x4c a los que no son de un campamento en guerra con él (FUN_004230c4 con 0xe0 = FUN_00454759); la ronda +0x48 avanza y
		/// vuelve a 0 pasada la 8 o si el registro tiene 0x20 (0x134(0x20) = FUN_00454a67, que lo apaga); corre la fase de la ronda (0 =
		/// FaseGuarniciones, 1 = FaseProduccion, 2 = FaseObras, 4 = Reabastecimiento, 5 = FaseIncendios, 6 = Fase6, 7 = EvaluarFuerza,
		/// 8 = FaseTransporte, 3 = FaseLogistica); con CPU (0xe8), descuenta las variables 0x1d y 0x1f si no son
		/// 0.</summary>
		public void DespacharIA(int dueno)
		{
			if (dueno is < 0 or >= 8 || Edificios.Find(e => e.Tipo == 13 && e.Dueno == dueno) is not { } primero)
				return;
			DespacharIA(primero);
		}

		/// <summary>FUN_00426757 sobre ESE campamento (el objeto de la lista: la ronda +0x48 y las variables 0x1d/0x1f son suyas; con más de uno por
		/// dueño, el del escenario y el que creó el generador, cada uno lleva la suya).</summary>
		public void DespacharIA(Unidades.Edificio camp)
		{
			var dueno = camp.Dueno;
			if (dueno is < 0 or >= 8)
				return;
			campDespacho = camp;
			if ((Registro504[dueno] >> 2 & 1) != 0)
				return;
			if (Avistados.TryGetValue(dueno, out var vistos))
				Logica.Campamento.Avistamientos<uint>.Purgar(vistos, id => EnGuerra(dueno, ((IPartidaFabrica)this).DuenoDe(PorId(id))));   // FUN_004230c4
			var ronda = (camp.Encargo + 1) & 0xff;
			if (ronda > 8)
				ronda = 0;
			else if ((Registro504[dueno] & 0x20) != 0)
			{
				Registro504[dueno] &= ~0x20u;
				ronda = 0;
			}

			camp.Encargo = ronda;
			switch (ronda)
			{
				case 0: FaseGuarniciones(dueno); break;
				case 1: FaseProduccion(dueno); break;
				case 2: FaseObras(dueno); break;
				case 3: FaseLogistica(dueno); break;
				case 4: Reabastecimiento(dueno); break;
				case 5: FaseIncendios(dueno); break;
				case 6: Fase6(dueno); break;
				case 7: EvaluarFuerza(dueno); break;
				case 8: FaseTransporte(dueno); break;
				default: FronteraDespacho++; break;   // ninguna: las rondas 0–8 están portadas
			}

			campDespacho = null;
			if (!cpu[dueno])
				return;
			foreach (var k in new[] { 0x1d, 0x1f })
				if (camp.Trabajos.TryLeer(k, out var v) && (short)v != 0)
					camp.Trabajos.Fijar(k, (ushort)(v - 1));
		}

		Unidades.Edificio campDespacho;   // el campamento que corre su 0x1a8 (lo leen las fases que tocan sus variables)

		/// <summary>FASE 7 de la IA = FUN_004232ba (solo CPU): de la lista de edificios, los grupos (14) aliados (0xd8 = FUN_004119d2, bit 0 de
		/// la diplomacia) con +0x31 &amp; 0x10 y +0x48 en 1–3 o 5–6; por cada uno propio, en orden: fuerza propia = Σ +0x86 de esos grupos con su
		/// punto +0x84 a menos de 15 del suyo (+ un tercio si ya están listos, +0x30 &amp; 0x10000000), lo apaga, amenaza = 0x13c(punto, 8)
		/// &amp; 0xffff (FUN_00454b5f), las escala la cautela (FUN_00423277 = Logica.Campamento.IA.EscalarFuerzas) y queda listo si
		/// amenaza/50 &lt; propia/50.</summary>
		public void EvaluarFuerza(int dueno)
		{
			if (dueno is < 0 or >= 8 || !cpu[dueno])
				return;
			List<Unidades.Edificio> todos = new(), propios = new();
			foreach (var e in Edificios)
				if (e.Tipo == 14 && e.Dueno < 8 && (diplomacia[dueno * 8 + e.Dueno] & 1) != 0 && (e.Banderas & 0x1000) != 0 && (e.Encargo & 0xff) is 1 or 2 or 3 or 5 or 6)
				{
					todos.Add(e);
					if (e.Dueno == dueno)
						propios.Add(e);
				}

			foreach (var g in propios)
			{
				var propia = 0;
				foreach (var t in todos)
					if (DistanciaCeldas(g.Puntos[6], t.Puntos[6]) < 0xf)
					{
						propia += t.Fuerza86;
						if ((t.Banderas & 0x10000000) != 0)
							propia += t.Fuerza86 / 3;
					}

				g.Banderas &= ~0x10000000u;
				var amenaza = FuerzaEnemiga(dueno, g.Puntos[6], 8) & 0xffff;
				var (p, a) = Logica.Campamento.IA.EscalarFuerzas(Diplo.Cautela(dueno), propia, amenaza);
				if (a / 50 < p / 50)
					g.Banderas |= 0x10000000;
			}
		}

		/// <summary>Llegadas del despachador a una ronda fuera de 0–8 (ninguna: las nueve están portadas).</summary>
		public int FronteraDespacho { get => fronteraDespacho; set { if (value > fronteraDespacho) Infra.Contadores.Sube(nameof(FronteraDespacho)); fronteraDespacho = value; } }

		int fronteraDespacho;

		/// <summary>FASE 6 de la IA del campamento <paramref name="dueno"/> = FUN_00423f06 (la llama su 0x1a8 = FUN_00426757, que el Motor no
		/// corre: la invoca quien maneja la partida, como FaseTransporte). Solo CPU (0xe8): la diplomacia periódica (FUN_00414f6e); recorre la
		/// lista de edificios: del dueño, los grupos (14) por su +0x48 — 1, 5, 6 → L70; 2, 3 → L40 (terrestres/navales); 4 → L30 (aeródromo:
		/// suelta su enlace 3 y suma sus bombarderos pesados 0x22 y tácticos 0x20, FUN_00426eca); el resto → L60 — y las rotondas (8) → L50;
		/// de otros, los de 0x64 (tipos 0–10) en guerra (FUN_00411a22) → L20. Con rotondas, el apuntado (FUN_00423c25). Con la variable 0x1f
		/// del campamento en 0: la vuelve a armar (Logica.Campamento.IA.ProximoAereo con pesados + tácticos/2 y el combustible del dueño) y,
		/// con grupos de aeródromo, FUN_00423568 (sin enemigos) o FUN_00423973 + FUN_00423701; si no, con enemigos, FUN_00423e47 elige un
		/// grupo de L40 (FUN_00423e47) para el ataque terrestre FUN_00427cd6 (+0x48 = 2) o FUN_0042803c (3). FRONTERA (FronteraFase6):
		/// ninguna (FUN_00423568, FUN_00423973 + FUN_00423701 y el ataque de grupos ya portados).</summary>
		public void Fase6(int dueno)
		{
			if (dueno is < 0 or >= 8 || !cpu[dueno])
				return;
			Diplo.Periodica(dueno);
			List<Unidades.Edificio> l70 = new(), l40 = new(), l30 = new(), l60 = new();
			var l50 = new List<object>();
			var l20 = new List<object>();
			var l20e = new List<Unidades.Edificio>();
			int pesados = 0, tacticos = 0;
			foreach (var e in Edificios.ToArray())
			{
				if (e.Dueno == dueno)
				{
					if (e.Tipo == 14)
					{
						switch (e.Encargo & 0xff)
						{
							case 1 or 5 or 6: l70.Add(e); break;
							case 2 or 3: l40.Add(e); break;
							case 4:
								l30.Add(e);
								e.Trabajos.Desenlazar(3);
								pesados += MiembrosDeClase(e, 0x22);
								tacticos += MiembrosDeClase(e, 0x20);
								break;
							default: l60.Add(e); break;
						}
					}
					else if (e.Tipo == 8)
						l50.Add(e);
				}
				else if (e.Tipo <= 10 && EnGuerra(dueno, e.Dueno))
				{
					l20.Add(OcupanteDe(e));
					l20e.Add(e);
				}
			}

			if (l50.Count != 0)
				ApuntarRotonda(l50, l20);
			var camp = campDespacho != null && campDespacho.Dueno == dueno ? campDespacho : Edificios.Find(e => e.Tipo == 13 && e.Dueno == dueno);
			if (camp == null)
				return;
			if (!camp.Trabajos.TryLeer(0x1f, out var cuenta) || (short)cuenta == 0)
			{
				var n = (ushort)(pesados + ((tacticos >> 1) & 0x7fff));
				camp.Trabajos.Fijar(0x1f, Logica.Campamento.IA.ProximoAereo(n, Combustible[dueno], Azar.Siguiente));
				if (l30.Count == 0)
					return;
				if (l20e.Count == 0)
					IncursionContraUnidades(l30, dueno);
				else
				{
					IncursionContraDefensas(l30, l20e);
					IncursionReparto(l30, l40, l20e);
				}

				return;
			}

			if (l20.Count == 0 || ElegirGrupoAtaque(l40) is not { } g)
				return;
			if ((g.Encargo & 0xff) == 2)
				AtaqueTerrestre(g, l20e, l40);
			else if ((g.Encargo & 0xff) == 3)
				AtaqueNaval(g, l20e, l40);
		}

		/// <summary>FUN_0042803c: ataque de un grupo naval (+0x48 = 3). Los blancos en la zona del punto 0 (FUN_00431fce, por su entrada) que
		/// reciben barcos (0x2c = 0: astillero, refinería) van a A; los de otra zona, a B. Prueba asignarle uno de A, libre y luego cubierto
		/// (FUN_00427717); si lo hace y +0x33 &amp; 0x20: entrada 0x11 del cupo = 1, 1, +0x33 &amp;= 0xd7, suelta 0x15/0x16, puntos 4–5 = el 1 y
		/// 2–3 = el 0. Si no y no lleva tropa (+0x30 &amp; 0x20000000): por las rutas navales de su campamento +0x1d (DAT_004c83d0), la primera
		/// cuyo frente de muelle A alcanza por mar desde el punto 1 (tope 0x40) y desde cuyo B hay un blanco de B (FUN_0042349d): la toma
		/// (FUN_004273cb); sin ninguna, repliegue. Si lleva tropa y +0x30 &amp; 0x8000000: punto 4 = el frente del muelle del punto 3 y un
		/// blanco de B, libre y luego cubierto, desde ahí con tope 0x20 (FUN_00427803).</summary>
		bool AtaqueNaval(Unidades.Edificio g, List<Unidades.Edificio> enemigos, List<Unidades.Edificio> grupos)
		{
			List<Unidades.Edificio> enZona = new(), fuera = new();
			int p0 = g.Puntos[0];
			foreach (var e in enemigos)
			{
				var en = e.Entrada(Mundo);
				if (Mundo.Zonas.Misma(p0 & 0xff, p0 >> 8, en & 0xff, en >> 8))
				{
					if (e.Tipo is 3 or 5)
						enZona.Add(e);
				}
				else
					fuera.Add(e);
			}

			var (libres, cubiertos) = Cubiertos(grupos, enZona);
			if (AsignarBlanco(g, libres, 0x40) || AsignarBlanco(g, cubiertos, 0x40))
			{
				if ((g.Banderas33 & 0x20) != 0)
				{
					MarcarCupo11(g);
					g.Banderas &= ~0x28000000u;
					SoltarGrupo(g, 0x15);
					SoltarGrupo(g, 0x16);
					g.Puntos[4] = g.Puntos[5] = g.Puntos[1];
					g.Puntos[2] = g.Puntos[3] = g.Puntos[0];
				}

				return true;
			}

			if ((g.Banderas & 0x20000000) == 0)
			{
				if (g.DuenoOriginal is >= 0 and < 8)
					foreach (var (a, b) in rutasNavales[g.DuenoOriginal])
						if (Mundo.CostoRuta(0x19, g.Puntos[1], Muelle(a), 0x40, out _) && BlancoDesde(b, fuera, 0x40) != null)
						{
							UnirATransporte(g, (ushort)a, (ushort)b);
							return true;
						}

				Replegar(g);
				return false;
			}

			if ((g.Banderas & 0x8000000) == 0)
				return false;
			var frente = (ushort)Muelle(g.Puntos[3]);
			g.Puntos[4] = frente;
			var (libres2, cubiertos2) = Cubiertos(grupos, fuera);
			return AsignarBlancoConRuta(g, libres2, frente, 0x20) || AsignarBlancoConRuta(g, cubiertos2, frente, 0x20);
		}

		/// <summary>FUN_0042349d: el blanco de costo de ruta menor que <paramref name="tope"/> desde <paramref name="origen"/>: si la celda es
		/// agua (banda &lt; 4, FUN_004320b1) por mar (0x19) a su punto de agua (0xb8); si no, por tierra (0) a su entrada (0xb4).</summary>
		Unidades.Edificio BlancoDesde(int origen, List<Unidades.Edificio> blancos, int tope)
		{
			var agua = Logica.Terreno.TerrenoMutable.Banda(Mundo.Celda(origen & 0xff, origen >> 8) & 0xff) < 4;
			Unidades.Edificio mejor = null;
			foreach (var b in blancos)
				if (Mundo.CostoRuta(agua ? 0x19 : 0, origen, agua ? b.PuntoAgua(Mundo) : b.Entrada(Mundo), tope, out var costo))
				{
					tope = costo;
					mejor = b;
				}

			return mejor;
		}

		/// <summary>FUN_00427803: como FUN_00427717 desde <paramref name="origen"/>, pero si la ruta +0x88 no acaba en el punto del blanco la
		/// corta tras el nodo anterior al del origen (o tras el último si no está; si el origen es el primero, no asigna) y le agrega el tramo
		/// del buscador (FUN_0045aff1, locomoción 0 o 0x19) remuestreado desde el origen cada 6 (tierra) o 9 (naval) pasos (FUN_0045be68);
		/// sin tramo no asigna. Con tramo: +0x33 &amp;= 0xeb y fuera la variable 0x1d.</summary>
		bool AsignarBlancoConRuta(Unidades.Edificio g, List<Unidades.Edificio> blancos, int origen, int tope)
		{
			var b = BlancoMasBarato(g, blancos, origen, tope);
			if (b == null || b == g.Trabajos.Enlace<Unidades.Edificio>(3))
				return false;
			var tierra = GrupoDeTierra(g);
			var punto = (ushort)(tierra ? b.Entrada(Mundo) : b.PuntoAgua(Mundo));
			if (g.Ruta.Count != 0 && g.Ruta[^1] != punto)   // FUN_0045c099: el último punto de la ruta +0x88
			{
				var previo = -1;
				for (var i = 0; i < g.Ruta.Count && g.Ruta[i] != origen; i++)
					previo = i;
				if (previo < 0)
					return false;
				g.Ruta.RemoveRange(previo + 1, g.Ruta.Count - previo - 1);
				var (ok, puntos) = Mundo.Buscador(tierra ? 0 : 0x19).Tramo(origen, punto);
				if (!ok)
					return false;
				foreach (var c in OpenArsenal.Motor.Unidades.Unidad.Remuestrear(Mundo, origen, puntos, tierra ? 6 : 9))
					g.Ruta.Add((ushort)c);
				g.Banderas &= ~0x14000000u;
				g.Trabajos.Borrar(0x1d);
			}

			g.Puntos[6] = punto;
			g.Trabajos.Fijar(0x15, b.DuenoOriginal);
			g.Trabajos.Enlazar(3, b);
			g.Banderas |= 0x1000;
			return true;
		}

		// vslot 0x204 del grupo + 0x20c del otro (FUN_00423043): suelta el enlace y el otro lo saca de su lista +0x4c y suelta sus enlaces a él
		Unidades.Edificio SoltarGrupo(Unidades.Edificio g, int rol)
		{
			if (g.Trabajos.Enlace<Unidades.Edificio>(rol) is not { } otro)
				return null;
			g.Trabajos.Desenlazar(rol);
			if (Grupos.TryGetValue(otro.Id, out var lista))
				lista.Remove(g.Id);
			otro.Trabajos.SoltarA(g);
			return otro;
		}

		// FUN_00426de2(grupo, 0x11, 1, 1): la entrada de la clase 0x11 del cupo +0x50 pone sus bytes +1 y +2 en 1
		static void MarcarCupo11(Unidades.Edificio g)
		{
			if (g.Cupo == null)
				return;
			for (var i = 0; i < 10; i++)
				if (g.Cupo[i * 4] == 0x11)
				{
					g.Cupo[i * 4 + 1] = 1;
					g.Cupo[i * 4 + 2] = 1;
					return;
				}
		}

		// vslot 0xbc: el centro de un edificio (FUN_0040a36a); el de un grupo = el de su enlace 4 o su celda +0x34 (FUN_00426ad7); el de lo
		// demás, su celda
		int CentroDe(object o) => o switch
		{
			Unidades.Edificio { Tipo: 14 } g => g.Trabajos.Enlace<object>(4) is { } e ? CentroDe(e) : g.X | g.Y << 8,
			Unidades.Edificio { Tipo: 13 } c => c.X | c.Y << 8,
			Unidades.Edificio b => b.Centro(Mundo),
			Camion c => c.Movil.Celda,
			_ => CeldaDe(o),
		};

		int DistanciaCeldas(int a, int b) => (byte)Mundo.Distancia(a & 0xff, a >> 8, b & 0xff, b >> 8);

		// búnker o rotonda (0x44 = FUN_00401f6e) con otro objeto (o nada) en la celda de su esquina (FUN_00455e57): su arma montada
		bool DefensaArmada(Unidades.Edificio b) => b.Tipo is 6 or 8 && Ocupacion.En(b.X | b.Y << 8) != OcupanteDe(b);

		/// <summary>FUN_00423568: incursión sin edificios enemigos. Las unidades de tierra (DAT_004c8d08) de campamentos en guerra con
		/// <paramref name="dueno"/>; cada grupo de aeródromo, en orden, toma de las que quedan (se reponen todas al agotarse) la de celda +0x34 más
		/// cercana a su centro (0xbc, estricto) como enlace 3.</summary>
		void IncursionContraUnidades(List<Unidades.Edificio> grupos, int dueno)
		{
			var enemigas = Tierra.Where(o => EnGuerra(dueno, o is Camion c ? c.Cuerpo.Dueno : ((IPartidaFabrica)this).DuenoDe(o))).ToList();
			if (enemigas.Count == 0)
				return;
			var quedan = new List<object>();
			foreach (var g in grupos)
			{
				if (quedan.Count == 0)
					quedan.AddRange(enemigas);
				var centro = CentroDe(g);
				object mejor = null;
				var dmin = 0x7fff;
				foreach (var o in quedan)
				{
					var d = DistanciaCeldas(centro, o is Camion c ? c.Movil.Celda : CeldaDe(o));
					if (d < dmin)
					{
						dmin = d;
						mejor = o;
					}
				}

				if (mejor == null)
					continue;
				g.Trabajos.Enlazar(3, mejor);
				quedan.Remove(mejor);
			}
		}

		/// <summary>FUN_00423973: empareja grupos de aeródromo con búnkeres y rotondas enemigos armados (0x44 y su arma en la esquina): mientras
		/// queden grupos, el par (grupo, defensa) de centros más cercanos (estricto, menos de 0x32; los grupos por fuera) pasa al enlace 0 del
		/// grupo y los dos salen de sus listas; las defensas se reponen al agotarse; sin par, termina.</summary>
		void IncursionContraDefensas(List<Unidades.Edificio> grupos, List<Unidades.Edificio> enemigos)
		{
			var libres = new List<Unidades.Edificio>(grupos);
			var defensas = new List<Unidades.Edificio>();
			while (libres.Count != 0)
			{
				if (defensas.Count == 0)
				{
					defensas.AddRange(enemigos.Where(DefensaArmada));
					if (defensas.Count == 0)
						break;
				}

				Unidades.Edificio g = null, d = null;
				var dmin = 0x32;
				foreach (var cg in libres)
				{
					var c = CentroDe(cg);
					foreach (var cd in defensas)
					{
						var dist = DistanciaCeldas(c, CentroDe(cd));
						if (dist < dmin)
						{
							dmin = dist;
							g = cg;
							d = cd;
						}
					}
				}

				if (g == null || d == null)
					break;
				libres.Remove(g);
				defensas.Remove(d);
				g.Trabajos.Enlazar(0, d);
			}
		}

		/// <summary>FUN_00423701: blancos de la incursión. De L20 (que se filtra en su lugar) salen la plataforma (10) y los que tienen el punto 5
		/// (+0x82) de un grupo de L40 a menos de 10 de su centro; de los demás, son candidatos la fábrica (1), el astillero y el aeródromo (3, 4),
		/// la rotonda armada (8) y el radar (9). Si queda L20, cada grupo de aeródromo toma el candidato de centro más cercano al suyo (estricto)
		/// como enlace 3 y quita de los candidatos los que están a 4 o menos de él; sin candidatos se reponen con todo L20.</summary>
		void IncursionReparto(List<Unidades.Edificio> grupos, List<Unidades.Edificio> terrestres, List<Unidades.Edificio> enemigos)
		{
			var candidatos = new List<Unidades.Edificio>();
			for (var i = 0; i < enemigos.Count;)
			{
				var b = enemigos[i];
				var cerca = b.Tipo == 10;
				if (!cerca)
				{
					var c = b.Centro(Mundo);
					cerca = terrestres.Any(t => DistanciaCeldas(c, t.Puntos[5]) < 10);
				}

				if (cerca)
				{
					enemigos.RemoveAt(i);
					continue;
				}

				if (b.Tipo is 1 or 3 or 4 or 9 || b.Tipo == 8 && DefensaArmada(b))
					candidatos.Add(b);
				i++;
			}

			if (enemigos.Count == 0)
				return;
			foreach (var g in grupos)
			{
				if (candidatos.Count == 0)
					candidatos.AddRange(enemigos);
				var centro = CentroDe(g);
				var dmin = 0x7fff;
				var elegido = 0;
				foreach (var b in candidatos)
				{
					var d = DistanciaCeldas(centro, b.Centro(Mundo));
					if (d < dmin)
					{
						g.Trabajos.Enlazar(3, b);
						elegido = b.Centro(Mundo);
						dmin = d;
					}
				}

				candidatos.RemoveAll(b => DistanciaCeldas(elegido, b.Centro(Mundo)) <= 4);
			}
		}

		// vslot 0x2c del grupo = FUN_00426b37: no es naval (+0x48 distinto de 3 y 6)
		static bool GrupoDeTierra(Unidades.Edificio g) => (g.Encargo & 0xff) is not 3 and not 6;

		/// <summary>FUN_00427cd6: ataque de un grupo de tierra (+0x48 = 2) contra <paramref name="enemigos"/> (L20) con los grupos
		/// <paramref name="grupos"/> (L40) del dueño. Separa los blancos libres de los cubiertos (FUN_004279d1). Si el grupo va por mar (+0x30 &amp;
		/// 0x20000000) y su transporte (enlace 0x13) no está listo, toma el blanco libre más barato desde su punto 0 (FUN_00427662): repliega y
		/// lo asigna. Si no, prueba asignarle uno libre y luego uno cubierto (FUN_00427717); sin blanco, un grupo que no va por mar busca un
		/// transporte (grupo 3 con 0x20000000 y un hueco en sus enlaces 0x15/0x16, FUN_0042795a) y se le une (FUN_004273cb); si no, repliega
		/// (FUN_0042743d).</summary>
		bool AtaqueTerrestre(Unidades.Edificio g, List<Unidades.Edificio> enemigos, List<Unidades.Edificio> grupos)
		{
			var (libres, cubiertos) = Cubiertos(grupos, enemigos);
			var porMar = (g.Banderas & 0x20000000) != 0;
			if (porMar)
			{
				var tr = g.Trabajos.Enlace<Unidades.Edificio>(0x13);
				var listo = tr != null && (tr.Banderas & 0x10000000) != 0 && (tr.Banderas & 0x800000) == 0;
				if (!listo && BlancoMasBarato(g, libres, g.Puntos[0], 0x40) is { } b)
				{
					Replegar(g);
					g.Puntos[6] = (ushort)b.Entrada(Mundo);
					g.Trabajos.Fijar(0x15, b.DuenoOriginal);
					g.Trabajos.Enlazar(3, b);
					g.Banderas |= 0x1000;
					return true;
				}
			}

			if (AsignarBlanco(g, libres, 0x40) || AsignarBlanco(g, cubiertos, 0x40))
				return true;
			if (porMar)
			{
				Replegar(g);
				return false;
			}

			List<Unidades.Edificio> sin15 = new(), sin16 = new();
			foreach (var t in grupos)
				if ((t.Encargo & 0xff) == 3 && (t.Banderas & 0x20000000) != 0)
				{
					if (t.Trabajos.Enlace<object>(0x15) == null)
						sin15.Add(t);
					else if (t.Trabajos.Enlace<object>(0x16) == null)
						sin16.Add(t);
				}

			var tra = TransporteMasBarato(g.Puntos[0], sin15) ?? TransporteMasBarato(g.Puntos[0], sin16);
			if (tra == null)
			{
				Replegar(g);
				return false;
			}

			tra.Trabajos.Enlazar(tra.Trabajos.Enlace<object>(0x15) == null ? 0x15 : 0x16, g);
			g.Trabajos.Enlazar(0x13, tra);
			UnirATransporte(g, tra.Puntos[2], tra.Puntos[3]);
			return true;
		}

		/// <summary>FUN_004279d1: copia los blancos y pasa a "cubiertos", grupo por grupo en el orden de la lista, los que tienen su centro
		/// (vslot 0xbc) a menos de 6 (toroidal) del punto +0x84 del grupo.</summary>
		(List<Unidades.Edificio> Libres, List<Unidades.Edificio> Cubiertos) Cubiertos(List<Unidades.Edificio> grupos, List<Unidades.Edificio> blancos)
		{
			var libres = new List<Unidades.Edificio>(blancos);
			var cubiertos = new List<Unidades.Edificio>();
			if (blancos.Count == 0)
				return (libres, cubiertos);
			foreach (var g in grupos)
			{
				int p = g.Puntos[6];
				for (var i = 0; i < libres.Count;)
				{
					var c = libres[i].Centro(Mundo);
					if (Mundo.Distancia(p & 0xff, p >> 8, c & 0xff, c >> 8) < 6)
					{
						cubiertos.Add(libres[i]);
						libres.RemoveAt(i);
					}
					else
						i++;
				}
			}

			return (libres, cubiertos);
		}

		/// <summary>FUN_00427662: el blanco de costo de ruta menor que <paramref name="tope"/> desde <paramref name="origen"/>: un grupo de tierra
		/// va a la entrada (0xb4) con la locomoción 0; uno naval, solo a los que reciben barcos (0x6c: astillero, refinería), a su punto de
		/// agua (0xb8) con la 0x19. Empata el primero.</summary>
		Unidades.Edificio BlancoMasBarato(Unidades.Edificio g, List<Unidades.Edificio> blancos, int origen, int tope)
		{
			Unidades.Edificio mejor = null;
			var tierra = GrupoDeTierra(g);
			foreach (var b in blancos)
			{
				if (!tierra && b.Tipo is not 3 and not 5)
					continue;
				if (Mundo.CostoRuta(tierra ? 0 : 0x19, origen, tierra ? b.Entrada(Mundo) : b.PuntoAgua(Mundo), tope, out var costo))
				{
					tope = costo;
					mejor = b;
				}
			}

			return mejor;
		}

		/// <summary>FUN_00427717: el blanco más barato desde el punto 5 (+0x82); si no es el que ya tiene (enlace 3): punto de llegada = su
		/// entrada (tierra) o su punto de agua (naval); si la ruta +0x88 no acaba ahí, la tira (+0x33 &amp;= 0xeb, variable 0x1d fuera); +0x84 =
		/// ese punto, variable 0x15 = su +0x1d, enlace 3 = el blanco, +0x31 |= 0x10.</summary>
		bool AsignarBlanco(Unidades.Edificio g, List<Unidades.Edificio> blancos, int tope)
		{
			var b = BlancoMasBarato(g, blancos, g.Puntos[5], tope);
			if (b == null || b == g.Trabajos.Enlace<Unidades.Edificio>(3))
				return false;
			var punto = (ushort)(GrupoDeTierra(g) ? b.Entrada(Mundo) : b.PuntoAgua(Mundo));
			if (g.Ruta.Count != 0 && g.Ruta[^1] != punto)   // FUN_0045c099: el último punto de la ruta +0x88
			{
				g.Banderas &= ~0x14000000u;
				g.Ruta.Clear();
				g.Trabajos.Borrar(0x1d);
			}

			g.Puntos[6] = punto;
			g.Trabajos.Fijar(0x15, b.DuenoOriginal);
			g.Trabajos.Enlazar(3, b);
			g.Banderas |= 0x1000;
			return true;
		}

		/// <summary>FUN_0042795a: el transporte (grupo) de costo de ruta menor desde <paramref name="origen"/> hasta su punto 2 (+0x7c), con la
		/// locomoción 4 y tope 0x7fff.</summary>
		Unidades.Edificio TransporteMasBarato(int origen, List<Unidades.Edificio> transportes)
		{
			Unidades.Edificio mejor = null;
			var tope = 0x7fff;
			foreach (var t in transportes)
				if (Mundo.CostoRuta(4, origen, t.Puntos[2], tope, out var costo))
				{
					tope = costo;
					mejor = t;
				}

			return mejor;
		}

		/// <summary>FUN_004273cb: puntos 2 y 3 = los del transporte; 4, 5 y 6 = el punto 3 (tierra) o, naval, 4 y 5 = el frente del muelle del
		/// 2 y 6 = el del 3 (FUN_00467005); sin ruta +0x88; +0x30 |= 0x20001000.</summary>
		void UnirATransporte(Unidades.Edificio g, ushort a, ushort b)
		{
			g.Puntos[2] = a;
			g.Puntos[3] = b;
			if (GrupoDeTierra(g))
				g.Puntos[4] = g.Puntos[5] = g.Puntos[6] = b;
			else
			{
				g.Puntos[4] = g.Puntos[5] = (ushort)Muelle(a);
				g.Puntos[6] = (ushort)Muelle(b);
			}

			g.Ruta.Clear();
			g.Banderas |= 0x20001000;
		}

		/// <summary>FUN_0042743d: repliegue del grupo. Puntos 4, 5 y 6 = el punto 0 (tierra) o el 1 (naval); 2 y 3 = el 0. Suelta sus
		/// enlaces 0x15 y 0x16 (y el otro grupo lo saca de su lista +0x4c y suelta sus enlaces a él: 0x20c = FUN_00423043), el 0x13 igual y
		/// además lo repliega, y el 3; fuera las variables 0x1d y 0x21 y la ruta +0x88; un grupo 3 pone 1, 1 en la entrada 0x11 de su cupo
		/// (FUN_00426de2); +0x30 &amp;= 0x837fefff.</summary>
		void Replegar(Unidades.Edificio g)
		{
			var v = GrupoDeTierra(g) ? g.Puntos[0] : g.Puntos[1];
			g.Puntos[4] = g.Puntos[6] = g.Puntos[5] = v;
			g.Puntos[2] = g.Puntos[3] = g.Puntos[0];
			SoltarGrupo(g, 0x15);
			SoltarGrupo(g, 0x16);
			if (SoltarGrupo(g, 0x13) is { } transporte)
				Replegar(transporte);

			g.Trabajos.Desenlazar(3);
			g.Trabajos.Borrar(0x1d);
			g.Trabajos.Borrar(0x21);
			g.Ruta.Clear();
			if ((g.Encargo & 0xff) == 3)
				MarcarCupo11(g);

			g.Banderas &= 0x837fefff;
		}

		/// <summary>FUN_00423e47: reparto en ronda de los grupos de <paramref name="lista"/> con la marca +0x30 &amp; 0x80000000: al primero sin
		/// marca se la pone y, si no tiene enlace 3 ni enlace 0, lo devuelve; si no queda ninguno, borra la marca de todos y devuelve null.</summary>
		static Unidades.Edificio ElegirGrupoAtaque(List<Unidades.Edificio> lista)
		{
			foreach (var g in lista)
			{
				if ((g.Banderas & 0x80000000) != 0)
					continue;
				g.Banderas |= 0x80000000;
				if (g.Trabajos.Enlace<object>(3) == null && g.Trabajos.Enlace<object>(0) == null)
					return g;
			}

			foreach (var g in lista)
				g.Banderas &= ~0x80000000;
			return null;
		}

		/// <summary>Sin uso: la fase 6 ya no tiene frontera (la incursión FUN_00423568, FUN_00423973 + FUN_00423701 está portada).</summary>
		public int FronteraFase6 { get => fronteraFase6; set { if (value > fronteraFase6) Infra.Contadores.Sube(nameof(FronteraFase6)); fronteraFase6 = value; } }

		int fronteraFase6;

		// FUN_00426eca(grupo, clase): los miembros actuales (byte +3) de la entrada del cupo +0x50 de esa clase; 0 si no está
		static int MiembrosDeClase(Unidades.Edificio g, int clase)
		{
			if (g.Cupo == null)
				return 0;
			for (var i = 0; i < 10; i++)
				if (g.Cupo[i * 4] == clase)
					return g.Cupo[i * 4 + 3];
			return 0;
		}
	}
}
