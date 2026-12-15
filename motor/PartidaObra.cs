using OpenArsenal.Motor.Unidades;
using Espiral = OpenArsenal.Logica.Terreno.Espiral;

namespace OpenArsenal.Motor
{
	// EDIFICIOS CREADOS EN LA PARTIDA (la obra del bulldozer): FUN_00409c73 = fábrica FUN_00409a22 + 0xc8 (id) + 0x280 (alta) + 0x284
	// (activar, FUN_0040a55c) y la lista DAT_004c83a0 (FUN_0045c8a3: entra al frente).
	public sealed partial class Partida
	{
		readonly byte[] nacion = new byte[8];

		/// <summary>FUN_00425ef7(lista, dueño, campamento, presupuesto): las entradas del plan de construcción del campamento (lista 0x4c83cc,
		/// en su orden) con costo (tabla +6) ≤ presupuesto, su investigación (0x4b7ce0, 255 = ninguna) hecha por el dueño y, en búnker y
		/// rotonda, la de su defensa (tabla de unidades +0x2d de la unidad de la entrada); que caben (0x2c4 del prototipo, <see cref="Cabe(int, int, int)"/>)
		/// y no pisan territorio hostil (FUN_00425e78). Cada una: (tipo, x, y).</summary>
		internal System.Collections.Generic.List<(int Tipo, int X, int Y)> PlanCandidatas(int dueno, int campamento, int presupuesto)
		{
			var lista = new System.Collections.Generic.List<(int, int, int)>();
			if (campamento > 7 || planes[campamento] == null)
				return lista;
			var inv = (IPartidaFabrica)this;
			foreach (var (tipo, unidad, pos) in planes[campamento])
			{
				if (tipo > 12 || Datos.Edificios.Costo[tipo] > presupuesto)
					continue;
				if (Datos.Edificios.Tech[tipo] != 0xff && !inv.Investigado(dueno, Datos.Edificios.Tech[tipo]))
					continue;
				if (tipo is 6 or 8 && !inv.Investigado(dueno, Datos.Unidades.Tech[unidad]))
					continue;
				int x = pos & 0xff, y = pos >> 8;
				if (Cabe(tipo, x, y) && !Hostil(dueno, x, y, Datos.Edificios.Huella[tipo]))
					lista.Add((tipo, x, y));
			}

			return lista;
		}

		// 0x2c4 del prototipo del tipo (0x4b7d04 + tipo·0x40) con la esquina envuelta: tierra FUN_0040a5b5 = toda la huella con 0x800; astillero
		// y refinería FUN_0040ca08 = variante FUN_0040c87f, el lado del agua con tiles de costa (0x4c8380) y el resto con 0x800 (otra
		// variante, no); plataforma FUN_0040a625 = toda la huella tile 0x1f; mina FUN_0040a691 = toda la huella en el conjunto 0x4c8e28
		// ({0xcf, 0xb0…0xbf}, FUN_0041b3d6); tiles con & 0x1ff
		bool Cabe(int tipo, int x, int y) => CabeEn(Mundo, tipo, x, y);

		/// <summary>FUN_0040c87f: la variante costera (lado del agua) de un astillero o refinería con la esquina en (x, y).</summary>
		public static int VarianteEn(Mundo mundo, int x, int y, int n) => Logica.Construccion.Colocacion.Variante(new MapaColocacion(mundo), x, y, n);

		public static bool CabeEn(Mundo mundo, int tipo, int x, int y)
		{
			(x, y) = mundo.Envolver(x, y);
			int n = Datos.Edificios.Huella[tipo];
			if (tipo == 12)
			{
				for (var j = 0; j < n; j++)
					for (var i = 0; i < n; i++)
						if (!TileDeMina(mundo.Celda(x + i, y + j) & 0x1ff))
							return false;
				return true;
			}

			var variante = tipo is 3 or 5 ? Logica.Construccion.Colocacion.Variante(new MapaColocacion(mundo), x, y, n) : -1;
			if (tipo is 3 or 5 && variante > 3)
				return false;
			for (var j = 0; j < n; j++)
				for (var i = 0; i < n; i++)
				{
					var c = mundo.Celda(x + i, y + j);
					if (tipo == 11)
					{
						if ((c & 0x1ff) != 0x1f)
							return false;
						continue;
					}

					var agua = variante switch { 0 => j == 0, 1 => i == 0, 2 => j == n - 1, 3 => i == n - 1, _ => false };
					if (agua ? !Logica.Construccion.Colocacion.EsCosta(c & 0xff) : (c & 0x800) == 0)
						return false;
				}

			return true;
		}

		// FUN_00425e78: alguna celda de la huella es territorio (DAT_004ca1c8 & 0xff) de otro dueño < 8 con el bit 7 de la matriz [dueño][otro]
		bool Hostil(int dueno, int x, int y, int n)
		{
			for (var j = 0; j < n; j++)
				for (var i = 0; i < n; i++)
				{
					var t = Territorio.Capa(x + i, y + j) & 0xff;
					if (t != dueno && t < 8 && dueno < 8 && RespetaTerritorio(dueno, t))   // FUN_00411a73
						return true;
				}

			return false;
		}

		/// <summary>vslot 0x13c = FUN_00454b5f(celda, r): en la espiral 0…(2r + 1)² − 1 alrededor de la celda (DAT_004c9848 + 12·r), la suma de
		/// la fuerza (0x10c) de las UNIDADES enemigas de <paramref name="u"/> (0xe0). Fuerza FUN_00419890 = fuego·vida/vida máx (+¼ mejorada,
		/// +0x31 &amp; 0x80) × (1 + (nivel def + nivel of)/10); los transportes 25/26/28 (FUN_00466542, su carga) y las unidades sin cuerpo en el
		/// Motor son frontera.</summary>
		internal int FuerzaEnemiga(Unidad u, int celda, int r) => FuerzaEnemiga(u.Dueno, celda, r);

		internal int FuerzaEnemiga(int dueno, int celda, int r)
		{
			short suma = 0;
			var total = (2 * r + 1) * (2 * r + 1);
			for (var s = 0; s < total; s++)
			{
				var (x, y) = Mundo.Envolver((celda & 0xff) + Espiral.Celdas[s].X, (celda >> 8) + Espiral.Celdas[s].Y);
				if (Ocupacion.En(x | y << 8) is not IOcupante o || !o.EsUnidad || !EnGuerra(dueno, o.Dueno))
					continue;
				suma += (short)Fuerza(o);
			}

			return suma;
		}

		/// <summary>La toma del HQ del asalto (FUN_004102c8): en (x − 1, y − 1) de la celda de HQ del campamento (0x4c83d4) hay un edificio
		/// tipo 10 a &lt; 20 de la unidad, enemigo (0xe0), en su zona y sin fuerza enemiga a 8 de su entrada (0xb4).</summary>
		internal Edificio HQAsaltable(Unidad u, int campamento)
		{
			if (campamento > 7)
				return null;
			var hq = ciudadPos[campamento];
			var (x, y) = Mundo.Envolver((hq & 0xff) - 1, (hq >> 8) - 1);
			if (Ocupacion.En(x | y << 8) is not Quieto { EsUnidad: false } q || q.Tipo != 10 || !EdificiosPorId.TryGetValue(q.Id, out var e))
				return null;
			var c = u.Movil.Celda;
			return (byte)Mundo.Distancia(c & 0xff, c >> 8, hq & 0xff, hq >> 8) < 0x14 && EnGuerra(u.Dueno, q.Dueno)
				&& Mundo.Zonas.Misma(c & 0xff, c >> 8, e.X, e.Y) && FuerzaEnemiga(u, e.Entrada(Mundo), 8) == 0 ? e : null;
		}

		/// <summary>FUN_00409c73(tipo, dueño, dueño original, x, y).</summary>
		public Edificio CrearEdificio(int tipo, int dueno, int duenoOriginal, int x, int y)
		{
			if (tipo == 13)   // el editor y el generador los crean por aquí: su alta 0x280 (FUN_0042323d) registra el campamento del dueño
				return CrearCampamento(dueno, x, y);
			if (tipo == 14)
				return CrearGrupo(dueno, duenoOriginal, x, y);
			int n = Datos.Edificios.Huella[tipo];
			// 0x280: astillero y refinería (FUN_0040c5a0) calculan la variante (FUN_0040c87f) con la esquina sin envolver; HQ (FUN_00461448) toma
			// la nación del dueño (registro +3); todos (FUN_00409d6e) envuelven la esquina, +0x31 |= 1, dueños, vida máxima y sprite (0x278)
			var variante = tipo is 3 or 5 ? Logica.Construccion.Colocacion.Variante(new MapaColocacion(Mundo), x, y, n) : tipo == 10 ? nacion[dueno & 7] : 0;
			var (ex, ey) = Mundo.Envolver(x, y);
			var id = SiguienteId++;   // 0xc8 = FUN_0045471e
			var (px, py) = PxEdificio(tipo, variante, ex, ey);   // 0x26c, primero de la activación
			var q = new Quieto { Id = id, EsUnidad = false, Dueno = dueno, BanderasObjeto = 0x100, Tipo = tipo, Px = px, Py = py };
			var ed = new Edificio(tipo, ex, ey)
			{
				Id = id, Dueno = dueno, DuenoOriginal = duenoOriginal, Variante = variante, Vida = Datos.Edificios.VidaMax[tipo], Objeto = q,
				Cantidad = tipo == 0 ? 2 : 1,   // FUN_00409cc9: +0x49 = 1; casa (FUN_004611b3) 2 y variable 0x14 = 10
			};
			if (tipo == 0)
				ed.Trabajos.Fijar(0x14, 10);
			if (tipo == 10)
				ciudadPos[duenoOriginal & 7] = ed.Entrada(Mundo);   // FUN_00461448: 0x4c83d4 + dueño original·0x20 = su entrada (0xb4)
			Objetos[id] = q;
			EdificiosPorId[id] = ed;
			if (tipo == 0)
			{
				Casas.Add(new Casa(id, q, new Logica.Economia.Productor(0, 10, 2, esperaInicial: 10, esCasa: true)));
				casasPorId = null;
			}

			Activar284(ed);
			Edificios.Insert(0, ed);   // FUN_0045c8a3 con el cursor en el primero: entra al frente
			return ed;
		}

		/// <summary>0x284 = FUN_0040a55c sobre un edificio con su objeto (<see cref="Edificio.Objeto"/>): partes, huella, regalo, territorio, máscara,
		/// marca de huella y niebla del jugador local.</summary>
		void Activar284(Edificio ed)
		{
			int n = ed.Huella, ex = ed.X, ey = ed.Y, dueno = ed.Dueno;
			// 0x284 = FUN_0040a55c
			ed.CrearPartes();          // 0x298
			OcuparHuella(ed);          // 0x288 = FUN_0040a423
			Regalo(ed);                // 0x29c
			ReinundarTerritorio(ed);   // 0x2a4 = FUN_0040aae1
			var mascara = Datos.Edificios.Mascara(ed.Tipo, ed.Variante);   // 0x264(1) = FUN_0040a0d5: 0x100 en las celdas de la máscara
			for (var j = 0; j < n; j++)
				for (var i = 0; i < n; i++)
					if (mascara[j * n + i] != 0)
						Mundo.PonerCelda(ex + i, ey + j, Mundo.Celda(ex + i, ey + j) | 0x100);
			MarcarHuella(ed, false);   // 0x268(0) = FUN_0040a181
			// 0x190(1) = FUN_0041b0c3: aliado (FUN_004119d2, bit 0) del jugador local (DAT_004c835c), explora alrededor de su centro (0xbc)
			if (dueno < 8 && JugadorLocalEfectivo is >= 0 and < 8 && (diplomacia[dueno * 8 + JugadorLocalEfectivo] & 1) != 0)
			{
				var c = ed.Centro(Mundo);
				Explorar(c & 0xff, c >> 8, 6);
			}
		}

		/// <summary>El generador (FUN_00439150, FUN_00438fda…) activa un edificio de la fábrica con su esquina ya puesta: crea su objeto (0x26c), corre la 0x284
		/// y SOLO después le da el id (0xc8 = FUN_0045471e, DAT_004c281c): la unidad de regalo de la activación recibe el id anterior. No lo agrega a la
		/// lista global (lo hace el planificador, tras el cursor).</summary>
		public void ActivarEdificio(Edificio ed) => ActivarEdificio(ed, false);

		/// <summary><see cref="ActivarEdificio(Edificio)"/> con el orden de FUN_00438fda (el cierre del generador): primero el id (0xc8) y luego la 0x284, como en
		/// <see cref="CrearEdificio"/> (la unidad de regalo recibe el id siguiente).</summary>
		/// <summary>El edificio de cada objeto que ocupa celdas, aunque ya no esté en <see cref="Edificios"/> (el exe conserva el puntero en su rejilla de ocupación: un edificio retirado de
		/// la lista sin desocupar sus celdas sigue siendo la fuente que encuentra FUN_0040aa46).</summary>
		readonly System.Collections.Generic.Dictionary<Quieto, Edificio> edificioDeObjeto = new();

		public void ActivarEdificio(Edificio ed, bool idPrimero, bool sinId = false)
		{
			var (px, py) = PxEdificio(ed.Tipo, ed.Variante, ed.X, ed.Y);
			var q = new Quieto { Id = 0, EsUnidad = false, Dueno = ed.Dueno, BanderasObjeto = (int)(ed.Banderas | 0x100), Tipo = ed.Tipo, Px = px, Py = py };
			ed.Objeto = q;
			edificioDeObjeto[q] = ed;
			if (ed.Vida == 0)
				ed.Vida = Datos.Edificios.VidaMax[ed.Tipo];
			void DarId()
			{
				var id = SiguienteId++;
				q.Id = ed.Id = id;
				Objetos[id] = q;
				EdificiosPorId[id] = ed;
				if (ed.Tipo == 0)
				{
					Casas.Add(new Casa(id, q, new Logica.Economia.Productor(0, 10, 2, esperaInicial: 10, esCasa: true)));
					casasPorId = null;
				}
			}

			if (idPrimero)
				DarId();
			else
				EdificiosPorId[0] = ed;   // aún sin id (0xc8 va después): la re-inundación del territorio busca al propio edificio por su objeto
			Activar284(ed);
			if (!idPrimero)
			{
				EdificiosPorId.Remove(0);
				if (!sinId)
					DarId();
			}
		}

		// 0x26c: FUN_00409cec (esquina·24 + huella·12 − 12) en casi todos; astillero y aeródromo FUN_0040d868 ((esquina + 2)·24); refinería
		// FUN_0040c5d8 por variante; búnker FUN_00416495 (centro de la celda + (1, −2)); rotonda FUN_0041672b (0x270 = FUN_00409dcd − (11, 9));
		// plataforma FUN_0040ddef ((esquina + 1)·24); todo envuelto (FUN_0047ae16 / FUN_0047ae37)
		(int, int) PxEdificio(int tipo, int variante, int x, int y)
		{
			int n = Datos.Edificios.Huella[tipo], w = Mundo.Ancho * 24, h = Mundo.Alto * 24;
			short Wx(int v) => Efectos.Efecto.Envolver((short)v, w);
			short Wy(int v) => Efectos.Efecto.Envolver((short)v, h);
			switch (tipo)
			{
				case 3 or 4: return (Wx((x + 2) * 24), Wy((y + 2) * 24));
				case 5:
					return variante switch
					{
						0 => (Wx(x * 24 + 0x24), Wy(y * 24 + 0x18)),
						1 => (Wx(x * 24 + 0x18), Wy(y * 24 + 0x24)),
						2 => (Wx(x * 24 + 0x24), Wy(y * 24 + 0x30)),
						3 => (Wx(x * 24 + 0x30), Wy(y * 24 + 0x24)),
						_ => (0, 0),
					};
				case 6: return (Wx(x * 24 + 12 + 1), Wy(y * 24 + 12 - 2));
				case 8: return (Wx(Wx(n * 12 + x * 24) - 0xb), Wy(Wy(n * 12 + y * 24) - 9));
				case 11: return (Wx((x + 1) * 24), Wy((y + 1) * 24));
				default: return (Wx((n + x * 2) * 12 - 12), Wy((n + y * 2) * 12 - 12));
			}
		}

		// 0x288 = FUN_0040a423: en cada celda de la máscara, quien la ocupa se reubica (0x3a4); si está reservada, la unidad de la espiral
		// 1…8 alrededor que tiene ahí su siguiente celda (+0x5c) y es de tierra (0x2c); luego la celda es del edificio
		void OcuparHuella(Edificio ed)
		{
			int n = ed.Huella;
			var mascara = Datos.Edificios.Mascara(ed.Tipo, ed.Variante);
			for (var j = 0; j < n; j++)
				for (var i = 0; i < n; i++)
				{
					if (mascara[j * n + i] == 0)
						continue;
					var (cx, cy) = Mundo.Envolver(ed.X + i, ed.Y + j);
					var c = cx | cy << 8;
					if (Ocupacion.EsReserva(c))
					{
						for (var s = 1; s < 9; s++)
						{
							var (ox, oy) = Mundo.Envolver(cx + Espiral.Celdas[s].X, cy + Espiral.Celdas[s].Y);
							var o = Ocupacion.En(ox | oy << 8);
							if (o is Movil m && Unidad.DeTierra(m.Tipo) && m.Siguiente == c)
							{
								m.Reubicar();
								break;
							}

							if (o is Quieto { EsUnidad: true } qr && Unidad.DeTierra(qr.Tipo) && qr.Base5c == c)
							{
								ReubicarQuieto(qr);
								break;
							}
						}
					}
					else if (Ocupacion.En(c) is Movil m)
						m.Reubicar();
					else if (Ocupacion.En(c) is Quieto q)
						ReubicarQuieto(q);
					else if (Ocupacion.En(c) is { } otro && otro is not Avion)
						FronteraCombate++;
					Ocupacion.Poner(c, ed.Objeto);
				}
		}

		// 0x29c por tipo (sin el modo editor, DAT_004d6678 & 8): la UNIDAD DE REGALO (FUN_0041ae77: la primera celda de la espiral 0…8
		// alrededor del punto transitable para su tipo y vacía, creada con FUN_0041adfe y ese rumbo); fábrica FUN_0040c26c (2 en +3,+3);
		// fundición FUN_0040c46d (mina: FUN_0040e645(0, 12, entrada, 0x28, 0xff) → enlace 8; 1 en +2,+2); astillero FUN_0040d23f (0x19 por
		// variante); aeródromo FUN_0040d8c7 (0x1d en +3,+2); refinería FUN_0040c7ce (plataforma: FUN_0040e645(0x13, 11, agua, 0x28, 0xff) →
		// enlace 8; 0x13 por variante); rotonda FUN_004167a2 (la 0x338 = FUN_00416768 con un rumbo al azar de 16: su parte giratoria 0x7f); mina FUN_0040e079
		// (tile 0x93 en su huella); el resto nada
		void Regalo(Edificio e)
		{
			int x = e.X, y = e.Y;
			switch (e.Tipo)
			{
				case 1: RegaloEn(e, 2, x + 3, y + 3, 10); break;
				case 2:
					if (BuscarEdificio(0, 12, e.Entrada(Mundo), 0x28, 0xff) is { } mina)
						e.Trabajos.Enlazar(8, mina);
					RegaloEn(e, 1, x + 2, y + 2, 10);
					break;
				case 3:
					switch (e.Variante)
					{
						case 0: RegaloEn(e, 0x19, x + 1, y - 1, 0); break;
						case 1: RegaloEn(e, 0x19, x - 1, y + 1, 0xc); break;
						case 2: RegaloEn(e, 0x19, x + 2, y + 4, 8); break;
						case 3: RegaloEn(e, 0x19, x + 4, y + 2, 4); break;
					}

					break;
				case 4: RegaloEn(e, 0x1d, x + 3, y + 2, 10); break;
				case 5:
					if (BuscarEdificio(0x13, 11, e.PuntoAgua(Mundo), 0x28, 0xff) is { } plataforma)
						e.Trabajos.Enlazar(8, plataforma);
					switch (e.Variante)
					{
						case 0: RegaloEn(e, 0x13, x + 1, y - 1, 0); break;
						case 1: RegaloEn(e, 0x13, x - 1, y + 1, 0xc); break;
						case 2: RegaloEn(e, 0x13, x + 1, y + 3, 8); break;
						case 3: RegaloEn(e, 0x13, x + 3, y + 1, 4); break;
					}

					break;
				case 8: ParteRotonda(e, Logica.Edificios.ArmaMontada.RumboAlActivar(Azar)); break;   // FUN_004167a2 → 0x338
				case 12:
					for (var j = 0; j < Datos.Edificios.Huella[12]; j++)
						for (var i = 0; i < Datos.Edificios.Huella[12]; i++)
							Mundo.PonerCelda(x + i, y + j, (Mundo.Celda(x + i, y + j) & 0xff00) | 0x93);   // FUN_00430dd9
					break;
			}
		}

		// FUN_0041ae77
		void RegaloEn(Edificio e, int tipo, int x, int y, int rumbo)
		{
			for (var s = 0; s < 9; s++)
			{
				var (cx, cy) = Mundo.Envolver(Espiral.Celdas[s].X + x, Espiral.Celdas[s].Y + y);
				if (Mundo.Pasable(tipo, cx, cy) && Ocupacion.Libre(cx | cy << 8))
				{
					((IPartidaFabrica)this).CrearUnidad(tipo, e.Dueno, e.DuenoOriginal, cx | cy << 8, rumbo);
					return;
				}
			}
		}

		/// <summary>vslot 0x2c0 del HQ = FUN_00461d69(captor): solo si el dueño y el captor NO son aliados (FUN_004119d2). Avisos (FUN_00442f75, vida
		/// 0, en la esquina) 0xed al captor y 0xec al dueño; la puntuación (FUN_004628d2, FUN_00462d3d) no se modela. Sin el modo editor y con el captor distinto del dueño
		/// ORIGINAL (+0x1d): si lo investigado del captor no contiene lo del dueño (FUN_00454474), lo une (FUN_0045455e), registro 0x4c8504 del
		/// captor &amp;= ~0x10 y aviso 0xee al captor (retardo 1). Luego 0x338 = FUN_00461e88 (+0x33 &amp;= ~0x10, encargo 0xff, 0x1ac del edificio) y FUN_0040aa97:
		/// quita sus partes (0x22c = FUN_00455c8d), 0x2a0 (nada en el HQ), dueño = captor, partes (0x298), 0x29c (nada), reclama la huella (0x2ac(0) =
		/// FUN_0040a712) y re-inunda el territorio (0x2a4).</summary>
		internal void CambiarDuenoHQ(Edificio hq, int captor)
		{
			if (hq.Dueno < 8 && captor < 8 && (diplomacia[hq.Dueno * 8 + captor] & 1) != 0)
				return;
			var esquina = hq.X | hq.Y << 8;
			Avisar(0xed, captor, 0, esquina, 0);     // FUN_00442f75 al captor
			Avisar(0xec, hq.Dueno, 0, esquina, 0);   // y al dueño que lo pierde
			int px = hq.Objeto?.Px ?? 0, py = hq.Objeto?.Py ?? 0;
			Puntuar(captor, 10, 0, Palabra(px, py), hq.Dueno);   // FUN_004628d2(captor, 10): +2000
			PuntuarObjeto(hq.Dueno, px, py, 0xb);                 // FUN_00462d3d(0xb): −2000 al que lo pierde
			if (captor != hq.DuenoOriginal && captor < 8 && hq.Dueno < 8 && (investigado[captor] & investigado[hq.Dueno]) != investigado[hq.Dueno])
			{
				investigado[captor] |= investigado[hq.Dueno];
				Registro504[captor] &= ~0x10u;
				Avisar(0xee, captor, 0, esquina, 1);
			}

			hq.Banderas33 &= ~0x10;
			hq.Encargo = 0xff;
			hq.Trabajos.Reiniciar((hq.Banderas & 0x800) != 0);
			CambiarDuenoEdificio(hq, captor);
		}

		/// <summary>0x2b4 de un edificio = FUN_0040adc5: con +0x32 &amp; 0x40, alguna celda de su huella en territorio (DAT_004ca1c8) de otro
		/// dueño &lt; 8 con el que NO está en guerra (FUN_00411a22).</summary>
		bool HuellaAjena(Edificio e)
		{
			if ((e.Banderas & 0x400000) == 0)
				return false;
			for (var j = 0; j < e.Huella; j++)
				for (var i = 0; i < e.Huella; i++)
				{
					var d = Territorio.Capa(e.X + i, e.Y + j) & 0xff;
					if (d != e.Dueno && d < 8 && !EnGuerra(d, e.Dueno))
						return true;
				}

			return false;
		}

		/// <summary>FUN_0040aa97(nuevo), del HQ tomado y de la casa convertida (CensoCasa): quita sus partes (0x22c), 0x2a0 (nada en el HQ
		/// ni en la casa), dueño = nuevo, partes (0x298), 0x29c (nada), reclama la huella (0x2ac(0) = FUN_0040a712, contadores DAT_004c876c)
		/// y re-inunda el territorio (0x2a4 = FUN_0040aae1).</summary>
		void CambiarDuenoEdificio(Edificio e, int nuevo)
		{
			e.Partes.Clear();
			e.Dueno = nuevo;
			if (e.Objeto != null)
				e.Objeto.Dueno = nuevo;
			e.CrearPartes();
			Territorio.Reclamar(nuevo, e.X, e.Y, e.Huella);
			ReinundarTerritorio(e);
		}

		/// <summary>vslot 0x3a4 de un objeto del archivo que no corre en el Motor: unidades 0–38 y 44 = FUN_0042c44d (como Movil.Reubicar: la
		/// primera celda de la espiral 1…0x3c0 alrededor de su +0x5c transitable para su tipo y vacía; vacía +0x34 y +0x5c, +0x32 &amp;= 0x2c,
		/// pasa a ella con los píxeles al centro y la ocupa); defensas 39–43 (FUN_0041a691, FUN_0041b2ca…: mov eax, cadena; ret), aviones en
		/// vuelo (FUN_00404e43) y edificios (FUN_004020eb): sin efecto. La ruta +0x6c del archivo no la usa el Motor.</summary>
		void ReubicarQuieto(Quieto q)
		{
			if (!q.EsUnidad || q.Tipo is >= 39 and <= 43 || q.Tipo >= 45)
				return;
			for (var s = 1; s <= 0x3c0; s++)
			{
				var (x, y) = Mundo.Envolver((q.Base5c & 0xff) + Espiral.Celdas[s].X, (q.Base5c >> 8) + Espiral.Celdas[s].Y);
				if (!Mundo.Pasable(q.Tipo, x, y) || !Ocupacion.Libre(x | y << 8))
					continue;
				q.BanderasObjeto = q.BanderasObjeto & ~0xff0000 | q.BanderasObjeto & 0x2c0000;
				Ocupacion.Vaciar(q.Celda);
				Ocupacion.Vaciar(q.Siguiente);
				q.Celda = q.Siguiente = q.Base5c = x | y << 8;
				q.Px = x * 24 + 12;
				q.Py = y * 24 + 12;
				Ocupacion.Poner(q.Celda, q);
				Ver(x, y, q.Tipo, q.Dueno, true);   // 0x190(1) al final de FUN_0042c44d
				return;
			}
		}

		/// <summary>DAT_004c835c: el jugador de esta máquina (el que ve la niebla). Por defecto el humano del archivo.</summary>
		public int JugadorLocal = -2;
		int JugadorLocalEfectivo => JugadorLocal == -2 ? Humano : JugadorLocal;

		/// <summary>FUN_0043108e (al empezar una partida guardada: ~FUN_0044f3be / ~FUN_0044f772 con el bit 8 de la cabecera apagado):
		/// FUN_0043104b cubre todo el mapa (rejilla |= 0xf000) y luego cada objeto de la lista de tierra y cada edificio, en su orden,
		/// corre su 0x190(1): la unidad (FUN_0041b03f) explora su celda +0x34 con el radio de su tipo (0xa8, tabla +0x15) y el edificio
		/// (FUN_0041b0c3) su centro (0xbc) con radio 6, los dos solo si su dueño es aliado (FUN_004119d2) del jugador local.</summary>
		public void ReiniciarNiebla()
		{
			for (var y = 0; y < Mundo.Alto; y++)
				for (var x = 0; x < Mundo.Ancho; x++)
					Mundo.PonerCelda(x, y, Mundo.Celda(x, y) | 0xf000);
			foreach (var o in Tierra)
				if (AliadoDelLocal(DuenoTierra(o)))
				{
					var c = CeldaDe(o);
					Explorar(c & 0xff, c >> 8, Datos.Unidades.Vision[Tipo(o) & 0xff]);
				}
			foreach (var e in Edificios)
				if (AliadoDelLocal(e.Dueno))
				{
					var c = e.Tipo switch { 13 => e.X | e.Y << 8, 14 => CentroDeGrupo(e), _ => e.Centro(Mundo) };   // 0xbc: campamento FUN_0040c3fe (su celda), grupo FUN_00426ad7
					Explorar(c & 0xff, c >> 8, 6);
				}
		}

		// FUN_004119d2(dueño, DAT_004c835c): bit 0 de la diplomacia; fuera de 0–7, falso
		bool AliadoDelLocal(int dueno) => dueno is >= 0 and < 8 && JugadorLocalEfectivo is >= 0 and < 8 &&
		                                 (diplomacia[dueno * 8 + JugadorLocalEfectivo] & 1) != 0;

		/// <summary>FUN_00431552(x, y, r): en el disco de radio r (Logica.Terreno.Disco, 0…Hasta[r]) cada celda sin explorar (rejilla &amp; 0xf000)
		/// queda explorada (&amp; 0xfff); si alguna cambió, FUN_00431447(x, y, r + 1): en el anillo r + 1 (Datos.Niebla) cada celda sin explorar
		/// toma los bits de borde: 0xffff, y con el vecino N explorado = 0xefff, O &amp;= 0xdfff, S &amp;= 0xbfff, E &amp;= 0x7fff (rejilla &amp;= eso).</summary>
		public void Explorar(int x, int y, int r)
		{
			var cambio = false;
			for (var i = 0; i <= Logica.Terreno.Disco.Hasta[r]; i++)
			{
				int cx = x + Logica.Terreno.Disco.Celdas[i].X, cy = y + Logica.Terreno.Disco.Celdas[i].Y;
				var w = Mundo.Celda(cx, cy);
				if ((w & 0xf000) != 0)
				{
					Mundo.PonerCelda(cx, cy, w & 0xfff);
					cambio = true;
				}
			}

			if (!cambio || r + 1 >= Datos.Niebla.Desde.Length || Datos.Niebla.Desde[r + 1] > Datos.Niebla.Hasta[r + 1])
				return;
			for (int i = Datos.Niebla.Desde[r + 1]; i <= Datos.Niebla.Hasta[r + 1]; i++)
			{
				int cx = x + Datos.Niebla.Pares[i].X, cy = y + Datos.Niebla.Pares[i].Y;
				if ((Mundo.Celda(cx, cy) & 0xf000) == 0)
					continue;
				var m = 0xffff;
				if ((Mundo.Celda(cx, cy - 1) & 0xf000) == 0) m = 0xefff;
				if ((Mundo.Celda(cx - 1, cy) & 0xf000) == 0) m &= 0xdfff;
				if ((Mundo.Celda(cx, cy + 1) & 0xf000) == 0) m &= 0xbfff;
				if ((Mundo.Celda(cx + 1, cy) & 0xf000) == 0) m &= 0x7fff;
				Mundo.PonerCelda(cx, cy, Mundo.Celda(cx, cy) & m);
			}
		}
	}
}
