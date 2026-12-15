namespace OpenArsenal.Motor.Unidades
{
	// AVIÓN ESTACIONADO (tipos 29–38, clase Aircraft; el que nace al posarse, Partida.Posar): tick 0x380 = FUN_00403b76, despacho 0x1a8 =
	// FUN_00404b12 y ocio 0x398 = FUN_00404a5e, con sus vslots medidos creando cada tipo con FUN_00417936; el despegue (0x4bc, trabajos
	// 0x12–0x15) termina creando el avión en vuelo (FUN_00408243, Partida.Lanzar).
	public sealed partial class Unidad
	{
		public static bool Estacionado(int tipo) => tipo is >= 29 and <= 38;

		/// <summary>FUN_00442f75(id, dueño, vida, lugar) y el tipo de un objeto (vslot 0xa8); los da la partida.</summary>
		public System.Action<int, int, int, int> AvisoEnLugar = (_, _, _, _) => { };

		/// <summary>El acuse de la orden (0x280 = FUN_00418dcc, Partida.AcuseDe).</summary>
		public System.Action<Unidad, int> AcuseOrden = (_, _) => { };
		internal void Acuse(int n) => AcuseOrden(this, n);

		/// <summary>FUN_0047b19e(id, lugar, extra): un sonido en un lugar (Partida.SonarEn).</summary>
		public System.Action<int, int, int> SonidoEn = (_, _, _) => { };

		/// <summary>vslot 0x27c(umbral, conjunto) de esta unidad (Partida.Decir): su voz, con su dueño y su celda.</summary>
		public System.Action<int, string[]> Voz = (_, _) => { };
		public System.Func<object, int> TipoObjeto = _ => -1;

		/// <summary>Orden de mover al avión posado (comandos 8, 0xf y 0x10 → vslot 0x290 = FUN_00403f18): con la celda de su terreno
		/// (FUN_0045443e sobre la tabla 0x4b9230) a menos de 6 (FUN_0043121b), rueda (<see cref="OrdenMoverTierra"/>); si no, TskAbort y, si
		/// puede llenarse (0x4b8), empuja GoDest (1) y despega hacia la celda (0x4bc).</summary>
		public void OrdenMoverEstacionado(int celda)
		{
			var mundo = Movil.Mundo;
			if (mundo.Pasable(Tipo, celda & 0xff, celda >> 8)
			    && mundo.Distancia(Movil.Celda & 0xff, Movil.Celda >> 8, celda & 0xff, celda >> 8) < 6)
			{
				OrdenMoverTierra(celda);
				return;
			}

			Abortar();
			if (!PuedeLlenarse())
				return;
			Trabajos.Empujar(Trabajos.GoDest);
			if (Despegar(celda))
				Acuse(0);   // 0x280(0)
		}

		/// <summary>FUN_0042c5cb(celda): TskAbort (0x1ac) y el tramo desde +0x5c (<see cref="Movil.PedirTramo"/>); con él, GoDest (1); sin él,
		/// el aviso 0x366 en su celda (vida 5).</summary>
		public void OrdenMoverTierra(int celda)
		{
			Abortar();
			if (Movil.PedirTramo(celda))
			{
				Trabajos.Empujar(Trabajos.GoDest);
				Acuse(0);   // 0x280(0)
			}
			else
				AvisoEnLugar(0x366, Dueno, 5, Movil.Celda);
		}

		/// <summary>Orden de ir a un edificio al avión posado (comando 0x13 → vslot 0x2fc = FUN_00403d4e): solo a uno de su tipo de servicio
		/// (0xac = 4, el aeródromo) y tras el TskAbort. Su punto de salida (0xc4), cuyo terreno baja (FUN_004329fc); la base (0x4ac); con ruta
		/// por tierra de costo &lt; 0x19 desde +0x5c (FUN_0045c488) y costo &lt; 10 o sin base, va a repararse rodando (FUN_0042e6e2); sin ruta y
		/// sin base, nada; si no, 0x2a4 = FUN_00403ed2: TskAbort, si puede llenarse (0x4b8) aterriza en él volando (0x2a0 = FUN_00403e9f).</summary>
		public void OrdenIrAEdificio(object o)
		{
			if (o == null || TipoObjeto(o) != Datos.Vslots.UnidadAtiende[Tipo])
				return;
			Abortar();
			if (o is not Edificio e)
			{
				AFrontera(0x2fc);   // una unidad de tipo 4 (el jeep): su 0xc4 y su 0x2a0
				return;
			}

			var mundo = Movil.Mundo;
			var salida = e.PuntoSalida(mundo);
			BajarTerreno(salida & 0xff, salida >> 8);
			var b = BaseEstacionado();
			if (mundo.CostoRuta(Tipo, Movil.Siguiente, salida, 0x19, out var costo))
			{
				if ((short)costo < 10 || b == null)
				{
					IrAReparar(e);
					Acuse(0);   // 0x280(0)
					return;
				}
			}
			else if (b == null)
				return;

			OrdenAterrizar(e);
		}

		/// <summary>Orden de atacar al avión posado (FUN_00419d23): 0x310 = FUN_004040e7 (no sumergido, con base 0x4ac y a ≤ 0x4a4 celdas entre
		/// el centro 0xbc del blanco y el de la base) → TskAbort y 0x2f4 = FUN_00404016; si no, 0x30c = FUN_00404053: del jugador local, no
		/// sumergido, con base y más lejos que 0x4a4 → aviso 0x368 (vida 10, su celda). 0x4a4 = Datos.Vslots.UnidadAlcanceBase.</summary>
		public void OrdenAtacarPosado(object t, bool sumergido, bool local)
		{
			var alcance = Datos.Vslots.UnidadAlcanceBase[Tipo];
			var b = sumergido ? null : BaseEstacionado();
			if (b == null)
				return;
			var lejos = DistanciaCeldas(CentroDe(t), CentroDe(b)) > alcance;
			if (!lejos)
			{
				Abortar();
				if (AtacarPosado(t))
					Acuse(1);   // 0x280(1)
			}
			else if (local)
				AvisoEnLugar(0x368, Dueno, 10, Movil.Celda);
		}

		/// <summary>0x2a4 del avión posado = FUN_00403ed2(objeto): TskAbort y, si puede llenarse (0x4b8), aterriza en él volando (0x2a0 =
		/// FUN_00403e9f).</summary>
		public void OrdenAterrizar(object e)
		{
			Abortar();
			if (PuedeLlenarse() && AterrizarPosado(e))
				Acuse(0);   // 0x280(0)
		}

		/// <summary>FUN_0042e6e2 para las órdenes (0x2fc de tierra = FUN_0042e750: TskAbort antes).</summary>
		internal void OrdenReparar(Edificio e)
		{
			Abortar();
			IrAReparar(e);
			Acuse(0);   // 0x280(0)
		}

		/// <summary>0x4b8 = FUN_00403e70: combustible para llenarlo (0x4b4) o el aviso 0x36a en su celda (vida 10).</summary>
		bool PuedeLlenarse()
		{
			if (CombustibleParaLlenar())
				return true;
			AvisoEnLugar(0x36a, Dueno, 10, Movil.Celda);
			return false;
		}

		/// <summary>Lo que el estacionado pide a la partida: la celda de un objeto (su vslot 0xbc: centro de un edificio, celda de una
		/// unidad).</summary>
		public System.Func<object, int> CentroDe = _ => 0;

		/// <summary>FUN_00408243 (la da la partida): el avión en vuelo que sale del estacionado.</summary>
		public System.Action<Unidad, Edificio> Lanzar = (_, _) => { };

		/// <summary>0x328 del estacionado = FUN_004045e2 (la da la partida).</summary>
		public System.Action<Unidad> BarrerEstacionado = _ => { };

		// el resto del tick 0x380 = FUN_00403b76 tras el de tierra (FUN_0042ca59): rodando a su plaza (+0x30 &amp; 8): sin base (enlace 4)
		// muere (0x244(1), sin portar: frontera); con ella, meta +0x48 = su plaza (0x334 del aeródromo = FUN_0040d99f: esquina con y + 3); si
		// ya está en ella (FUN_0045aebb) +0x30 &amp;= ~8, si no +0x32 |= 0x10
		void TickEstacionado()
		{
			if (((int)Movil.Banderas & 8) == 0)
				return;
			var b = Trabajos.Enlace<object>(4);
			if (b is not Edificio { Tipo: 4 } e)
			{
				AFrontera(b == null ? 0x244 : 0x334);
				return;
			}

			var (_, y) = Movil.Mundo.Envolver(0, e.Y + 3);
			var plaza = (e.X & 0xff) | y << 8;
			Movil.Meta = plaza;
			if (Movil.Celda == plaza)
				Movil.Banderas &= ~(Movil.Estado)8;
			else
				Movil.Banderas |= (Movil.Estado)0x100000;
		}

		// 0x1a8 = FUN_00404b12: 0x12 reservar pista (0x4c8), 0x13 alinearse (0x4c4), 0x14 girar hacia la pista (0x4c0), 0x15 lanzarse (0x4cc);
		// lo demás, FUN_0042f855 (sin trabajo, el ocio 0x398)
		void DespachoEstacionado()
		{
			var t = Trabajos.Actual;
			if (t == 0x12)
				ReservarPista();
			else if (t == 0x13)
				Alinearse();
			else if (t == 0x14)
				GirarHaciaPista();
			else if (t == 0x15)
				Lanzarse();
			else if (t == Trabajos.NoJob)
				OcioEstacionado();
			else if (!DespacharTrabajo(t))
				AFrontera(0x1a8);
		}

		// 0x398 = FUN_00404a5e: rodando a su plaza (+0x30 &amp; 8), nada. Sin base (0x4ac), espera 250 (0x238). Con ella y sin servicio (0x454):
		// si al campamento le alcanza el combustible para llenarlo (0x4b4), su ocio (0x470) o sus defensas (0x4d4, 0x4d0); luego, con destino
		// (variable 2), avanzar a él (0x458) o girar al rumbo 4 (0x388); si nada, +0x33 |= 2.
		void OcioEstacionado()
		{
			if (((int)Movil.Banderas & 8) != 0)
				return;
			var b = BaseEstacionado();
			if (b == null)
			{
				Trabajos.Fijar(0x14, 0xfa);   // 0x238 = FUN_00455cef
				Trabajos.Empujar(4);
				return;
			}

			if (ServicioEstacionado())
				return;
			if (CombustibleParaLlenar() && ((Tipo == 29 ? OcioPlane() : OcioPosado()) || Defensa4d4(b) || Defensa4d0(b)))
				return;
			if (Trabajos.Leer(2) != 0 && (AvanzarAlDestino() || GiroEnSitio(4)))
				return;

			Movil.Banderas |= (Movil.Estado)0x2000000;
		}

		// 0x458 = FUN_0042d1ef (Logica.TrabajosCombate.AvanzarAlDestino): con la variable 2, destino (+0x5e) = ella con los bytes cambiados
		// (FUN_00471ae9) y avanza (0x3dc = FUN_0042cf64): 1 (llegó) → devuelve si aún trae +0x30 &amp; 0x130000, sin detenerse ni borrar; 3 (la celda está ocupada) → sigue
		// salvo que el ocupante (otro, no una reserva) vaya al mismo destino (su variable 2); otro no nulo → sigue. Si no sigue, se detiene
		// (0x39c) y borra la variable 2.
		bool AvanzarAlDestino()
		{
			if (!Trabajos.TryLeer(2, out var v))
				return false;
			Movil.Destino = (v & 0xff) << 8 | v >> 8 & 0xff;
			var r = (int)Movil.Seguir();
			if (r != 0)
			{
				if (r == 1)
					return ((int)Movil.Banderas & 0x130000) != 0;   // llegó: sin detenerse ni borrar la variable 2
				if (r != 3 || OcupanteDe(Movil.Destino) is not { } o || o == Movil || o == this || (short)Var2De(o) != (short)v)
					return true;
			}

			Movil.Detener();
			Trabajos.Borrar(2);
			return false;
		}

		/// <summary>FUN_00455e57 (sin reservas) y la variable 2 de un objeto; los da la partida.</summary>
		public System.Func<int, object> OcupanteDe = _ => null;
		public System.Func<object, int> Var2De = _ => 0;

		// 0x388 = FUN_0041acb0(rumbo) (Logica.TrabajosCombate.PasoGiro): quieto (+0x32 &amp; 0x13) y sin blanco (enlace 0), un paso de giro hacia
		// el rumbo con la espera +0x4e; falso si ya está en él
		bool GiroEnSitio(int destino)
		{
			int r = Movil.Rumbo, espera = Movil.EsperaGiro;
			var sigue = Logica.Unidades.TrabajosCombate.PasoGiro(ref r, ref espera, destino, ((int)Movil.Banderas >> 16 & 0x13) != 0,
				Trabajos.Enlace<object>(0) != null, Datos.Unidades.Giro[Tipo]);
			(Movil.Rumbo, Movil.EsperaGiro) = (r, espera);
			return sigue;
		}

		// 0x4ac = FUN_0040415f: el enlace 4 o el aeródromo propio más cercano (FUN_0040e645(0x1e, 4, celda, 0x14, dueño)), que pasa al enlace 4
		/// <summary>Vslot 0x4ac (FUN_0040415f), que pide el cuadro del alcance del posado: el enlace 4 o el aeródromo propio más cercano.</summary>
		public object BaseDelPosado() => BaseEstacionado();

		object BaseEstacionado()
		{
			if (Trabajos.Enlace<object>(4) is { } b)
				return b;
			var e = BuscarEdificio(0x1e, 4, Movil.Celda, 0x14, Dueno);
			if (e != null)
				Trabajos.Enlazar(4, e);
			return e;
		}

		// 0x454 = FUN_00403c58: sin reparación (0x344) ni mejora (0x90), falso. El aeródromo del enlace 4 si hay ruta (FUN_0045c3f7) a su punto
		// de salida (0xc4, cuyo terreno baja antes: FUN_004329fc; una unidad de base da su celda) y es de su tipo de servicio (0xac = 4); si no, el más cercano (FUN_0040e645
		// desde +0x5c, tope 0xff); aborta (0x1ac) y va a él (FUN_0042e6e2) o, sin él, vuelve a la base (0x490); verdadero
		bool ServicioEstacionado()
		{
			if (!NecesitaReparar() && !PuedeMejorar())
				return false;
			var mundo = Movil.Mundo;
			Edificio b = null;
			var e4 = Trabajos.Enlace<object>(4);
			if (e4 is Edificio e)
			{
				var ps = e.PuntoSalida(mundo);
				BajarTerreno(ps & 0xff, ps >> 8);
				if (RutaHasta(Movil.Celda, ps) && e.Tipo == Datos.Vslots.UnidadAtiende[Tipo])
					b = e;
			}
			else if (e4 != null)
			{
				var ps = CeldaObjeto(e4);   // 0xc4 de una unidad (el portaaviones) = FUN_0040c3fe: su celda +0x34; su tipo (0xa8) nunca es el
				BajarTerreno(ps & 0xff, ps >> 8);   // de servicio (0xac = 4): la ruta no cuenta y se busca el aeródromo más cercano
			}

			b ??= BuscarEdificio(Tipo, Datos.Vslots.UnidadAtiende[Tipo], Movil.Siguiente, 0xff, Dueno);
			Abortar();
			if (b == null)
				VolverABase();
			else
				IrAReparar(b);
			return true;
		}

		// 0x4b4 = FUN_00403e29: lo que falta para llenarlo (5000 si es de la CPU, 0xe8) ≤ el combustible del campamento (0x118(2))
		bool CombustibleParaLlenar()
		{
			var falta = EsCpu() ? 5000 : (ushort)(Datos.Unidades.CostoCombustible[Tipo] - Movil.Combustible);
			return (uint)CombustibleDelCampamento() >= (uint)falta;
		}

		// 0x470 del 29 = FUN_00404b67: si FUN_00404947 no hizo nada, con base y (CPU o +0x32 &amp; 4): cuenta la variable 0x1d (500 si falta);
		// en 0, sin poco combustible (0x9c), sin la palabra anterior 0x200 (0xf4) y con más de 4999 de combustible del campamento, toma un punto
		// a 0x14 de la base (0x2b8) y despega a patrullar (0x34, 0x4bc)
		bool OcioPlane()
		{
			if (OcioPosado())
				return true;
			if (Trabajos.Enlace<object>(4) == null || !(EsCpu() || ((int)Movil.Banderas & 0x40000) != 0))
				return false;
			var v = Trabajos.TryLeer(0x1d, out var x) ? x : 500;
			if ((short)v != 0)
			{
				Trabajos.Fijar(0x1d, (ushort)(v - 1));
				return false;
			}

			if (PocoCombustible() || Movil.Palabras.Tiene(0x200) || CombustibleDelCampamento() <= 4999)
				return false;
			int? angulo = Trabajos.TryLeer(0x13, out var a) ? a : null;
			var centro = CentroDe(Trabajos.Enlace<object>(4));
			var (px, py) = Logica.Unidades.TrabajosCombate.PuntoEnCirculo(ref angulo, 0x14, (centro & 0xff, centro >> 8), Azar);   // 0x2b8 = FUN_00419d9b: el punto del círculo con el seno del exe (Trig.Seno = FUN_00471d5d)
			Trabajos.Fijar(0x13, angulo.Value);
			var (cx, cy) = Movil.Mundo.Envolver(px, py);
			Trabajos.Empujar(0x34);
			return Despegar((byte)cx | (byte)cy << 8);
		}

		// 0x470 = FUN_00404947 (30–38): con base (enlace 4): su punto (0x330 del aeródromo =
		// FUN_0040d966: esquina + (2, 3)); lejos (≥ 5 celdas, FUN_0043121b) se detiene (0x39c), va a él (+0x5e) con CloseGoal (0x47) y la
		// variable 0x18 = 4; cerca, solo la CPU: con grupo (0x12) cuyo aeródromo (su enlace 4, tipo 4) es otro, a &lt; 11 lo toma de base y más
		// lejos aborta y va a él (0x2a0, que despega)
		bool OcioPosado()
		{
			if (Trabajos.Enlace<object>(4) is not { } bb)
				return false;
			if (bb is not Edificio { Tipo: 4 } b)
			{
				AFrontera(0x330);
				return true;
			}

			var mundo = Movil.Mundo;
			var pt = PuntoAerodromo(b);
			if ((byte)mundo.Distancia(Movil.Celda & 0xff, Movil.Celda >> 8, pt & 0xff, pt >> 8) >= 5)
			{
				Movil.Detener();
				Movil.Destino = pt;
				Trabajos.Empujar(0x47);
				Trabajos.Fijar(0x18, 4);
				return true;
			}

			if (!EsCpu() || Trabajos.Enlace<object>(0x12) is not Edificio g || g.Trabajos.Enlace<object>(4) is not Edificio { Tipo: 4 } c || c == b)
				return false;
			var pc = PuntoAerodromo(c);
			if ((byte)mundo.Distancia(Movil.Celda & 0xff, Movil.Celda >> 8, pc & 0xff, pc >> 8) < 0xb)
				Trabajos.Enlazar(4, c);
			else
			{
				Abortar();
				AterrizarPosado(c);
			}

			return true;
		}

		int PuntoAerodromo(Edificio e)
		{
			var (x, y) = Movil.Mundo.Envolver(e.X + 2, e.Y + 3);
			return x | y << 8;
		}

		// 0x4d4 = FUN_00404717 (32: FUN_00404836): defensa del aeródromo, midiendo hasta la celda +0x34 de cada candidato. Con 0x498 (30–33, 38),
		// el primero de: el enlace 0x10 de la base; su
		// 0x17 a &lt; 15 de su centro (0xbc); el 0x17 propio a &lt; 15 de él; el 0 de la base a &lt; 15 de su centro; el 5 propio a &lt; 10 de
		// él. El 32: el 0 de la base; su 5 a &lt; 15 del estacionado; el 5 propio a &lt; 15; el 0x10 de la base a &lt; 15 de su centro; el 0x17
		// propio a &lt; 10. Si hay: aborta y lo ataca (0x2f4, que despega).
		bool Defensa4d4(object b)
		{
			if (b is not Edificio e)
				return false;
			var centro = e.Centro(Movil.Mundo);
			var c = Movil.Celda;
			object t = null;
			bool Cerca(object o, int desde, int tope) => o != null && DistanciaCeldas(desde, CeldaDe(o)) < tope;   // hasta su +0x34
			if (Tipo == 32)
			{
				object o;
				if ((o = e.Trabajos.Enlace<object>(0)) != null
				    || Cerca(o = e.Trabajos.Enlace<object>(5), c, 0xf)
				    || Cerca(o = Trabajos.Enlace<object>(5), c, 0xf)
				    || Cerca(o = e.Trabajos.Enlace<object>(0x10), centro, 0xf)
				    || Cerca(o = Trabajos.Enlace<object>(0x17), c, 10))
					t = o;
			}
			else if (Tipo is (>= 30 and <= 33) or 38)
			{
				object o;
				if ((o = e.Trabajos.Enlace<object>(0x10)) != null
				    || Cerca(o = e.Trabajos.Enlace<object>(0x17), centro, 0xf)
				    || Cerca(o = Trabajos.Enlace<object>(0x17), c, 0xf)
				    || Cerca(o = e.Trabajos.Enlace<object>(0), centro, 0xf)
				    || Cerca(o = Trabajos.Enlace<object>(5), c, 10))
					t = o;
			}

			if (t == null)
				return false;
			Abortar();
			AtacarPosado(t);
			return true;
		}

		// 0x4d0 = FUN_00404506: la CPU con 0x49c (32, 34–37) y grupo (0x12): con 0x4a0 (32) el enlace 0 del grupo, si no su 3; a ≤ 0x4a4
		// (Datos.Vslots.UnidadAlcanceBase) celdas entre su centro y el de la base: aborta y lo ataca (0x2f4)
		bool Defensa4d0(object b)
		{
			if (!EsCpu() || Tipo is not (32 or (>= 34 and <= 37)) || Trabajos.Enlace<object>(0x12) is not Edificio g)
				return false;
			var t = (Tipo == 32 ? g.Trabajos.Enlace<object>(0) : null) ?? g.Trabajos.Enlace<object>(3);
			if (t == null)
				return false;
			var alcance = Datos.Vslots.UnidadAlcanceBase[Tipo];
			if (DistanciaCeldas(CentroDe(t), CentroDe(b)) > alcance)
				return false;
			Abortar();
			AtacarPosado(t);
			return true;
		}

		// la palabra 0x80 de la base (+0x20/+0x22, Logica.EstadoObjeto): 0xf4 la lee, 0xf8 (FUN_004547ea) la pone, 0xfc (FUN_004547f9) la quita
		static bool PistaOcupada(Edificio e) => new Logica.Unidades.EstadoObjeto { Actual = e.Palabra20, Anterior = e.Palabra22 }.Tiene(0x80);

		static void Pista(Edificio e, bool ocupar)
		{
			var w = new Logica.Unidades.EstadoObjeto { Actual = e.Palabra20, Anterior = e.Palabra22 };
			if (ocupar)
				w.Poner(0x80);
			else
				w.Quitar(0x80);
			(e.Palabra20, e.Palabra22) = (w.Actual, w.Anterior);
		}

		int PistaDe(Edificio e)
		{
			var (x, y) = Movil.Mundo.Envolver(e.X + 2, e.Y + 2);
			return (byte)x | (byte)y << 8;
		}

		/// <summary>+0x34 de un objeto (la esquina de un edificio); lo da la partida.</summary>
		public System.Func<object, int> CeldaObjeto = _ => 0;

		/// <summary>FUN_00455e85(celda, 0) si lo que ocupa la celda no es una unidad; lo da la partida.</summary>
		public System.Action<int> VaciarSiNoEsUnidad = _ => { };

		// 0x2f4 = FUN_00404016: con blanco, empuja 8, enlace 3 = el blanco y despega hacia su celda (0x4bc)
		bool AtacarPosado(object t)
		{
			if (t == null)
				return false;
			Trabajos.Empujar(8);
			Trabajos.Enlazar(3, t);
			return Despegar(CeldaObjeto(t));
		}

		// 0x2a0 = FUN_00403e9f: enlace 3 = el aeródromo, empuja 0x1c y despega hacia su celda (+0x34); deja en EAX lo del despegue
		bool AterrizarPosado(object c)
		{
			Trabajos.Enlazar(3, c);
			Trabajos.Empujar(0x1c);
			return Despegar(CeldaObjeto(c));
		}

		// 0x4bc = FUN_004041ab(celda): con base (0x4ac) y combustible para llenarlo (0x4b4): variable 2 = la celda con los bytes cambiados
		// (FUN_00471b00), empuja 0x15 y 0x13; destino (+0x5e) = la pista (base + (2, 2)), cuyo terreno baja (FUN_004329fc); si no está ya en
		// ella (+0x5c), empuja 0x12 y 0x14, el destino pasa a la vecina transitable más cercana (0x288 = FUN_0041a71b) y GoDest (1); si está,
		// la base ocupa la pista (0xf8). Si no puede, aborta (0x1ac).
		bool Despegar(int celda)
		{
			var b = BaseEstacionado();
			if (b == null || !CombustibleParaLlenar())
			{
				Abortar();
				return false;
			}

			if (b is not Edificio e)
			{
				AFrontera(0x4bc);   // base que no es un edificio
				return true;
			}

			Trabajos.Fijar(2, (celda & 0xff) << 8 | celda >> 8 & 0xff);
			Trabajos.Empujar(0x15);
			Trabajos.Empujar(0x13);
			Movil.Destino = PistaDe(e);
			BajarTerreno(Movil.Destino & 0xff, Movil.Destino >> 8);
			if (Movil.Siguiente != Movil.Destino)
			{
				Trabajos.Empujar(0x12);
				Trabajos.Empujar(0x14);
				Movil.Destino = VecinaTransitable(Movil.Destino);
				Trabajos.Empujar(1);
			}
			else
				Pista(e, true);
			return true;
		}

		// 0x288 = FUN_0041a71b: de las 8 vecinas (tabla 0x4bb66a), la transitable para su tipo más cercana a su celda (Chebyshev envuelta,
		// FUN_0043129b, estricto desde 0xff); sin ninguna, la misma celda
		int VecinaTransitable(int c)
		{
			var mundo = Movil.Mundo;
			int mejor = c, d = 0xff;
			foreach (var (dx, dy) in new[] { (0, -1), (1, 0), (0, 1), (-1, 0), (1, -1), (1, 1), (-1, 1), (-1, -1) })
			{
				var (x, y) = mundo.Envolver((c & 0xff) + dx, (c >> 8) + dy);
				var dd = DistanciaCeldas(Movil.Celda, x | y << 8);
				if (dd < d && mundo.Pasable(Tipo, x, y))
				{
					d = dd;
					mejor = x | y << 8;
				}
			}

			return mejor;
		}

		// la base de los trabajos del despegue: sin ella aborta (0x1ac); si no es un edificio, frontera
		Edificio BaseDeDespegue()
		{
			var o = Trabajos.Enlace<object>(4);
			if (o is Edificio e)
				return e;
			if (o == null)
				Abortar();
			else
				AFrontera(0x4c0);
			return null;
		}

		// 0x4c0 = FUN_004042ac (trabajo 0x14): rumbo deseado (+0x4c) = el de su celda a la pista (FUN_0041aaff, deltas toroidales en celdas;
		// 0xff → el suyo); si cambia, +0x32 |= 2; saca
		void GirarHaciaPista()
		{
			if (BaseDeDespegue() is not { } e)
				return;
			var r = RumboCeldas(Movil.Celda, PistaDe(e));
			Movil.RumboDeseado = r > 0xf ? Movil.Rumbo : r;
			if (Movil.Rumbo != Movil.RumboDeseado)
				Movil.Banderas |= (Movil.Estado)0x20000;
			Trabajos.Sacar();
		}

		/// <summary>FUN_0041aaff: rumbo de una celda a otra (FUN_004311b7 / FUN_004311e9, deltas toroidales); lo da la partida.</summary>
		public System.Func<int, int, int> RumboCeldas = (_, _) => 0xff;

		// 0x4c8 = FUN_00404330 (trabajo 0x12): con la pista libre (0xf4) la ocupa, meta +0x48 = la pista y 0x3a8; lo que haya en ella que no
		// sea una unidad (0x24) sale de la rejilla (FUN_00455e85(…, 0)); saca. Ocupada: espera.
		void ReservarPista()
		{
			if (BaseDeDespegue() is not { } e || PistaOcupada(e))
				return;
			Pista(e, true);
			Movil.ApuntarMeta(PistaDe(e));
			VaciarSiNoEsUnidad(Movil.Meta);
			Trabajos.Sacar();
		}

		// 0x4c4 = FUN_004043fe (trabajo 0x13): ocupa la pista; sin moverse ni girar (+0x32 &amp; 0x11): con rumbo (+0x4d) distinto de 0 el
		// sonido 0x30 en su celda, rumbo deseado 0, +0x32 |= 2 y saca
		void Alinearse()
		{
			if (BaseDeDespegue() is not { } e)
				return;
			Pista(e, true);
			if (((int)Movil.Banderas & 0x110000) != 0)
				return;
			if (Movil.Rumbo != 0)
				SonidoEn(0x30, Movil.Celda, 0);
			Movil.RumboDeseado = 0;
			Movil.Banderas |= (Movil.Estado)0x20000;
			Trabajos.Sacar();
		}

		// 0x4cc = FUN_00404467 (trabajo 0x15): girando (+0x32 &amp; 2) mantiene la pista ocupada; si no, saca, libera la pista (0xfc) y sale el
		// avión en vuelo (Partida.Lanzar: FUN_00408243, la celda a nombre de la base y el estacionado fuera del juego)
		void Lanzarse()
		{
			if (BaseDeDespegue() is not { } e)
				return;
			if (((int)Movil.Banderas & 0x20000) != 0)
			{
				Pista(e, true);
				return;
			}

			Trabajos.Sacar();
			Pista(e, false);
			Lanzar(this, e);
		}
	}
}
