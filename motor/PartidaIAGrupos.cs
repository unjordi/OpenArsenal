using System.Collections.Generic;
using System.Linq;
using OpenArsenal.Motor.Unidades;
using Espiral = OpenArsenal.Logica.Terreno.Espiral;

namespace OpenArsenal.Motor
{
	/// <summary>El tick de los grupos de la IA (0x1a8 del grupo, tipo 14 = FUN_004289bf), que corre el recuento en su lugar de la lista.</summary>
	public sealed partial class Partida
	{
		/// <summary>El recuento corre la 0x1a8 de los grupos (FUN_004289bf) en su lugar de la lista.</summary>
		public bool GruposEnRecuento;

		/// <summary>Veces que el tick de un grupo llegó a una pieza sin portar (FUN_00427100, FUN_00427bbf, FUN_00427283, FUN_00427f83,
		/// FUN_004285a3).</summary>
		public int FronteraGrupo { get => fronteraGrupo; set { if (value > fronteraGrupo) Infra.Contadores.Sube(nameof(FronteraGrupo)); fronteraGrupo = value; } }
		int fronteraGrupo;

		/// <summary>FUN_004289bf: suelta los enlaces 3 y 0 si ya no está en guerra con su dueño (0xe0 = FUN_00454759). Sin enlace 4 y (humano
		/// o sin miembros) sale del juego (0x248 = FUN_00455ff5). Un grupo humano solo rehace su ruta de reunión (FUN_0042893a). Si no, la
		/// variable 8 cuenta 10 recuentos; al vencer elige líder (FUN_00427552) y, por categoría +0x48: 1 HQ y 5/6 mina/plataforma (con enlace
		/// 4) defienden (FUN_00428314); 2 fábrica: FUN_00427100 y FUN_00427bbf; 3 astillero: FUN_00427283, FUN_00427f83 y defiende; 7 nada; y
		/// luego FUN_004285a3.</summary>
		public void TickGrupo(Edificio g)
		{
			foreach (var rol in new[] { 3, 0 })
				if (g.Trabajos.Enlace<object>(rol) is { } x && !EnGuerra(g.Dueno, DuenoDe(x)))
					g.Trabajos.Desenlazar(rol);

			var sinMiembros = !Grupos.TryGetValue(g.Id, out var miembros) || miembros.Count == 0;
			var esCpu = g.Dueno < 8 && cpu[g.Dueno];
			if (g.Trabajos.Enlace<object>(4) == null && (!esCpu || sinMiembros))
			{
				SalirDelJuegoGrupo(g);
				return;
			}

			if (!esCpu)
			{
				RutaDeReunion(g);
				return;
			}

			var v8 = (short)g.Trabajos.Leer(8);
			if (v8 != 0)
			{
				g.Trabajos.Fijar(8, (ushort)(v8 - 1));
				return;
			}

			g.Trabajos.Fijar(8, 10);
			ElegirLider(g);
			switch (g.Encargo & 0xff)
			{
				case 1:
					DefenderGrupo(g);
					break;
				case 2:
					TransporteDelGrupo(g);
					BlancoNavalDelGrupo(g);
					MoverGrupo(g);
					return;
				case 3:
					AvionesDelAstillero(g);
					AvisoDelTransporte(g);
					DefenderGrupo(g);
					break;
				case 5 or 6:
					if (g.Trabajos.Enlace<object>(4) == null)
					{
						SalirDelJuegoGrupo(g);
						return;
					}
					DefenderGrupo(g);
					break;
				case 7:
					return;
			}

			MoverGrupo(g);
		}

		/// <summary>FUN_004285a3: el avance del grupo por su ruta +0x88. +0x33 &amp;= 0xf9. Con ruta que acaba en el punto 5 (+0x82): la variable
		/// 0x1d (30 sin ella) cuenta; al llegar a 0 suelta a los miembros que sobran (FUN_00426ef0) y +0x33 |= 4; si no, fuera la 0x1d. Con
		/// +0x30 &amp; 0x10001000: el líder (el miembro con +0x31 &amp; 0x20) y los demás disponibles (0x94), en la zona del punto 5 y sin +0x30
		/// &amp; 0x80, ordenados por la clave 0x258 (el nuevo antes de los iguales). Una ruta de tierra que pisa un tile que la locomoción 0 no
		/// pasa se tira; sin ruta, la larga (~FUN_0045b8a1, tope 10000; tierra 0, naval 0x19) del punto 4 al 6, remuestreada cada 6 / 9 (si no
		/// hay, nada más). Nodo de la ruta más cercano al punto 5 (FUN_0045c1dc). Si no va en asalto con transporte (+0x33 &amp; 1), hay líder o
		/// miembros y la proporción de fuerza propia en radio 10 (0x140 = FUN_00454bf8) pasa de 49: tierra con punto de obra en la ruta
		/// (FUN_0045c2b2) → +0x33 |= 2 y solo con ruta del jeep de menos de 11 hasta el nodo siguiente (FUN_0045c3f7) sigue; sin +0x33 &amp;
		/// 0x10, avanza al nodo siguiente si de ahí al final hay un enemigo a 5 (FUN_00428557) o, si no hay uno a 5 del punto 5 (FUN_004284bd),
		/// vuelve al nodo anterior; con 0x10, el siguiente al nodo más cercano al líder. Si no pasa, vuelve al nodo anterior. Luego la
		/// formación (FUN_004229eb, tabla de tierra 0x4bab78 o de barcos 0x4babdc) al punto 5 con el rumbo del tramo (FUN_0045c192).</summary>
		void MoverGrupo(Edificio g)
		{
			g.Banderas &= ~0x06000000u;
			if (g.Ruta.Count == 0 || g.Ruta[^1] != g.Puntos[5])
				g.Trabajos.Borrar(0x1d);
			else
			{
				var c = g.Trabajos.TryLeer(0x1d, out var v) ? (short)v : (short)0x1e;
				if (c != 0)
				{
					c--;
					g.Trabajos.Fijar(0x1d, (ushort)c);
					if (c == 0)
						SoltarSobrantes(g);
				}

				g.Banderas |= 0x04000000;
			}

			if ((g.Banderas & 0x10001000) == 0)
				return;
			object lider = null;
			var orden = new List<object>();
			var p5 = (int)g.Puntos[5];
			if (Grupos.TryGetValue(g.Id, out var miembros))
				foreach (var id in miembros)
				{
					var m = PorId(id);
					var b = BanderasDe30(m);
					if ((b & 0x2000) != 0)
					{
						lider = m;
						continue;
					}

					var c = CeldaDe(m);
					if (!Disponible94(m) || !Mundo.Zonas.Misma(c & 0xff, c >> 8, p5 & 0xff, p5 >> 8) || (b & 0x80) != 0)
						continue;
					var k = Clave258(m);
					var i = orden.FindIndex(x => k <= Clave258(x));
					orden.Insert(i < 0 ? orden.Count : i, m);
				}

			var tierra = GrupoDeTierra(g);
			if (tierra && !RutaPasable(0, g.Ruta))
				g.Ruta.Clear();
			if (g.Ruta.Count == 0)
			{
				if (!Mundo.RutaLarga(tierra ? 0 : 0x19, g.Puntos[4], g.Puntos[6], 0, 10000, out var lista))
					return;
				foreach (var n in Unidad.Remuestrear(Mundo, g.Puntos[4], lista, tierra ? 6 : 9))
					g.Ruta.Add((ushort)n);
			}

			var (cerca, anterior, siguiente, _) = NodoCercano(g.Ruta, g.Puntos[5]);
			var nuevo = anterior;
			var cambia = true;
			if ((g.Banderas & 0x01000000) == 0 && (lider != null || orden.Count != 0) && ProporcionDeFuerza(g, cerca, 10) > 0x31)
			{
				var puntoObra = cerca;
				var obra = tierra && Unidad.PuntoDeObraEnRuta(Mundo, g.Ruta, cerca, out puntoObra);   // FUN_0045c2b2 deja la celda de la obra en local_10
				if (obra)
					g.Banderas |= 0x02000000;
				if (obra && !(Mundo.CostoRuta(4, g.Puntos[5], siguiente, 0xff, out var costo) && (short)costo < 0xb))
					cambia = false;
				else if ((g.Banderas & 0x10000000) == 0)
				{
					if (AliadoEnRuta(g.Ruta, g.Dueno, siguiente))
						nuevo = siguiente;
					else if (AliadoCerca(g.Dueno, g.Puntos[5], 5))
						cambia = false;
				}
				else
				{
					var desde = lider != null ? CeldaDe(lider) : obra ? puntoObra : cerca;
					nuevo = NodoCercano(g.Ruta, desde).Siguiente;
				}
			}

			if (cambia)
				g.Puntos[5] = (ushort)nuevo;
			Formar(g, lider, orden, g.Puntos[5], RumboEnRuta(g.Ruta, g.Puntos[5]), tierra);
		}

		// vslot 0x258 de las unidades = ~FUN_00407b4a: la clave de formación de la tabla (+0x… de 0x4b91e0)
		static int Clave258(object o) => Datos30Tipo(o) is var t and >= 0 ? Datos.Unidades.Formacion[t] : 0;

		static int Datos30Tipo(object o) => o switch
		{
			Camion => 1, Quieto { EsUnidad: true } q => q.Tipo, Movil m => m.Tipo, Unidad u => u.Tipo, Avion a => a.Tipo, _ => -1,
		};

		/// <summary>FUN_0045c131 + FUN_0045c1dc: el nodo de la ruta más cercano a la celda (dx² + dy² toroidal, ~FUN_0045b843; el primero, y
		/// para en 0), el que era el más cercano antes que él (o el primero) y el siguiente (o él mismo si es el último).</summary>
		(int Cerca, int Anterior, int Siguiente, bool HaySiguiente) NodoCercano(List<ushort> ruta, int celda)
		{
			int mejor = 0, previo = 0, d = 0x7ffffffe;
			for (var i = 0; i < ruta.Count; i++)
			{
				var x = Mundo.DistanciaCuadrada(celda, ruta[i]);
				if (x < d)
				{
					previo = mejor;
					mejor = i;
					d = x;
					if (x == 0)
						break;
				}
			}

			var hay = mejor + 1 < ruta.Count;
			return (ruta[mejor], ruta[previo], hay ? ruta[mejor + 1] : ruta[mejor], hay);
		}

		/// <summary>FUN_0045c192: el rumbo del tramo del nodo más cercano al siguiente (o del anterior a él si es el último), ~FUN_0041aaff.</summary>
		int RumboEnRuta(List<ushort> ruta, int celda)
		{
			var (cerca, anterior, siguiente, hay) = NodoCercano(ruta, celda);
			return hay ? RumboCeldas(cerca, siguiente) : RumboCeldas(anterior, cerca);
		}

		/// <summary>0x140 del grupo = FUN_00454bf8(celda, r): en la espiral de radio r, la fuerza (0x10c) de los objetos en guerra con el dueño
		/// (0xe0) y la de sus aliados (0xd8 = FUN_004119d2), cada suma desde 1; las escala la cautela (FUN_00423277) y da propia·100/enemiga.</summary>
		int ProporcionDeFuerza(Edificio g, int celda, int r)
		{
			int propia = 1, enemiga = 1;
			var total = (2 * r + 1) * (2 * r + 1);
			for (var s = 0; s < total; s++)
			{
				var (x, y) = Mundo.Envolver((celda & 0xff) + Espiral.Celdas[s].X, (celda >> 8) + Espiral.Celdas[s].Y);
				if (Ocupacion.En(x | y << 8) is not IOcupante o || Fuerza(o) is var f && f == 0)
					continue;
				if (EnGuerra(g.Dueno, o.Dueno))
					enemiga += f;
				else if (o.Dueno < 8 && (diplomacia[g.Dueno * 8 + o.Dueno] & 1) != 0)
					propia += f;
			}

			var (pr, en) = Logica.Campamento.IA.EscalarFuerzas(Diplo.Cautela(g.Dueno), propia, enemiga);
			return pr * 100 / en;
		}

		/// <summary>FUN_00428557: desde el nodo igual a <paramref name="desde"/> hasta el final de la ruta, ¿algún nodo con un aliado fijo a 5
		/// (FUN_004284bd)?</summary>
		bool AliadoEnRuta(List<ushort> ruta, int dueno, int desde)
		{
			var k = ruta.IndexOf((ushort)desde);
			if (k < 0)
				return false;
			for (var i = k; i < ruta.Count; i++)
				if (AliadoCerca(dueno, ruta[i], 5))
					return true;
			return false;
		}

		/// <summary>FUN_004284bd(dueño, celda, r): en la espiral de radio r (la rejilla de ocupación, ~FUN_00455e57), un objeto aliado del dueño
		/// (FUN_004119d2: bit 0 de la diplomacia) que no es unidad (0x24) o es una defensa 39–43 (0x40).</summary>
		bool AliadoCerca(int dueno, int celda, int r)
		{
			var total = (2 * r + 1) * (2 * r + 1);
			for (var s = 0; s < total; s++)
			{
				var (x, y) = Mundo.Envolver((celda & 0xff) + Espiral.Celdas[s].X, (celda >> 8) + Espiral.Celdas[s].Y);
				if (Ocupacion.En(x | y << 8) is IOcupante o && o.Dueno < 8 && (diplomacia[dueno * 8 + o.Dueno] & 1) != 0
					&& (!o.EsUnidad || Unidad.Defensa(Datos30Tipo(o))))
					return true;
			}

			return false;
		}

		/// <summary>FUN_004229eb: rumbo &gt; 15 → el del líder (+0x4d; sin líder, nada); el líder recibe 0x284(destino, rumbo) y los demás un
		/// puesto de la tabla girado por el rumbo (Logica.Unidades.Formacion.Asignar).</summary>
		void Formar(Edificio g, object lider, List<object> resto, int destino, int rumbo, bool tierra)
		{
			var cl = lider == null ? null : CuerpoODe(lider);
			if (rumbo > 15)
			{
				if (cl == null)
					return;
				rumbo = cl.Movil.Rumbo;
			}

			if (lider != null)
				Orden284(lider, destino, rumbo);
			foreach (var (m, x, y) in Logica.Unidades.Formacion.Asignar(destino & 0xff, destino >> 8, (byte)rumbo, resto,
				         tierra ? Logica.Unidades.Formacion.Tierra : Logica.Unidades.Formacion.Barcos,
				         o => (CeldaDe(o) & 0xff, CeldaDe(o) >> 8), Clave258, Mundo.Ancho, Mundo.Alto))
				Orden284(m, x | y << 8, rumbo);
		}

		// 0x284(celda, rumbo): la de tierra ~FUN_0042295a / el posado ~FUN_00403fb8 (Unidad.OrdenFormacion); en el cuerpo de una unidad del
		// archivo que no corre, igual; el avión en vuelo FUN_00406736 (Avion.OrdenMover)
		void Orden284(object o, int celda, int rumbo)
		{
			if (o is Avion av && Vuelo.Contains(av))
			{
				av.OrdenMover(celda, rumbo);
				return;
			}
			if (o is Avion || CuerpoODe(o) is not { } u)
			{
				FronteraGrupo++;
				return;
			}

			u.OrdenFormacion(celda, rumbo);
		}

		/// <summary>FUN_00426ef0: cada miembro sin +0x30 &amp; 0x2080 cuya clase (0x254) no tiene sobrante en el cupo (FUN_00426e10 con la
		/// pasada 0: mínimo − miembros, 0 sin entrada) sale del grupo (FUN_00426d0e).</summary>
		void SoltarSobrantes(Edificio g)
		{
			if (!Grupos.TryGetValue(g.Id, out var miembros))
				return;
			foreach (var id in miembros.ToArray())
			{
				var m = PorId(id);
				if ((BanderasDe30(m) & 0x2080) != 0 || Datos30Tipo(m) is var t && t < 0)
					continue;
				if (Falta(g, Datos.Unidades.Clase[t], false) == 0)
					QuitarDelGrupo(g, m, id);
			}
		}

		/// <summary>FUN_00426d0e: sale de la lista +0x4c, el grupo suelta su enlace 0x11 si era él, él suelta el 0x12 y apaga +0x31 &amp; 0x20.</summary>
		void QuitarDelGrupo(Edificio g, object m, uint id)
		{
			if (Grupos.TryGetValue(g.Id, out var l))
				l.Remove(id);
			var l11 = g.Trabajos.Enlace<object>(0x11);
			if (l11 != null && (ReferenceEquals(l11, m) || CuerpoODe(l11) is { } a && a == CuerpoODe(m)))
				g.Trabajos.Desenlazar(0x11);
			switch (m)
			{
				case Quieto q:
					if (CuerpoDe(q) is { } cq)
						cq.Trabajos.Desenlazar(0x12);
					if (enlacesArchivo.TryGetValue(q.Id, out var le))
						le.RemoveAll(x => x.Rol == 0x12);
					break;
				default:
					TrabajosDe(m)?.Desenlazar(0x12);
					break;
			}

			Mod30(m, ~0x2000, 0);
		}

		// 0x248 del grupo = FUN_00455ff5 (también su 0x244 = ~FUN_0042674c): +0x30 |= 4 y a la cola de bajas; al sacarlo, la 0x240
		// (~FUN_0040c129, tipo 14) lo quita de la lista DAT_004d6628 y ~FUN_0045609a hace que todos suelten sus enlaces a él (QuitarEdificio);
		// su destructor (vslot 0 = ~FUN_004268dd → ~FUN_004268f9: libera la ruta +0x88 y la lista +0x4c; el del objeto base, ~FUN_004546d6 →
		// ~FUN_004546f2, sus listas) no tiene efecto en el Motor
		void SalirDelJuegoGrupo(Edificio g)
		{
			g.Banderas |= 4;
			if (!Cola.Contains(g))
				Cola.Add(g);
		}

		/// <summary>FUN_0042893a: tierra (0x2c = FUN_00426b37) con la locomoción del jeep (4) y paso 6; naval con la del 0x13 y paso 9. Una ruta
		/// +0x88 de tierra que pisa un tile que el 4 no pasa (FUN_0045c0e6) se tira (~FUN_0045aeed); sin ruta, la rehace hasta el punto 6
		/// (FUN_004288d3).</summary>
		void RutaDeReunion(Edificio g)
		{
			var tierra = GrupoDeTierra(g);
			var (tipo, paso) = tierra ? (4, 6) : (0x13, 9);
			if (tierra && !RutaPasable(4, g.Ruta))
				g.Ruta.Clear();
			if (g.Ruta.Count == 0)
				RehacerRuta(g, tipo, g.Puntos[6], paso);
		}

		/// <summary>FUN_0045c0e6: todos los nodos de la ruta sobre tiles que el tipo pasa (bitset de la tabla 0x4b9230, ~FUN_0045443e).</summary>
		bool RutaPasable(int tipo, List<ushort> ruta) => ruta.All(c => Mundo.Pasable(tipo, c & 0xff, c >> 8));

		/// <summary>FUN_004288d3: tira la ruta +0x88, busca la larga (~FUN_0045b8a1, sin cercanía, tope 10000) del punto 4 (+0x80) al destino,
		/// la remuestrea desde el punto 4 cada <paramref name="paso"/> (~FUN_0045be68; sin ruta queda solo el punto 4) y los puntos 5 y 6 = su
		/// último nodo (~FUN_0045c099).</summary>
		void RehacerRuta(Edificio g, int tipo, int destino, int paso)
		{
			g.Ruta.Clear();
			Mundo.RutaLarga(tipo, g.Puntos[4], destino, 0, 10000, out var lista);
			foreach (var c in Unidad.Remuestrear(Mundo, g.Puntos[4], lista ?? new List<int>(), paso))
				g.Ruta.Add((ushort)c);
			g.Puntos[5] = g.Puntos[6] = g.Ruta[^1];
		}

		/// <summary>FUN_00427552: el líder (enlace 0x11) es el miembro de más fuerza (0x10c, en short) disponible (0x94), en la zona del punto
		/// 5 (+0x82, ~FUN_00431fce) y a menos de 10 de él (~FUN_0043121b); el líder anterior pierde +0x30 &amp; 0x2000 y, si está en la zona del
		/// punto, cuenta con su fuerza y su celda pasa a ser el punto de comparación. Cada miembro pierde +0x30 &amp; 0x2000; el elegido la
		/// recupera.</summary>
		void ElegirLider(Edificio g)
		{
			short mejor = -1;
			var punto = (int)g.Puntos[5];
			var lider = g.Trabajos.Enlace<object>(0x11);
			if (lider != null)
			{
				Mod30(lider, ~0x2000, 0);
				var c = CeldaDe(lider);
				if (Mundo.Zonas.Misma(c & 0xff, c >> 8, punto & 0xff, punto >> 8))
				{
					punto = c;
					mejor = (short)Fuerza(lider);
				}
			}

			if (Grupos.TryGetValue(g.Id, out var miembros))
				foreach (var id in miembros.ToArray())
				{
					var m = PorId(id);
					if ((BanderasDe30(m) & 0x2000) != 0)
						Mod30(m, ~0x2000, 0);
					var c = CeldaDe(m);
					if (Disponible94(m) && Mundo.Zonas.Misma(c & 0xff, c >> 8, punto & 0xff, punto >> 8)
						&& (byte)Mundo.Distancia(c & 0xff, c >> 8, punto & 0xff, punto >> 8) < 10)
					{
						var f = (short)Fuerza(m);
						if (mejor < f)
						{
							lider = m;
							mejor = f;
						}
					}
				}

			if (lider != null)
			{
				Mod30(lider, ~0, 0x2000);
				g.Trabajos.Enlazar(0x11, lider);
			}
		}

		/// <summary>vslot 0x94: FUN_004193a7 (unidades salvo las de abajo) = sin +0x30 &amp; 0x84, armada (0x8c) y sin reparación pendiente
		/// (0x344 = FUN_004195cd); transporte y aerodeslizador (25, 28) = FUN_00467499: +0x30 con 0x4000000 y 0x20; submarino 21, PT Boat 27,
		/// defensas 39–43, sumergido 44 y avión 45: no.</summary>
		bool Disponible94(object o)
		{
			var (tipo, dueno, b) = Datos30(o);
			if (o is Edificio || tipo < 0)
				return false;
			if (tipo is 25 or 28)
				return (b & 0x4000000) != 0 && (b & 0x20) != 0;
			if (tipo is 21 or 27 or (>= 39 and <= 45))
				return false;
			if ((b & 0x84) != 0 || !Unidad.Armada(tipo))
				return false;
			int vida;
			if (o is Avion a)
				vida = a.Vida;
			else if (o is Quieto q && !cuerpos.ContainsKey(q) && archivoUnidades.TryGetValue(q.Id, out var au))
				vida = au.Vida;
			else if (CuerpoODe(o) is { } u)
				vida = u.Vida;
			else
				return false;
			return !Logica.Unidades.Servicio.NecesitaReparacion(vida, Datos.Unidades.VidaMax[tipo], dueno < 8 ? umbralReparacion[dueno] : 0);
		}

		// +0x30 de un objeto: (b &amp; y) | o; en un Quieto con cuerpo, en los dos
		void Mod30(object o, int y, int or)
		{
			switch (o)
			{
				case Quieto q:
					q.BanderasObjeto = q.BanderasObjeto & y | or;
					if (CuerpoDe(q) is { } cq)
						cq.Movil.Banderas = (Movil.Estado)((int)cq.Movil.Banderas & y | or);
					break;
				case Avion a:
					a.Banderas = (uint)((int)a.Banderas & y | or);
					break;
				default:
					if (UnidadDe(o) is { } u)
						u.Movil.Banderas = (Movil.Estado)((int)u.Movil.Banderas & y | or);
					break;
			}
		}

		/// <summary>FUN_00428314 (Logica.Campamento.Defensa): centro, tipo y arma por categoría (~FUN_0045c580 toma el alcance del arma,
		/// DAT_004bc3cc) — 1 HQ: punto 0, tipo 9, arma 0xb, radio 0x20; 3 astillero: punto 1, 0x16, 0xd, 0x18; 5 mina: punto 0, 9, 9, 0x10; 6 plataforma: punto 1, 0x16, 0xd, 0x10. Si ya defiende
		/// (+0x33 &amp; 0x40) y su blanco (enlace 3) está en la zona del centro y a tiro por ruta (~FUN_0045c580), nada; si no, repliega
		/// (FUN_0042743d). Candidatos: los avistados del campamento (+0x4c) que no vuelan (0x38) ni van sumergidos (0x3c) y están en la zona del
		/// centro; FUN_00427ab3 toma el primero con su celda (0xbc) a Chebyshev ≤ radio del centro y a tiro por ruta con el arma 8. Con él: si
		/// el grupo va por mar (+0x33 &amp; 0x20), repliega; si no, punto 6 = su celda, enlace 3 = él y +0x30 |= 0x40001000.</summary>
		void DefenderGrupo(Edificio g)
		{
			var cat = g.Encargo & 0xff;
			var (centro, tipo, arma, radio) = cat switch
			{
				1 => (g.Puntos[0], 9, 0xb, 0x20),
				2 => (g.Puntos[0], 9, 9, 0x18),
				3 => (g.Puntos[1], 0x16, 0xd, 0x18),
				5 => (g.Puntos[0], 9, 9, 0x10),
				_ => (g.Puntos[1], 0x16, 0xd, 0x10),
			};
			int cx = centro & 0xff, cy = centro >> 8;
			if ((g.Banderas & 0x40000000) != 0)
			{
				if (g.Trabajos.Enlace<object>(3) is { } b)
				{
					var c = CeldaDe(b);
					if (Mundo.Zonas.Misma(cx, cy, c & 0xff, c >> 8) && Mundo.ATiroPorRuta(tipo, centro, c, Datos.Armas.Alcance[arma], radio))
						return;
				}

				Replegar(g);
			}

			var cands = AvistadosDeSuperficie(g.Dueno).Where(x => CeldaDe(x) is var c && Mundo.Zonas.Misma(cx, cy, c & 0xff, c >> 8)).ToList();
			if (cands.Count == 0 || BuscarBlanco(cands, centro, tipo, radio) is not { } b2)
				return;
			if ((g.Banderas & 0x20000000) == 0)
			{
				g.Puntos[6] = (ushort)CeldaDe(b2);
				g.Trabajos.Enlazar(3, b2);
				g.Banderas |= 0x40001000;
			}
			else
				Replegar(g);
		}

		// los avistados del campamento (+0x4c) que no vuelan (0x38: 45–54) ni van sumergidos (0x3c: 44)
		List<object> AvistadosDeSuperficie(int dueno) => Avistados.TryGetValue(dueno, out var vistos)
			? vistos.Select(PorId).Where(x => !(x is Avion || EsUnidad(x) && Datos30(x).Tipo >= 44)).ToList()
			: new List<object>();

		/// <summary>FUN_00427ab3: el primero de la lista con su celda (0xbc) a Chebyshev ≤ radio del centro y a tiro por ruta (~FUN_0045c580)
		/// con el arma 8 (alcance 3).</summary>
		object BuscarBlanco(List<object> cands, int centro, int tipo, int radio)
		{
			foreach (var x in cands)
			{
				var c = CeldaDe(x);
				if ((byte)Mundo.Distancia(centro & 0xff, centro >> 8, c & 0xff, c >> 8) <= radio && Mundo.ATiroPorRuta(tipo, centro, c, Datos.Armas.Alcance[8], radio))
					return x;
			}

			return null;
		}

		/// <summary>FUN_00427100 (fábrica, por mar: +0x30 &amp; 0x20000000): sin transporte (enlace 0x13) que vaya por mar, repliega. Con él: su
		/// cupo de clase 0x11 = (miembros de los grupos de sus enlaces 0x15 y 0x16)/4 + 1 en mínimo y alto (FUN_00426de2); los miembros
		/// propios con +0x31 &amp; 0x10 en la zona del punto 2 (+0x7c) se ordenan por fuerza (FUN_004270ab: cada uno detrás del primero que
		/// no lo supera) y, con transportes en la lista del otro (clase 0x11, sin +0x30 &amp; 0x8000020 y con 0x20001000), se embarcan
		/// (FUN_00426f57).</summary>
		void TransporteDelGrupo(Edificio g)
		{
			if ((g.Banderas & 0x20000000) == 0)
				return;
			if (g.Trabajos.Enlace<Edificio>(0x13) is not { } tr || (tr.Banderas & 0x20000000) == 0)
			{
				Replegar(g);
				return;
			}

			short n = 0;
			foreach (var rol in new[] { 0x15, 0x16 })
				if (tr.Trabajos.Enlace<Edificio>(rol) is { } o)
					n += (short)(Grupos.TryGetValue(o.Id, out var lo) ? lo.Count : 0);
			var c = (byte)(n / 4 + 1);
			MarcarCupo(tr, 0x11, c, c);
			var a = new List<object>();
			var p2 = (int)g.Puntos[2];
			if (Grupos.TryGetValue(g.Id, out var miembros))
				foreach (var id in miembros)
				{
					var m = PorId(id);
					var cm = CeldaDe(m);
					if ((BanderasDe30(m) & 0x1000) == 0 || !Mundo.Zonas.Misma(p2 & 0xff, p2 >> 8, cm & 0xff, cm >> 8))
						continue;
					var f = Fuerza(m);
					var i = a.FindIndex(x => Fuerza(x) <= f);
					a.Insert(i < 0 ? a.Count : i + 1, m);
				}

			if (a.Count == 0)
				return;
			var b = new List<object>();
			if (Grupos.TryGetValue(tr.Id, out var otros))
				foreach (var id in otros)
				{
					var x = PorId(id);
					var bx = BanderasDe30(x);
					if (Datos30Tipo(x) is var t && t >= 0 && Datos.Unidades.Clase[t] == 0x11 && (bx & 0x8000020) == 0 && (bx & 0x20001000) != 0)
						b.Add(x);
				}

			if (b.Count != 0)
				Embarcar(a, b, p2);
		}

		/// <summary>FUN_00426f57: por cada transporte, el más cercano al muelle (Chebyshev; uno en ferry, +0x33 &amp; 0x20, solo si su variable 1
		/// es ese muelle con los bytes cruzados) recibe, en el orden de la lista, 4 − su carga (0x108) que abordan (0x3e0) y pierden +0x30 &amp;
		/// 0x08001000; si él esperaba (+0x31 &amp; 0x10) embarca en el muelle (0x494 / 0x4a0) y lo pierde; sale de la lista de transportes.</summary>
		void Embarcar(List<object> unidades, List<object> transportes, int muelle)
		{
			var cruzado = (short)((muelle & 0xff) << 8 | muelle >> 8 & 0xff);
			var ia = 0;
			while (ia < unidades.Count)
			{
				if (transportes.Count == 0)
					return;
				object mejor = null;
				var dmin = 0x7fff;
				foreach (var t in transportes)
				{
					var ct = CeldaDe(t);
					var d = (byte)Mundo.Distancia(muelle & 0xff, muelle >> 8, ct & 0xff, ct >> 8);
					if (d >= dmin)
						continue;
					if ((BanderasDe30(t) & 0x20000000) != 0 && (short)(TrabajosDe(t)?.Leer(1) ?? 0) != cruzado)
						continue;
					mejor = t;
					dmin = d;
				}

				if (mejor == null)
					return;
				var tu = Agente(mejor);
				for (var k = 4 - CargaFerry(mejor); k > 0 && ia < unidades.Count; k--)
				{
					var x = unidades[ia++];
					if (Agente(x) is { } u)
					{
						Entrar(x, u);
						u.Abordar(muelle, mejor);
						Salir(x, u);
					}
					else
						FronteraGrupo++;
					Mod30(x, unchecked((int)0xf7ffefff), 0);
				}

				if ((BanderasDe30(mejor) & 0x1000) != 0)   // +0x31 & 0x10
				{
					if (tu != null)
					{
						Entrar(mejor, tu);
						tu.EmbarcarPorOrden(muelle);
						Salir(mejor, tu);
					}
					else
						FronteraGrupo++;
					Mod30(mejor, ~0x1000, 0);
				}

				transportes.Remove(mejor);
			}
		}

		/// <summary>FUN_00427bbf (fábrica): +0x33 &amp;= ~1 y suelta el enlace 0. Con ruta +0x88 y +0x30 &amp; 0x10001000, entre los avistados de
		/// superficie busca por los nodos de la ruta (FUN_00427b3c), hasta el primero a menos de 8 del final: el primero con un blanco
		/// (FUN_00427ab3, tipo 9, radio 8) da el punto 6 y el enlace 0; si ningún nodo anterior quedó a menos de 8 del punto 5, +0x33 |= 1.</summary>
		void BlancoNavalDelGrupo(Edificio g)
		{
			g.Banderas &= ~0x01000000u;
			g.Trabajos.Desenlazar(0);
			if (g.Ruta.Count == 0 || (g.Banderas & 0x10001000) == 0)
				return;
			var cands = AvistadosDeSuperficie(g.Dueno);
			if (cands.Count == 0)
				return;
			var fin = (int)g.Ruta[^1];
			g.Puntos[6] = (ushort)fin;
			var lejos = true;
			int p5 = g.Puntos[5];
			foreach (int nodo in g.Ruta.ToArray())
			{
				if ((byte)Mundo.Distancia(nodo & 0xff, nodo >> 8, fin & 0xff, fin >> 8) < 8)
					return;
				if ((byte)Mundo.Distancia(nodo & 0xff, nodo >> 8, p5 & 0xff, p5 >> 8) < 8)
					lejos = false;
				if (BuscarBlanco(cands, nodo, 9, 8) is { } b)
				{
					g.Puntos[6] = (ushort)nodo;
					g.Trabajos.Enlazar(0, b);
					if (lejos)
						g.Banderas |= 0x01000000;
					return;
				}
			}
		}

		/// <summary>FUN_00427283 (astillero, Logica.Campamento.Portaaviones): con n portaaviones en el cupo (clase 0x12, FUN_00426eca), los
		/// cupos de cazas (0x1f) y bombarderos (0x21) navales = mínimo 2n, alto 4n (FUN_00426de2); de la lista de tierra, los del dueño con el
		/// grupo en su enlace 0x12: los portaaviones con menos de 8 a bordo (0x108) y los aviones navales, emparejados en orden: el avión recibe
		/// 0x2a4(portaaviones) (posado: ~FUN_00403ed2 = aterrizar en él; en vuelo: ~FUN_00418ff0, frontera).</summary>
		void AvionesDelAstillero(Edificio g)
		{
			var n = MiembrosDeClase(g, 0x12);
			if (n == 0)
				return;
			var (alto, min) = Logica.Campamento.Portaaviones.CupoAviones(n).Value;
			MarcarCupo(g, 0x1f, (byte)min, (byte)alto);
			MarcarCupo(g, 0x21, (byte)min, (byte)alto);
			var propias = Tierra.ToArray().Where(o => DuenoDe(o) == g.Dueno && EnlaceSinCuerpo(o, 0x12) == g);
			foreach (var (avion, porta) in Logica.Campamento.Portaaviones.Emparejar(propias,
				         o => Datos30Tipo(o) is var t && t >= 0 ? Datos.Unidades.Clase[t] : 0, CargaFerry))
			{
				if (Agente(avion) is { } u && Unidad.Estacionado(u.Tipo))
				{
					Entrar(avion, u);
					u.OrdenAterrizar(porta);
					Salir(avion, u);
				}
				else
					FronteraGrupo++;
			}
		}

		/// <summary>FUN_00427f83 (astillero por mar, +0x33 &amp; 0x20), con el frente del muelle del punto 3 (~FUN_00467005): sin +0x30 &amp;
		/// 0x800000 ni 0x8000000, a menos de 15 del punto 5 pone 0x8000000; con 0x8000000, la variable 0x20 (3 sin ella) cuenta y en 0 se borra
		/// y pone 0x800000; con 0x800000, si la proporción de fuerza en radio 10 del muelle (0x140) es menor que 50, vuelve (FUN_00427f25:
		/// +0x30 &amp;= ~0x08800000, fuera la 0x20, punto 6 = el frente del muelle del 3 y punto 4 = el del 2 si no lo era).</summary>
		void AvisoDelTransporte(Edificio g)
		{
			if ((g.Banderas & 0x20000000) == 0)
				return;
			var m = Muelle(g.Puntos[3]);
			if ((g.Banderas & 0x800000) != 0)
			{
				if (ProporcionDeFuerza(g, m, 10) < 0x32)
				{
					g.Banderas &= ~0x08800000u;
					g.Trabajos.Borrar(0x20);
					g.Puntos[6] = (ushort)Muelle(g.Puntos[3]);
					var m2 = (ushort)Muelle(g.Puntos[2]);
					if (g.Puntos[4] != m2)
						g.Puntos[4] = m2;
				}
			}
			else if ((g.Banderas & 0x8000000) == 0)
			{
				int p5 = g.Puntos[5];
				if ((byte)Mundo.Distancia(m & 0xff, m >> 8, p5 & 0xff, p5 >> 8) < 0xf)
					g.Banderas |= 0x8000000;
			}
			else
			{
				var v = g.Trabajos.TryLeer(0x20, out var x) ? (short)x : (short)3;
				if (v == 0)
				{
					g.Trabajos.Borrar(0x20);
					g.Banderas |= 0x800000;
				}
				else
					g.Trabajos.Fijar(0x20, (ushort)(v - 1));
			}
		}

		// 0x1f4(rol) sin crear el cuerpo de una unidad del archivo que no corre (sus enlaces del archivo o los que se le cambiaron)
		object EnlaceSinCuerpo(object o, int rol)
		{
			if (o is Avion av)   // el avión en vuelo corre con sus propios enlaces
				return av.Trabajos.Enlace<object>(rol);
			if (o is Quieto q && !cuerpos.ContainsKey(q))
			{
				var l = enlacesArchivo.TryGetValue(q.Id, out var la) ? la
					: archivoQuietos.TryGetValue(q.Id, out var a) ? a.Enlaces.Select(e => ((ushort)e.Rol, e.Id)).ToList() : null;
				return l?.Where(e => e.Item1 == rol).Select(e => PorId(e.Item2)).FirstOrDefault();
			}

			return TrabajosDe(o)?.Enlace<object>(rol);
		}

		/// <summary>La suma (mod 2³²) de las banderas +0x30 de los miembros del grupo (lista +0x4c), para compararla con el exe.</summary>
		public uint SumaBanderasMiembros(Edificio g) =>
			Grupos.TryGetValue(g.Id, out var l) ? l.Aggregate(0u, (a, id) => unchecked(a + (uint)BanderasDe30(PorId(id)))) : 0u;
	}
}
