using OpenArsenal.Logica.Unidades;
using Espiral = OpenArsenal.Logica.Terreno.Espiral;

namespace OpenArsenal.Motor.Unidades
{
	// OBRA DEL BULLDOZER (tipo 0, vtable 0x4a6270). Variables: 0xb = tipo de edificio, 1 = esquina de la huella (bytes cruzados, FUN_00471b00),
	// 0x1a = índice de la espiral (DAT_004c9978), 7 = salidas de 0xe, 8 = ticks atorado en 0xf. Pila tras la orden: 0xe → 0xf → 0x10.
	public sealed partial class Unidad
	{
		/// <summary>Lo que la obra toma de la partida: cobrar y abonar finanzas (vslots 0x128 = FUN_00454964 y 0x124 = FUN_00454987, recurso 0),
		/// la lista global de efectos (DAT_004cadc0) y ¿la celda es territorio de un ALIADO? (FUN_0040fcd6).</summary>
		public System.Action<int> CobrarFinanzas = _ => { };
		public System.Action<int> AbonarFinanzas = _ => { };
		public System.Collections.Generic.List<Efectos.Efecto> EfectosObra;
		public System.Func<int, int, bool> TerritorioAliado = (_, _) => false;
		/// <summary>FUN_00409c73(tipo, dueño, dueño original, x, y): crea y activa el edificio (lo da la partida).</summary>
		public System.Func<int, int, int, int, int, Edificio> CrearEdificio = (_, _, _, _, _) => null;
		/// <summary>Lo que el asalto toma de la partida: las candidatas del plan del campamento (FUN_00425ef7 con las finanzas del dueño),
		/// la fuerza enemiga alrededor de una celda (0x13c) y si el HQ de ese campamento se puede tomar.</summary>
		public System.Func<int, System.Collections.Generic.List<(int Tipo, int X, int Y)>> PlanCandidatas = _ => new();
		public System.Func<int, int, int> FuerzaEnemiga = (_, _) => 0;
		public System.Func<int, Edificio> HQAsaltable = _ => null;
		/// <summary>La muerte (vslot 0x244(1)) y el cambio de dueño del HQ (su vslot 0x2c0 = FUN_00461d69 = Partida.CambiarDuenoHQ), de la partida.</summary>
		public System.Action<Unidad> MorirObra = _ => { };
		public System.Action<Edificio, Unidad> CapturarHQ = (_, _) => { };

		const int TipoBandera = 2;

		/// <summary>Orden de construir (vslot 0x498 = FUN_0040f8a7): cobra el costo (tabla +6), variables 0xb = tipo, 1 = esquina (cruzada),
		/// 0x1a = 0, empuja 0x10, 0xf y 0xe, y por cada celda de la huella (fila mayor) una bandera de obra (efecto 2 diferido 2·k, capa 1,
		/// banderas 0x20, del dueño) y la celda pierde 0x800 (construible).</summary>
		public void OrdenObra(int tipo, int x, int y)
		{
			int n = Datos.Edificios.Huella[tipo];
			CobrarFinanzas(Datos.Edificios.Costo[tipo]);
			Trabajos.Fijar(0xb, tipo);
			Trabajos.Fijar(1, GroundObj.Intercambiar(x | y << 8));
			Trabajos.Fijar(0x1a, 0);
			Trabajos.Empujar(0x10);
			Trabajos.Empujar(0xf);
			Trabajos.Empujar(0xe);
			var espera = 0;
			for (var j = 0; j < n; j++)
				for (var i = 0; i < n; i++)
				{
					Efectos.Efecto.CrearDiferido(EfectosObra, TipoBandera, 0, (short)((x + i) * 24 + 12), (short)((y + j) * 24 + 12), 1, 0x20,
						(ushort)espera, (byte)Dueno, Movil.Mundo.Ancho * 24, Movil.Mundo.Alto * 24);
					Movil.Mundo.PonerCelda(x + i, y + j, Movil.Mundo.Celda(x + i, y + j) & 0xf7ff);
					espera += 2;
				}
		}

		(int X, int Y, int N) SitioObra()
		{
			var c = GroundObj.Intercambiar(Trabajos.Leer(1));
			return (c & 0xff, c >> 8, Datos.Edificios.Huella[Trabajos.Leer(0xb) & 0xffff]);
		}

		// celda de la espiral i alrededor del centro de la huella (esquina + n/2), envuelta (FUN_0043111c / FUN_00431140)
		int CeldaEspiral(int x, int y, int n, int i)
		{
			var (ex, ey) = Movil.Mundo.Envolver(Espiral.Celdas[i].X + x + (n >> 1), Espiral.Celdas[i].Y + y + (n >> 1));
			return ex | ey << 8;
		}

		// 0x49c = FUN_0040f9c7: con toda la huella en banda ≤ 4 (FUN_00432b50 → FUN_004320b1) la meta es el centro, 0x1a = 0 y la cima pasa a GoDest
		bool ZonaLista(int x, int y, int n)
		{
			for (var j = 0; j < n; j++)
				for (var i = 0; i < n; i++)
					if (Logica.Terreno.TerrenoMutable.Banda(Movil.Mundo.Celda(x + i, y + j) & 0xff) > 4)
						return false;
			var (ex, ey) = Movil.Mundo.Envolver(x + n / 2, y + n / 2);
			Movil.Destino = ex | ey << 8;
			Trabajos.Fijar(0x1a, 0);
			Trabajos.Reemplazar(Trabajos.GoDest);
			return true;
		}

		// ¿celda erosionable (0x400) y no la propia? (FUN_0045aebb)
		bool Parada(int meta) => (Movil.Mundo.Celda(meta & 0xff, meta >> 8) & 0x400) != 0 && meta != Movil.Celda;

		/// <summary>0xd (vslot 0x4a0 = FUN_0040fa3e): si la zona no está lista, baja el índice 0x1a hasta 0 fijando cada celda de la espiral como
		/// meta; en la primera erosionable que no es la suya empuja GoDest; agotado, la cima pasa a 0xe.</summary>
		void ObraBajar()
		{
			var (x, y, n) = SitioObra();
			if (ZonaLista(x, y, n))
				return;
			var v = Trabajos.Leer(0x1a);
			while ((short)v != 0)
			{
				v = (v - 1) & 0xffff;
				Trabajos.Fijar(0x1a, v);
				Movil.Destino = CeldaEspiral(x, y, n, v);
				if (Parada(Movil.Destino))
				{
					Trabajos.Empujar(Trabajos.GoDest);
					return;
				}
			}

			Trabajos.Reemplazar(0xe);
		}

		/// <summary>0xe (vslot 0x4a4 = FUN_0040fb5d): si la zona no está lista, sube el índice 0x1a hasta (n + 6)² − 1 (DAT_004c9866) con a lo
		/// más 4 salidas (variable 7); en la primera celda erosionable que no es la suya cuenta la salida y empuja GoDest; agotado, borra la 7 y
		/// la cima pasa a 0xd.</summary>
		void ObraSubir()
		{
			var (x, y, n) = SitioObra();
			if (ZonaLista(x, y, n))
				return;
			var v = Trabajos.Leer(0x1a);
			var salidas = Trabajos.Leer(7);
			var tope = (short)((n + 6) * (n + 6) - 1);
			while ((short)v != tope && (ushort)salidas <= 3)
			{
				v = (v + 1) & 0xffff;
				Trabajos.Fijar(0x1a, v);
				Movil.Destino = CeldaEspiral(x, y, n, v);
				if (Parada(Movil.Destino))
				{
					Trabajos.Fijar(7, salidas + 1);
					Trabajos.Empujar(Trabajos.GoDest);
					return;
				}
			}

			Trabajos.Borrar(7);
			Trabajos.Reemplazar(0xd);
		}

		/// <summary>0xf (vslot 0x4a8 = FUN_0040fd1f): sin combustible (+0x30 &amp; 0x4000) aborta. Sigue la ruta (0x3dc): al llegar marca 0x100 en
		/// la celda de la espiral 0x1a; en la última (n² − 1, DAT_004c9842) saca el trabajo; si no, la siguiente es la meta salvo que sea
		/// territorio de un aliado (suena la voz 10 y aborta). Esperando cuenta en la variable 8 hasta 0x2ef y aborta (la cuenta no se reinicia); sin ruta
		/// aborta.</summary>
		void ObraRecorrer()
		{
			if (((int)Movil.Banderas & 0x4000) == 0)
			{
				var r = Movil.Seguir();
				if (r == Movil.Seguimiento.Llego)
				{
					var (x, y, n) = SitioObra();
					var v = Trabajos.Leer(0x1a);
					var c = CeldaEspiral(x, y, n, v);
					Movil.Mundo.PonerCelda(c & 0xff, c >> 8, Movil.Mundo.Celda(c & 0xff, c >> 8) | 0x100);
					if ((short)v == n * n - 1)
					{
						Trabajos.Sacar();
						return;
					}

					Trabajos.Fijar(0x1a, v + 1);
					var s = CeldaEspiral(x, y, n, (v + 1) & 0xffff);
					if (!TerritorioAliado(s & 0xff, s >> 8))
					{
						Movil.Destino = s;
						return;
					}

					Voz(10, Datos.Voces.Accion[Tipo]);   // 0x26c / 0x27c: territorio de un aliado
				}
				else if (r != Movil.Seguimiento.Fallo)
				{
					if (r != Movil.Seguimiento.Esperando)
						return;
					var atorado = Trabajos.Leer(8);
					if ((ushort)atorado < 0x2ef)
					{
						Trabajos.Fijar(8, atorado + 1);
						return;
					}
				}
			}

			Abortar();
		}

		/// <summary>vslot 0x1ac del bulldozer = FUN_0041068e: con obra (variable 0xb), por cada celda de la huella quita su bandera (FUN_00446654),
		/// devuelve 0x800 salvo a los tiles de costa (0x4c8380, sobre tile &amp; 0x1ff) y quita 0x100; abona el costo, avisa 0xe7 "Construction
		/// aborted" (interfaz) y vacía las variables (0x1f0); luego el TskAbort de siempre (FUN_0042f78d).</summary>
		void AbortarObra()
		{
			if (!Trabajos.TryLeer(0xb, out var tipo))
				return;
			var c = GroundObj.Intercambiar(Trabajos.Leer(1));
			int x = c & 0xff, y = c >> 8, n = Datos.Edificios.Huella[tipo];
			var m = Movil.Mundo;
			for (var j = 0; j < n; j++)
				for (var i = 0; i < n; i++)
				{
					Efectos.Efecto.Quitar(EfectosObra, TipoBandera, (short)((x + i) * 24 + 12), (short)((y + j) * 24 + 12), (byte)Dueno, m.Ancho * 24, m.Alto * 24);
					var w = m.Celda(x + i, y + j);
					if (!Logica.Construccion.Colocacion.EsCosta(w & 0x1ff))
						w |= 0x800;
					m.PonerCelda(x + i, y + j, w & 0xfeff);
				}

			AbonarFinanzas(Datos.Edificios.Costo[tipo]);
			AvisoObra(0xe7, Dueno, 0, Movil.Celda);   // FUN_00442f90(0xe7, dueño, 0, su celda): "Construction aborted"
			Trabajos.BorrarVariables();
			Rearmar(this);   // 0x198
		}

		/// <summary>0x10 (vslot 0x4ac = FUN_0040ffbb): por cada celda de la huella quita su bandera y 0x100; saca el trabajo, borra las
		/// variables 0xb, 1, 0x1a y 7 y crea el edificio (FUN_00409c73 con su dueño y dueño original); avisa "completo" (FUN_00442f90 con la
		/// tabla +0x20, vida 0, en su celda) y, con la huella en territorio de un no enemigo (0x2b4 = FUN_0040adc5), 0x36c (vida 0x14, en el
		/// centro del edificio y suena la voz 10). Fundición con mina (enlace 8 del edificio): la toma y
		/// empuja 0x11; aeródromo: variable 1 = el punto 0x330 (esquina + (2, 3), cruzado) y 0x18 = 4, agregadas al frente, y empuja 0x48;
		/// refinería: va a ella (FUN_0042dfd7).</summary>
		/// <summary>FUN_00442f90 (Partida.AvisarCerca) y la 0x2b4 del edificio (FUN_0040adc5); los da la partida.</summary>
		public System.Action<int, int, int, int> AvisoObra = (_, _, _, _) => { };
		/// <summary>Vslot 0x198 de un objeto (rearma su recuadro; el panel del local si es el enfocado): la da la partida.</summary>
		public System.Action<object> Rearmar = _ => { };
		public System.Func<Edificio, bool> HuellaAjena = _ => false;

		void ObraConstruir()
		{
			var tipo = Trabajos.Leer(0xb) & 0xffff;
			var (x, y, n) = SitioObra();
			var m = Movil.Mundo;
			for (var j = 0; j < n; j++)
				for (var i = 0; i < n; i++)
				{
					Efectos.Efecto.Quitar(EfectosObra, TipoBandera, (short)((x + i) * 24 + 12), (short)((y + j) * 24 + 12), (byte)Dueno, m.Ancho * 24, m.Alto * 24);
					m.PonerCelda(x + i, y + j, m.Celda(x + i, y + j) & 0xfeff);
				}

			Trabajos.Sacar();
			foreach (var v in new[] { 0xb, 1, 0x1a, 7 })
				Trabajos.Borrar(v);
			Rearmar(this);   // 0x198
			var e = CrearEdificio((byte)tipo, Dueno, DuenoOriginal, x, y);
			AvisoObra(Datos.Edificios.AvisoCompleto[tipo], Dueno, 0, Movil.Celda);   // FUN_00442f90(tabla +0x20, dueño, 0, su celda)
			if (HuellaAjena(e))   // 0x2b4 = FUN_0040adc5: aviso 0x36c (vida 0x14) en el centro y la voz 10
			{
				AvisoObra(0x36c, Dueno, 0x14, e.Centro(Movil.Mundo));
				Voz(10, Datos.Voces.Accion[Tipo]);
			}

			switch (tipo)
			{
				case 2:
					if (e.Trabajos.Enlace<object>(8) is { } mina)
					{
						Trabajos.Enlazar(8, mina);
						Trabajos.Empujar(0x11);
					}

					break;
				case 4:
					var (ax, ay) = m.Envolver(e.X + 2, e.Y + 3);   // 0x330 del aeródromo = FUN_0040d966
					Trabajos.Agregar(1, GroundObj.Intercambiar(ax | ay << 8));
					Trabajos.Agregar(0x18, 4);
					Trabajos.Empujar(0x48);
					break;
				case 5:
					IrARefineria(this, e);
					break;
			}
		}

		/// <summary>0x11 (vslot 0x4b0 = FUN_004101c1): sin mina (enlace 8) aborta (0x1ac). Desde la variable 0x1a (8 si falta) avanza por la
		/// espiral alrededor del centro de la mina (0xbc) fijando cada celda como meta; pasado 0x30 aborta; salta los tiles de tierra
		/// (0x4c8d58) y se queda en el primero del bulldozer (0x4c8c40): 0x1a = ese índice y GoDest.</summary>
		void ObraJuntoALaMina()
		{
			if (Trabajos.Enlace<Edificio>(8) is not { } mina)
			{
				Abortar();
				return;
			}

			var i = Trabajos.TryLeer(0x1a, out var v) ? v : 8;
			var (cx, cy) = (mina.Centro(Movil.Mundo) & 0xff, mina.Centro(Movil.Mundo) >> 8);
			while (true)
			{
				i = (i + 1) & 0xffff;
				if ((ushort)i > 0x30)
				{
					Abortar();
					return;
				}

				var (x, y) = Movil.Mundo.Envolver(cx + Espiral.Celdas[i].X, cy + Espiral.Celdas[i].Y);
				Movil.Destino = x | y << 8;
				if (Movil.Mundo.Pasable(1, x, y))
					continue;
				if (Movil.Mundo.Pasable(0, x, y))
					break;
			}

			Trabajos.Fijar(0x1a, i);
			Trabajos.Empujar(Trabajos.GoDest);
		}

		/// <summary>0x48 (vslot 0x4b4 = FUN_0040fea8): radio = variable 0x18, centro = variable 1 (cruzada). Con la zona nivelada
		/// (FUN_00432b90: ninguna celda construible 0x800 que no sea pasto 0x8f) aborta (0x1ac). Si no, desde el índice 0x1a busca hacia dentro
		/// (FUN_00432bd9) una celda erosionable 0x400 y, sin ella, prueba el índice siguiente hasta 0x3c0 (agotado, aborta). Hallada: es la
		/// meta; si no está en ella empuja GoDest, si está baja su propia celda (FUN_004329fc); con índice ≥ 1, 0x1a = índice − 1.</summary>
		void ObraNivelarZona()
		{
			var r = (short)Trabajos.Leer(0x18);
			var c = GroundObj.Intercambiar(Trabajos.Leer(1));
			int x = c & 0xff, y = c >> 8;
			var m = Movil.Mundo;
			if (!Logica.Construccion.Nivelacion.ZonaNivelada(x - r, y - r, x + r, y + r, (cx, cy) => m.Celda(cx, cy)))
			{
				int k = (short)Trabajos.Leer(0x1a);
				do
				{
					var hallado = k;
					if (Espiral.BuscarHaciaDentro(x, y, ref hallado, (cx, cy) => (m.Celda(cx, cy) & 0x400) != 0))
					{
						var (mx, my) = m.Envolver(x + Espiral.Celdas[hallado].X, y + Espiral.Celdas[hallado].Y);
						Movil.Destino = mx | my << 8;
						if (Movil.Destino != Movil.Celda)
							Trabajos.Empujar(Trabajos.GoDest);
						else
							BajarTerreno(Movil.Celda & 0xff, Movil.Celda >> 8);
						if ((short)hallado < 1)
							return;
						Trabajos.Fijar(0x1a, hallado - 1);
						return;
					}

					k++;
				} while ((short)k < 0x3c1);
			}

			Abortar();
		}

		/// <summary>FUN_0045c2b2(ruta del grupo, punto): el nodo de la ruta igual al punto y el siguiente; el tramo del buscador entre los dos
		/// con la locomoción 0 (FUN_0045aff1) remuestreado cada 3 pasos de Bresenham toroidal desde el punto (FUN_0045be68); en cada nodo, la
		/// primera celda de la espiral 0…8 que el bulldozer pasa (0x4c8c40) y la tierra no (0x4c8d58, tile sin envolver &amp; 0x1ff). Falso si
		/// el punto no está en la ruta, es el último, el tramo falla o ningún nodo la tiene.</summary>
		bool PuntoDeObraEnRuta(System.Collections.Generic.List<ushort> ruta, int punto, out int salida) => PuntoDeObraEnRuta(Movil.Mundo, ruta, punto, out salida);

		internal static bool PuntoDeObraEnRuta(Mundo m, System.Collections.Generic.List<ushort> ruta, int punto, out int salida)
		{
			salida = punto;
			var k = ruta.IndexOf((ushort)punto);
			if (k < 0 || k + 1 >= ruta.Count)
				return false;
			var (ok, puntos) = m.Buscador(0).Tramo(punto, ruta[k + 1]);
			if (!ok)
				return false;
			foreach (var n in Remuestrear(m, punto, puntos, 3))
				for (var s = 0; s < 9; s++)
				{
					var (x, y) = m.Envolver((n & 0xff) + Espiral.Celdas[s].X, (n >> 8) + Espiral.Celdas[s].Y);
					var tile = m.TileCrudo(x, y);   // FUN_00430d47 sobre la celda envuelta (FUN_0043111c / FUN_00431140)
					if (m.PasableTile(0, tile) && !m.PasableTile(1, tile))
					{
						salida = x | y << 8;
						return true;
					}
				}

			return false;
		}

		// FUN_0045be68(inicio, puntos, paso): lista nueva desde el inicio; recorre cada punto con Bresenham desde el anterior (diferencias
		// toroidales FUN_004311b7 / FUN_004311e9, celdas envueltas FUN_0045b63e) y agrega una celda cada `paso` pasos (la cuenta sigue entre
		// tramos); al final, el último punto si no quedó ya
		internal static System.Collections.Generic.List<int> Remuestrear(Mundo m, int inicio, System.Collections.Generic.List<int> puntos, int paso)
		{
			var salida = new System.Collections.Generic.List<int> { inicio };
			int actual = inicio, cuenta = 0, ultimo = inicio;
			int Delta(int a, int b, int tam)
			{
				var d = (short)(b - a);
				return d > tam / 2 ? d - tam : d < -(tam / 2) ? d + tam : d;
			}

			foreach (var p in puntos)
			{
				ultimo = p;
				int x = actual & 0xff, y = actual >> 8;
				var dx = Delta(x, p & 0xff, m.Ancho);
				var dy = Delta(y, p >> 8, m.Alto);
				if (dx == 0 && dy == 0)
					continue;
				int sx = dx < 1 ? -1 : 1, sy = dy < 1 ? -1 : 1;
				dx = System.Math.Abs(dx);
				dy = System.Math.Abs(dy);
				bool mayorX = (short)dy < (short)dx;
				int largo = mayorX ? dx : dy, corto = mayorX ? dy : dx, e = -largo;
				for (var i = 0; i < largo; i++)
				{
					e += 2 * corto;
					if (mayorX) x += sx; else y += sy;
					if ((short)e >= 0)
					{
						e -= 2 * largo;
						if (mayorX) y += sy; else x += sx;
					}

					if (x < 0) x += m.Ancho; else if (x >= m.Ancho) x -= m.Ancho;
					if (y < 0) y += m.Alto; else if (y >= m.Alto) y -= m.Alto;
					if (++cuenta >= paso)
					{
						salida.Add(x | y << 8);
						cuenta = 0;
					}
				}

				actual = p;
			}

			if (salida[^1] != ultimo)
				salida.Add(ultimo);
			return salida;
		}

		/// <summary>Trabajo 0x37 del bulldozer (FUN_0042f855 → vslot 0x418 = FUN_004102c8, ASALTO): +0x33 |= 2; con reparación pendiente
		/// (0x344) vuelve a la base (0x490). Sin grupo (enlace 0x12) en asalto (+0x33 &amp; 0x10) aborta. Si sigue al grupo (0x468), nada más.
		/// Con campamento objetivo (variable 0x15 del grupo) y su HQ tomable, la toma (0x300 = FUN_0042e499, más abajo). Si no,
		/// cuenta la variable 8 (0 si falta) y, en 0: candidatas del plan del campamento en su zona, a &lt; 16 y sin fuerza enemiga a 7; sin
		/// ninguna, 8 = 0x7d; si no, la más cercana a &lt; 8 (estricto, en orden) se construye (0x498) con +0x1d = el campamento.</summary>
		void ObraAsalto()
		{
			Movil.Banderas |= Movil.Estado.Ocioso;
			if (NecesitaReparar())
			{
				VolverABase();
				return;
			}

			if (Trabajos.Enlace<object>(0x12) is not Edificio g || (g.Banderas33 & 0x10) == 0)
			{
				Abortar();
				return;
			}

			if (SeguirGrupoBulldozer(g))
				return;
			var hayObjetivo = g.Trabajos.TryLeer(0x15, out var c);
			if (hayObjetivo && HQAsaltable(c & 0xffff) is { } hq)
			{
				TomarHQ(hq);
				return;
			}

			var v8 = Trabajos.Leer(8);
			if ((short)v8 != 0)
			{
				Trabajos.Fijar(8, v8 - 1);
				return;
			}

			if (!hayObjetivo)
				return;
			var celda = Movil.Celda;
			var lista = PlanCandidatas(c & 0xffff).FindAll(e =>
			{
				var p = e.X | e.Y << 8;
				return MismaZona(celda, p) && (byte)Movil.Mundo.Distancia(celda & 0xff, celda >> 8, e.X, e.Y) < 0x10 && FuerzaEnemiga(p, 7) == 0;
			});
			if (lista.Count == 0)
			{
				Trabajos.Fijar(8, 0x7d);
				return;
			}

			var tope = 8;
			(int Tipo, int X, int Y)? mejor = null;
			foreach (var e in lista)
				if ((byte)Movil.Mundo.Distancia(celda & 0xff, celda >> 8, e.X, e.Y) is var d && d < tope)
				{
					tope = d;
					mejor = e;
				}

			if (mejor is { } m)
			{
				DuenoOriginal = (byte)c;
				OrdenObra(m.Tipo, m.X, m.Y);
			}
		}

		/// <summary>vslot 0x300 = FUN_0042e499(HQ): aborta (0x1ac, que en el bulldozer siempre devuelve 1) y FUN_0042e42b: meta = la entrada
		/// del HQ (0xb4), enlace 4 = el HQ y empuja 0x3d GoOut, 0x3e Capture, 0x3c GoIn, 0x3f InitCapt y GoDest; la voz (0x280(1)) es sonido.</summary>
		public void TomarHQ(Edificio hq)
		{
			if (hq == null)
				return;
			Abortar();
			Movil.Destino = hq.Entrada(Movil.Mundo);
			Trabajos.Enlazar(4, hq);
			foreach (var t in new[] { 0x3d, 0x3e, 0x3c, 0x3f, Trabajos.GoDest })
				Trabajos.Empujar(t);
		}

		/// <summary>Los trabajos de la toma (FUN_0042f855): 0x3f InitCapt = FUN_0042e32c, 0x3c GoIn = 0x474 (FUN_0042e2f2), 0x3e Capture =
		/// FUN_0042e3b6, 0x3d GoOut = 0x478 (FUN_0042e269).</summary>
		bool TrabajoToma(int t)
		{
			var hq = Trabajos.Enlace<Edificio>(4);
			var m = Movil.Mundo;
			int x = Movil.Celda & 0xff, y = Movil.Celda >> 8;
			switch (t)
			{
				case 0x3f:   // con el HQ en guerra (FUN_00411a22): meta = celda − (1, 1), 0x3a8, vacía esa celda de la rejilla y saca; si no, aborta
					if (hq != null && EnGuerraCon(hq.Dueno))
					{
						var (mx, my) = m.Envolver(x - 1, y - 1);
						Movil.ApuntarMeta(mx | my << 8);
						VaciarCelda(Movil.Meta);
						Trabajos.Sacar();
					}
					else
						Abortar();
					return true;
				case 0x3c:   // sin HQ muere; con él, al dejar de moverse (+0x32 & 0x11 = 0) saca
					if (hq == null)
						MorirObra(this);
					else if (((int)Movil.Banderas & 0x110000) == 0)
						Trabajos.Sacar();
					return true;
				case 0x3e:   // sin HQ muere; con él: +0x1d = el del HQ, el HQ cambia de dueño (0x2c0), meta = celda + (1, 1), 0x3a8 y saca
					if (hq == null)
					{
						MorirObra(this);
						return true;
					}

					DuenoOriginal = hq.DuenoOriginal;
					CapturarHQ(hq, this);
					var (px, py) = m.Envolver(x + 1, y + 1);
					Movil.ApuntarMeta(px | py << 8);
					Trabajos.Sacar();
					return true;
				case 0x3d:   // sin HQ muere; con él, si está en su entrada (0xb4): la celda − (1, 1) es del HQ y saca
					if (hq == null)
					{
						MorirObra(this);
						return true;
					}

					if (Movil.Celda == hq.Entrada(m))
					{
						var (ox, oy) = m.Envolver(x - 1, y - 1);
						PonerEnCelda(ox | oy << 8, hq);
						Trabajos.Sacar();
					}

					return true;
			}

			return false;
		}

		/// <summary>FUN_00411a22 con el dueño dado, la rejilla de ocupación (FUN_00455e85) — de la partida.</summary>
		public System.Func<int, bool> EnGuerraCon = _ => false;
		public System.Action<int> VaciarCelda = _ => { };
		public System.Action<int, Edificio> PonerEnCelda = (_, _) => { };

		/// <summary>Trabajo 0x36 de las clases GroundObj (FUN_0042f855 → 0x450 = FUN_0042f375, en grupo): +0x30 &amp;= ~0x1000 | 0x2000000; si va a
		/// servicio (0x454), 0x260 (FUN_00418b3a: el grupo suelta su enlace 0x11 si es él; +0x31 &amp;= ~0x20). Sin grupo (enlace 0x12) con +0x30
		/// &amp; 0x1000 aborta. Búsqueda 0x48c por clase (Busqueda48c); si sigue al grupo (0x468 por clase, Seguir468), nada más; si no, en la zona
		/// del punto 5 del grupo y con el grupo en asalto (+0x33 &amp; 0x10) la cima pasa a 0x37 y +0x33 |= 4; si no, +0x30 |= 0x1000 y, con la
		/// variable 0x1c, gira hacia ese rumbo (0x388 = FUN_0041acb0).</summary>
		void ObraEnGrupo()
		{
			Movil.Banderas = (Movil.Banderas & ~(Movil.Estado)0x1000) | Movil.Estado.Ocioso;
			if (IrAServicio())
			{
				DejarCabezaDeGrupo();
				return;
			}

			if (Trabajos.Enlace<object>(0x12) is not Edificio g || (g.Banderas & 0x1000) == 0)
			{
				Abortar();
				return;
			}

			if (Busqueda48c() || Seguir468(g))
				return;
			if (MismaZona(Movil.Celda, g.Puntos[5]) && (g.Banderas33 & 0x10) != 0)
			{
				Trabajos.Reemplazar(0x37);
				Movil.Banderas |= (Movil.Estado)0x4000000;
				return;
			}

			Movil.Banderas |= (Movil.Estado)0x1000;
			if (Trabajos.TryLeer(0x1c, out var rumbo))
				PasoGiro388((byte)rumbo);
		}

		// 0x260 = FUN_00418b3a (al ir a servicio desde el grupo): el grupo suelta su enlace 0x11 si es ella; +0x31 &= ~0x20
		void DejarCabezaDeGrupo()
		{
			if (Trabajos.Enlace<Edificio>(0x12) is { } gs && gs.Trabajos.Enlace<object>(0x11) is { } e11 && (e11 == this || e11 == Movil))
				gs.Trabajos.Desenlazar(0x11);
			Movil.Banderas &= ~(Movil.Estado)0x2000;
		}

		/// <summary>Trabajo 0x37 de las clases GroundObj salvo el bulldozer (0x418 = FUN_0042effa, asalto en grupo): +0x33 |= 2; a servicio (0x454) →
		/// 0x260. Sin grupo (enlace 0x12) asaltando (+0x33 &amp; 0x10) aborta. Grupo naval (0x2c falso: categoría 3 o 6) en 0x20000000 sin 0x800000
		/// y a más de 5 de su punto 3: avanza al destino (0x458) y, si avanza, nada más. Radio 5 (7 con el grupo en +0x33 &amp; 4): con blanco
		/// (0x484; a radio 5, armado 0x8c) lo defiende (0x488, radio + 1); si no, con radio 5 avanza (0x458); si no avanza o radio 7: con la
		/// variable 0x1c gira (0x388); sin ella, el blanco del grupo (enlace 3) a menos de 10 de su centro (0xbc) se ataca (0x2f4: enlace 3 y
		/// trabajo 8).</summary>
		void AsaltoEnGrupo()
		{
			Movil.Banderas |= Movil.Estado.Ocioso;
			if (IrAServicio())
			{
				DejarCabezaDeGrupo();
				return;
			}

			if (Trabajos.Enlace<object>(0x12) is not Edificio g || (g.Banderas33 & 0x10) == 0)
			{
				Abortar();
				return;
			}

			var radio = 5;
			if ((g.Encargo & 0xff) is 3 or 6 && (g.Banderas & 0x20000000) != 0 && (g.Banderas & 0x800000) == 0
				&& DistanciaCeldas(Movil.Celda, g.Puntos[3]) > 5 && AvanzarAlDestino())
				return;
			if ((g.Banderas33 & 4) != 0)
				radio = 7;
			var blanco = Buscar(radio);
			if (blanco != null && (radio == 7 || ArmadoDe(blanco)))
			{
				OrdenDefender(blanco, radio + 1);
				return;
			}

			if (radio < 7 && AvanzarAlDestino())
				return;
			if (Trabajos.TryLeer(0x1c, out var rumbo))
				PasoGiro388((byte)rumbo);
			else if (g.Trabajos.Enlace<object>(3) is { } c && DistanciaCeldas(Movil.Celda, CentroDe(c)) < 10)
			{
				Trabajos.Enlazar(3, c);
				Trabajos.Empujar(8);
			}
		}
	}
}
