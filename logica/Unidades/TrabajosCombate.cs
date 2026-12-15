using System;
namespace OpenArsenal.Logica.Unidades
{
	// TRABAJOS DE COMBATE de la máquina de trabajos en tierra/mar (clase Ground; docs/diseno-juego.md §Máquina de trabajos).
	// Los vslots son de la unidad salvo donde dice "del blanco"; el adaptador los implementa en IUnidadCombate.
	//
	// · BUSCAR blanco (FUN_0042eabc, vslot 0x484, con un radio extra): el del enlace 0 si sigue ARMADO (vslot 0x8c del blanco); si no,
	//   el del enlace 5 (autoapuntado de tierra) si vslot 0x310 lo acepta y está a tiro de su arma + el radio (vslot del arma →
	//   ~FUN_0045c580; lo calcula el adaptador); si tampoco, suelta el enlace 5 y no hay blanco.
	// · ATTACK (trabajo 8, FUN_0042eb5c, vslot 0x40c): si necesita servicio (0x344) → ABORTA (borra var 0x18, suelta enlace 3, para y
	//   saca el trabajo). La CPU (0xe8) re-elige: sin blanco o con el blanco desarmado, BUSCA con radio = var 0x18 (→ enlace 3); y si
	//   pertenece a un GRUPO (enlace 0x12) y está a más de 2·var 0x18 del punto del grupo (+0x82), suelta el blanco, para y su meta pasa a
	//   ese punto. Con blanco: si no es terrestre (0x28 del blanco) → aborta; si está A TIRO (0x168) → para, enlace 0 = blanco (dispara) y
	//   +0x33 |= 2; si no, re-mete la meta al blanco cuando éste se alejó > 3 celdas de la meta (+0x5e) y AVANZA (0x3dc); si no puede
	//   avanzar → aborta. Sin blanco → var 0x18 = 5 y el trabajo se reemplaza por CloseGoal (0x47).
	// · DEFEND (trabajo 0xa, FUN_0042ed10, vslot 0x410): si necesita servicio → para, borra var 0x18 y 0x1d, suelta el 3 y saca el trabajo.
	//   Sin blanco o desarmado: BUSCA con radio 1 (→ enlace 3 y paciencia var 0x1d = 50). Con blanco: si no es terrestre no hace NADA
	//   (se queda en el trabajo); a tiro → enlace 0, para; si no, CORREA: lo persigue (meta al blanco si se alejó > 3 y avanza) mientras
	//   su distancia al ANCLA (var 4) sea < alcance del arma + var 0x18; fuera de la correa (o sin poder avanzar) para y suelta el 3. En
	//   todos los casos con blanco: +0x33 |= 2. Sin blanco: para, +0x33 |= 2 y gasta la paciencia (var 0x1d − 1); agotada, borra 0x18 y
	//   0x1d y saca el trabajo.
	public interface IUnidadCombate<T> where T : class
	{
		bool NecesitaServicio { get; }            // vslot 0x344
		bool EsCpu { get; }                       // vslot 0xe8
		T Blanco { get; set; }                    // enlace 3 (null = vslot 0x204(3))
		int Var18 { get; set; }                   // radio de búsqueda / de la correa
		int Paciencia { get; set; }               // var 0x1d
		bool Armado(T b);                         // vslot 0x8c del blanco
		T Buscar(int radio);                      // vslot 0x484 (FUN_0042eabc)
		bool Terrestre(T b);                      // vslot 0x28 del blanco
		bool ATiro(T b);                          // vslot 0x168
		int DistMetaABlanco(T b);                 // FUN_0043121b(+0x5e, celda del blanco)
		int? DistAlGrupo();                       // con grupo (enlace 0x12): FUN_0043121b(celda, punto del grupo +0x82); si no, null
		int DistBlancoAlAncla(T b);               // FUN_0043121b(celda del blanco, ancla = var 4)
		int AlcanceArma { get; }                  // tabla de armas +10 del arma (vslot 0xb0)
		void Parar();                             // vslot 0x39c
		void MetaAlBlanco(T b);                   // +0x5e = celda del blanco
		void MetaAlGrupo();                       // +0x5e = punto del grupo
		bool Avanzar();                           // vslot 0x3dc
		void Disparar(T b);                       // enlace 0 = b (vslot 0x200(0, b))
		void MarcarEnCombate();                   // +0x33 |= 2
		void SacarTrabajo();                      // vslot 0x1bc
		void IrALaMeta();                         // vslot 0x1c0(0x47): CloseGoal
	}


	// Lo que ASSAULT (trabajo 0x37) consulta de la unidad y de su GRUPO (enlace 0x12).
	public interface IUnidadAsalto<T> where T : class
	{
		bool IrAServicio();                       // vslot 0x454 (FUN_0042e787, portada en ArsenalServicio): true si va
		void DejarGrupo();                        // vslot 0x260 (FUN_00418b3a)
		bool TieneGrupo { get; }                  // enlace 0x12
		bool GrupoAsaltando { get; }              // grupo +0x33 & 0x10
		bool GrupoAvanzando { get; }              // grupo: !vslot 0x2c && +0x30 & 0x20000000 && !(+0x30 & 0x800000)
		bool GrupoAmplio { get; }                 // grupo +0x33 & 4 → radio 7
		int DistAlPuntoDelGrupo();                // FUN_0043121b(celda, grupo +0x7e)
		bool AvanzarAlDestino();                  // vslot 0x458: hacia la var 2 (TrabajosCombate.AvanzarAlDestino)
		void Abortar();                           // vslot 0x1ac
		T Buscar(int radio);                      // vslot 0x484
		bool Armado(T b);                         // vslot 0x8c del blanco
		void Defender(T b, int radio);            // vslot 0x488 (TrabajosCombate.OrdenDefender)
		int? RumboPendiente();                    // var 0x1c
		void Girar(int rumbo);                    // vslot 0x388 (sin portar)
		T BlancoDelGrupo();                       // enlace 3 del grupo
		int DistA(T b);                           // FUN_0043121b(celda, centro del blanco, vslot 0xbc)
		void Atacar(T b);                         // vslot 0x2f4 (TrabajosCombate.OrdenAtacarTierra)
		void MarcarEnCombate();                   // +0x33 |= 2
	}

	public static class TrabajosCombate
	{
		public const int RadioVuelta = 5, PacienciaDefensa = 50, SaltoMeta = 3;
		public const int RadioAsalto = 5, RadioAsaltoAmplio = 7, LejosDelPunto = 5, CercaDelBlancoDelGrupo = 10;

		// FUN_0042eabc: el del enlace 0 (si armado) o el del enlace 5 a tiro + radio; devuelve null si ninguno
		public static T Buscar<T>(T enlace0, bool armado0, T enlace5, bool aceptable5, bool aTiroMasRadio5) where T : class
		{
			if (enlace0 != null && armado0)
				return enlace0;
			return enlace5 != null && aceptable5 && aTiroMasRadio5 ? enlace5 : null;
		}

		// ATTACK (trabajo 8, FUN_0042eb5c, vslot 0x40c): ver el encabezado
		public static void Attack<T>(IUnidadCombate<T> u) where T : class
		{
			if (u.NecesitaServicio)
			{
				Abortar(u);
				return;
			}
			var b = u.Blanco;
			if (u.EsCpu)
			{
				if (b == null || !u.Armado(b))
				{
					b = u.Buscar(u.Var18);
					if (b != null)
						u.Blanco = b;
				}
				if (b != null && u.DistAlGrupo() is int g && g > u.Var18 * 2)
				{
					b = null;
					u.Blanco = null;
					u.Parar();
					u.MetaAlGrupo();
				}
			}
			if (b == null)
			{
				u.Var18 = RadioVuelta;
				u.IrALaMeta();
				return;
			}
			if (u.Terrestre(b))
			{
				if (u.ATiro(b))
				{
					u.Parar();
					u.Disparar(b);
					u.MarcarEnCombate();
					return;
				}
				Acercar(u, b);
				if (u.Avanzar())
					return;
			}
			Abortar(u);
		}

		// DEFEND (trabajo 0xa, FUN_0042ed10, vslot 0x410): ver el encabezado
		public static void Defend<T>(IUnidadCombate<T> u) where T : class
		{
			if (u.NecesitaServicio)
			{
				u.Parar();
				u.Var18 = 0;
				u.Paciencia = 0;
				u.Blanco = null;
				u.SacarTrabajo();
				return;
			}
			var b = u.Blanco;
			if (b == null || !u.Armado(b))
			{
				b = u.Buscar(1);
				if (b != null)
				{
					u.Blanco = b;
					u.Paciencia = PacienciaDefensa;
				}
			}
			if (b != null)
			{
				if (!u.Terrestre(b))
					return;
				if (u.ATiro(b))
				{
					u.Disparar(b);
					u.Parar();
				}
				else
				{
					if ((byte)u.DistBlancoAlAncla(b) < u.AlcanceArma + u.Var18)
					{
						Acercar(u, b);
						if (u.Avanzar())
							return;
					}
					u.Parar();
					u.Blanco = null;
				}
				u.MarcarEnCombate();
				return;
			}
			u.Parar();
			u.MarcarEnCombate();
			if (u.Paciencia != 0)
			{
				u.Paciencia--;
				return;
			}
			u.Var18 = 0;
			u.Paciencia = 0;
			u.SacarTrabajo();
		}

		// ASSAULT (trabajo 0x37, FUN_0042effa, vslot 0x418): asalto de un GRUPO de la IA. Marca combate; si va a servicio deja el grupo.
		// Sin grupo o con el grupo sin asaltar → aborta (0x1ac). Si el grupo avanza y está a > 5 de su punto (+0x7e), sigue hacia su destino
		// (0x458) mientras pueda. Radio 5 (7 si el grupo es amplio, +0x33 & 4): con blanco (armado, salvo con radio 7) lo DEFIENDE anclado
		// aquí con radio + 1 (0x488). Sin blanco: con radio 5 intenta avanzar al destino; si no (o con radio 7) gira hacia su rumbo
		// pendiente (var 0x1c) o, sin él, ataca el blanco del grupo (enlace 3) si está a < 10.
		public static void Assault<T>(IUnidadAsalto<T> u) where T : class
		{
			u.MarcarEnCombate();
			if (u.IrAServicio())
			{
				u.DejarGrupo();
				return;
			}
			if (!u.TieneGrupo || !u.GrupoAsaltando)
			{
				u.Abortar();
				return;
			}
			if (u.GrupoAvanzando && (byte)u.DistAlPuntoDelGrupo() > LejosDelPunto && u.AvanzarAlDestino())
				return;
			var radio = u.GrupoAmplio ? RadioAsaltoAmplio : RadioAsalto;
			var b = u.Buscar(radio);
			if (b != null && (radio == RadioAsaltoAmplio || u.Armado(b)))
			{
				u.Defender(b, radio + 1);
				return;
			}
			if (radio <= 6 && u.AvanzarAlDestino())
				return;
			if (u.RumboPendiente() is int r)
			{
				u.Girar(r);
				return;
			}
			var g = u.BlancoDelGrupo();
			if (g != null && (byte)u.DistA(g) < CercaDelBlancoDelGrupo)
				u.Atacar(g);
		}

		// ¿PUEDE ATACAR este blanco? (clase Ground, FUN_0042efc5, vslot 0x310): no si está EN VUELO (0x38 del blanco); si está SUMERGIDO
		// (0x3c del blanco) solo si la unidad detecta sumergidos (su vslot 0x4c). Las clases antiaéreas sobrescriben este vslot.
		public static bool PuedeAtacar(bool blancoEnVuelo, bool blancoSumergido, bool detectaSumergidos) =>
			(!blancoSumergido || detectaSumergidos) && !blancoEnVuelo;


		// ACERCARSE AL BLANCO del carro y la lancha de bomberos (FireEngine/FireBoat, FUN_004734ad, vslot 0x468): AcercarseHasta (vslot 0x464)
		// a 7 celdas de la celda del objeto (su vslot 0xc4).
		public const int DistanciaBomberos = 7;
		// BUSCAR INCENDIOS (FUN_004733a2, vslot 0x498 del FireBoat/FireEngine): con menos de 5000 de finanzas (vslot 0x118(0)) la cuenta
		// (+0x4f) queda en 0 y no hace nada. Con fondos, si la cuenta está en 0 recorre la espiral desde su celda (índices 0..tope,
		// registro 0x4c98a8) buscando un EDIFICIO (vslot 0x60) aliado (vslot 0xd8) que ARDE (+0x32 & 0x180) en su misma zona (capa
		// 0x4ca1c4): lo halla → cuenta 0, se detiene (0x1ac) y, si pudo, le ordena apagarlo (vslot 0x2d8 = Apagar) y devuelve el edificio;
		// sin hallazgo la cuenta vuelve a 50. Con la cuenta en marcha, baja 1.
		public const int FondosParaApagar = 5000, CadaBusquedaIncendio = 0x32;
		public static T BuscarIncendio<T>(int finanzas, ref int cuenta, int tope, Func<int, T> objetoEnIndice, Func<T, bool> aliado,
			Func<T, bool> esEdificio, Func<T, int> banderas32, Func<T, bool> mismaZona) where T : class
		{
			if ((uint)finanzas < FondosParaApagar)
			{
				cuenta = 0;
				return null;
			}

			if ((byte)cuenta != 0)
			{
				cuenta = (byte)(cuenta - 1);
				return null;
			}

			for (var i = 0; i <= (ushort)tope; i++)
			{
				var o = objetoEnIndice(i);
				if (o != null && aliado(o) && esEdificio(o) && (banderas32(o) & 0x180) != 0 && mismaZona(o))
				{
					cuenta = 0;
					return o;
				}
			}

			cuenta = CadaBusquedaIncendio;
			return null;
		}



		public static void AcercarseBomberos<TCelda>(TCelda celdaDelObjeto, System.Action<int, TCelda> acercarseHasta) =>
			acercarseHasta(DistanciaBomberos, celdaDelObjeto);

		// DEFENDER LO QUE HAYA CERCA (FUN_0042ef96, vslot 0x48c): busca con radio 5 y, si halla, lo defiende con radio 6 (vslot 0x488).
		public const int RadioDefensaCercana = 5;
		public static bool DefenderCercano<T>(System.Func<int, T> buscar, System.Action<T, int> defender) where T : class
		{
			var b = buscar(RadioDefensaCercana);
			if (b == null)
				return false;
			defender(b, RadioDefensaCercana + 1);
			return true;
		}


		// ACERCARSE AL BLANCO (FUN_0042d054, vslot 0x460): si la meta (+0x5e) no es la celda del blanco (vslot 0xbc), cuenta la var 0x1d
		// y, al llegar a 0, para y mete la meta al blanco (la cuenta vuelve a 50); en ambos casos la cuenta baja 1. Luego avanza (0x3dc).
		// Devuelve si hay que re-meter la meta; "cuenta" es la var 0x1d.
		public const int CuentaRemeta = 50;
		public static bool Perseguir(bool metaEsElBlanco, ref int cuenta)
		{
			if (metaEsElBlanco)
				return false;
			var remeta = cuenta == 0;
			if (remeta)
				cuenta = CuentaRemeta;
			cuenta--;
			return remeta;
		}

		// APAGAR UN FUEGO (trabajo 0x43 WaterAtak, FUN_0042ddaa, vslot 0x430; bomberos de tierra y mar): el blanco (enlace 3) debe
		// necesitar agua (su vslot 0x16c(1)); se marca (0x400). A tiro (0x168): enlace 0 = el blanco (el decompilado perdió el 2.º
		// argumento), para y +0x33 |= 2. Si no, se acerca (0x460) y, mientras avanza, suena la SIRENA (sonido 0x3a, volumen 0x14). Sin
		// blanco, sin necesidad de agua o sin poder avanzar → aborta (0x1ac).
		public enum Agua { Abortar, Apagar, AcercarseConSirena }

		// AVANZAR AL DESTINO (FUN_0042d1ef, vslot 0x458): sin destino (var 2) → falso. Con destino, la meta (+0x5e) pasa a su celda y
		// AVANZA (vslot 0x3dc, que devuelve 0 = no puede, 1 = llegó, 3 = la celda la ocupa otro, otro valor = en camino): llegó → sigue
		// si aún tiene banderas de movimiento (+0x30 & 0x130000); en camino → sigue; ocupada → sigue salvo que el OCUPANTE vaya al MISMO
		// destino (su var 2 = la mía). Si no sigue: para y borra el destino.
		public const int AvanceNoPuede = 0, AvanceLlego = 1, AvanceOcupada = 3;
		public static (bool Sigue, bool BorrarDestino) AvanzarAlDestino(bool hayDestino, int resultadoAvance, bool enMovimiento,
			bool ocupanteConMismoDestino)
		{
			if (!hayDestino)
				return (false, false);
			if (resultadoAvance != AvanceNoPuede)
			{
				if (resultadoAvance == AvanceLlego)
					return (enMovimiento, false);
				if (resultadoAvance != AvanceOcupada || !ocupanteConMismoDestino)
					return (true, false);
			}
			return (false, true);
		}

		// ACERCARSE HASTA UNA DISTANCIA (FUN_0042f169, vslot 0x464 de Ground): a una distancia (FUN_0043121b, celdas) que no pasa del
		// tope → PARA (vslot 0x39c) y devuelve falso. Si pasa: si la meta (+0x5e) no es esa celda, para y la fija; luego AVANZA (vslot
		// 0x3dc, mismos códigos que AvanzarAlDestino): llegó → falso; no puede → pide la ruta alternativa (vslot 0x490, la orden de
		// mover completa) y devuelve verdadero sea cual sea su resultado; en camino u ocupada → verdadero.
		public enum Acercamiento { Parar, Llego, Sigue, SigueRutaAlterna }
		public static Acercamiento AcercarseHasta(int tope, int distancia, bool metaEsLaCelda, System.Func<int> avanzar,
			System.Action pararYFijarMeta)
		{
			if ((byte)distancia <= tope)
				return Acercamiento.Parar;
			if (!metaEsLaCelda)
				pararYFijarMeta();
			var r = avanzar();
			if (r == AvanceNoPuede)
				return Acercamiento.SigueRutaAlterna;
			return r == AvanceLlego ? Acercamiento.Llego : Acercamiento.Sigue;
		}

		// IR CON EL GRUPO (trabajo 6 GoGroup, FUN_0042d295, vslot 0x3f0): avanza al destino (0x458); si no avanza y es CPU (0xe8) o el
		// vslot 0x47c lo pide, gira hacia su rumbo pendiente (var 0x1c) si lo tiene. Devuelve el rumbo a girar o null.
		public static int? GoGroup(bool avanza, bool cpuOSeQueda, int? rumboPendiente) =>
			!avanza && cpuOSeQueda ? rumboPendiente : null;

		// ORDEN DE DEFENDER (FUN_0042ef15, vslot 0x488): para, var 0x18 = radio, ancla (var 4) = su celda, enlace 3 = el blanco, y empuja
		// Defend (0xa) y, si no está en un grupo (enlace 0x12), antes GoBack (0x1a) para volver al ancla al terminar. Devuelve la pila de
		// trabajos a empujar, en orden.
		public const int TrabajoGoBack = 0x1a, TrabajoDefend = 0xa;
		public static int[] OrdenDefender(bool enGrupo) => enGrupo ? new[] { TrabajoDefend } : new[] { TrabajoGoBack, TrabajoDefend };

		// ORDEN DE ATACAR de tierra (FUN_00419cf0, vslot 0x2f4): con blanco, enlace 3 = el blanco y empuja Attack (8).
		public const int TrabajoAttack = 8;
		public static int? OrdenAtacarTierra(bool hayBlanco) => hayBlanco ? TrabajoAttack : null;




		// INICIO DE LA REPARACIÓN (trabajo 0x40 IniRepai, FUN_0042e63e): +0x33 |= 2. Si necesita reparación (vslot 0x16c(1)) o mejora
		// (vslot 0x90) y tiene edificio (enlace 4): el edificio +0x33 |= 4; si el edificio está libre (+0x30 & 0x8000000) lo ocupa (quita la
		// bandera y su vslot 0x100), +0x33 &= ~2, meta = celda del edificio y saca el trabajo; ocupado → espera. Si no: se detiene (0x1ac)
		// y llama a su vslot 0x3e4.
		public enum InicioReparacion { Espera, Entra, Abortar }
		public static InicioReparacion IniRepai(ref int banderas33, bool necesita, bool hayEdificio, ref int banderas33Edificio,
			ref int banderas30Edificio, System.Action ocupar)
		{
			banderas33 |= 2;
			if (!necesita || !hayEdificio)
				return InicioReparacion.Abortar;
			banderas33Edificio |= 4;
			if ((banderas30Edificio & 0x8000000) == 0)
				return InicioReparacion.Espera;
			banderas30Edificio &= unchecked((int)0xf7ffffff);
			ocupar();
			banderas33 &= 0xfd;
			return InicioReparacion.Entra;
		}

		// ATAQUE DEL PORTAAVIONES (FUN_004668f4, vslot 0x420): con blanco (enlace 3) y sin +0x30 & 0x40: a tiro (vslot 0x168) → enlace 0 =
		// blanco; si no, si hay ruta a su celda (vslot 0x29c) empuja CloseObj (7). En cualquier otro caso se detiene (0x1ac).
		public enum AtaquePortaaviones { Disparar, Acercarse, Detener }
		public static AtaquePortaaviones Portaaviones(bool hayBlanco, int banderas30, bool aTiro, System.Func<bool> rutaAlBlanco) =>
			!hayBlanco || (banderas30 & 0x40) != 0 ? AtaquePortaaviones.Detener
			: aTiro ? AtaquePortaaviones.Disparar
			: rutaAlBlanco() ? AtaquePortaaviones.Acercarse : AtaquePortaaviones.Detener;


		// BLANCO DEL PORTAAVIONES (FUN_00466966, vslot 0x48c): suelta el enlace 0; si no tiene +0x30 & 0x40: con la cuenta (+0x4f) en 0
		// busca la unidad visible más cercana a 10 (vslot 0x158, que pone la cuenta) y, si la halla, enlace 0x10 = ella y devuelve true;
		// si no, suelta el 0x10. Con cuenta > 0 la descuenta. Devuelve false salvo al hallar.
		// TICK DEL PORTAAVIONES (FUN_0046658e, vslot 0x380 del Carrier): en el estado 0x7f (vslot 0xf4) se inmoviliza (FUN_0045480a) y,
		// detenido (+0x30 sin 0x30600): con rumbo 0 corre el lanzamiento (vslot 0x31c) y termina el tick ahí; si no, suelta la ruta
		// (+0x30 &= 0xfd2fffff, FUN_0045aeed(+0x6c)), fija el rumbo meta en 0 y empieza a girar (+0x32 |= 2). Salvo al lanzar, sigue con el
		// estado 0x80 (vslot 0xf8) y el tick terrestre (FUN_0042ca59), que hace el llamador.
		public enum PasoPortaaviones { Normal, Girar, Lanzar }
		public static PasoPortaaviones TickPortaaviones(bool estado7f, System.Action inmovilizar, ref int banderas30, int rumbo,
			ref int rumboMeta, ref int banderas32, System.Action soltarRuta)
		{
			if (!estado7f)
				return PasoPortaaviones.Normal;
			inmovilizar();
			if ((banderas30 & 0x30600) != 0)
				return PasoPortaaviones.Normal;
			if (rumbo == 0)
				return PasoPortaaviones.Lanzar;
			banderas30 &= unchecked((int)0xfd2fffff);
			soltarRuta();
			rumboMeta = 0;
			banderas32 |= 2;
			return PasoPortaaviones.Girar;
		}

		public const int RadioPortaaviones = 10, EnlaceBlancoPortaaviones = 0x10;
		public static bool BlancoPortaaviones<T>(int banderas30, ref int cuenta, System.Action soltar0, BuscarConCuenta<T> buscar,
			System.Action<T> enlazar10, System.Action soltar10) where T : class
		{
			soltar0();
			if ((banderas30 & 0x40) != 0)
				return false;
			if ((byte)cuenta != 0)
			{
				cuenta = (byte)(cuenta - 1);
				return false;
			}
			var t = buscar(RadioPortaaviones, ref cuenta);
			if (t != null)
			{
				enlazar10(t);
				return true;
			}
			soltar10();
			return false;
		}

		public delegate T BuscarConCuenta<T>(int radio, ref int cuenta);


		// GIRAR A UN RUMBO (FUN_0041ac42, vslot 0x294 de las unidades): variable 0x1c = rumbo y empuja Rotate (0x46).
		public const int VariableRumbo = 0x1c, TrabajoGirar = 0x46;
		public static void OrdenGirar(int rumbo, System.Action<int, int> poner, System.Action<int> empujar)
		{
			poner(VariableRumbo, (byte)rumbo);
			empujar(TrabajoGirar);
		}




		// IR A REPARARSE a un edificio (FUN_0042e6e2): deja la selección (vslot 0x25c), +0x30 |= 2, meta (+0x5e) = celda del edificio,
		// enlace 4 = el edificio y apila AlignRep (0x44), GoRepair (0x41), IniRepai (0x40) y 1 (ir al destino), que corre primero.
		public static readonly int[] TrabajosReparar = { 0x44, 0x41, 0x40, 1 };


		// ÓRDENES QUE EMPUJAN UN TRABAJO (clase Ground): marca al blanco, enlace que lo guarda y trabajo que se empuja (vslot 0x1b8).
		//   Repostar FUN_004193d3 (0x2c8): marca 0x200, enlace 3, FuelAtak 0x27 · Apagar FUN_00419487 (0x2d8): marca 0x400, enlace 3,
		//   WaterAtak 0x43 · Llevar carga FUN_0041951d (0x2e0): enlace 3, AmmoAtak 0x45 · Escoltar FUN_00419578 (0x2e8): enlace 6, Escort 0xb.
		// Las del JUGADOR (FUN_00419408 0x2cc, FUN_0041953e 0x2e4, FUN_00419599 0x2ec) piden blanco y la unidad LISTA (0x1ac) y dan el
		// acuse de voz (0x280): 1 al repostar y al llevar carga, 0 al escoltar.
		public readonly struct OrdenTrabajo
		{
			public readonly int Marca, Enlace, Trabajo, Acuse;
			public OrdenTrabajo(int marca, int enlace, int trabajo, int acuse) { Marca = marca; Enlace = enlace; Trabajo = trabajo; Acuse = acuse; }
		}

		public static readonly OrdenTrabajo Repostar = new OrdenTrabajo(0x200, 3, 0x27, 1);
		public static readonly OrdenTrabajo Apagar = new OrdenTrabajo(0x400, 3, 0x43, -1);  // la del jugador: OrdenesVuelo.ApagarDelJugador
		public static readonly OrdenTrabajo Escoltar = new OrdenTrabajo(0, 6, 0xb, 0);

		public static bool OrdenDelJugador(bool hayBlanco, bool lista) => hayBlanco && lista;

		// IR A LA REFINERÍA (FUN_0042dfd7): el destino (+0x5e) es el punto de servicio de la refinería según el dominio de la unidad
		// — de tierra (vslot 0x2c) su vslot 0xb4, si no su 0xb8 (en plataforma, refinería y astillero la celda del objeto, vslot 0xc4 =
		// FUN_0040c6dc, también es ese punto de agua) —, la refinería queda en el enlace 9 y se apilan los trabajos 0x28
		// (en la refinería) y luego 1 (ir al destino), que es el que corre primero. La orden del JUGADOR (FUN_0042e038, vslot 0x2f0) lo
		// hace solo con refinería y la unidad LISTA (OrdenDelJugador), y da el acuse de voz 0.
		public const int EnlaceRefineria = 9, TrabajoEnRefineria = 0x28, TrabajoIrAlDestino = 1, AcuseRefineria = 0;
		public static (TPunto Destino, int[] Apila) IrARefineria<TPunto>(bool deTierra, System.Func<TPunto> puntoTierra, System.Func<TPunto> puntoAgua) =>
			(deTierra ? puntoTierra() : puntoAgua(), new[] { TrabajoEnRefineria, TrabajoIrAlDestino });

		// ¿LISTA para recibir órdenes? (FUN_0041938e, vslot 0x2d4): sin +0x30 & 4 y sin necesitar servicio (0x344).
		public static bool Lista(int banderas30, bool necesitaServicio) => (banderas30 & 4) == 0 && !necesitaServicio;


				public static bool PasoGiro(ref int rumbo, ref int espera, int destino, bool enMovimiento, bool conBlanco, int giroTabla)
		{
			if (enMovimiento || conBlanco)
				return true;
			if (espera != 0)
			{
				espera--;
				return true;
			}
			if (destino > 15 || rumbo == destino)
				return false;
			Rumbo.Paso(ref rumbo, destino);
			espera = giroTabla;
			return true;
		}

		// TRABAJO ROTATE (0x46, FUN_0041ad18, vslot 0x38c): con rumbo pendiente (var 0x1c) gira (0x388) mientras siga; si no tiene o el
		// giro terminó, borra la var 0x1c y saca el trabajo. Devuelve true si el trabajo sigue.
		public static bool Rotate(int? rumboPendiente, System.Func<int, bool> pasoGiro) =>
			rumboPendiente is int r && pasoGiro(r);

		// PUNTO EN UN CÍRCULO (FUN_00419d9b, vslot 0x2b8): el ángulo vive en la var 0x13 — la primera vez al azar 0..359, luego + 10..29
		// (azar(20) + 10), envuelto a < 360 —; devuelve la celda (x + cos(a)·r, y − sen(a)·r) con el seno entero del exe (coseno =
		// FUN_00471db0 = seno de a + 90). La envoltura de la celda (FUN_0043111c/00431140, que el exe hace dentro de FUN_00419d9b)
		// la hace quien llama (Estacionado, Avion y Unidad, con Mundo.Envolver).
		public static (int X, int Y) PuntoEnCirculo(ref int? angulo, int radio, (int X, int Y) centro, IAzar azar)
		{
			var a = angulo is int v ? v + azar.Siguiente(20) + 10 : azar.Siguiente(360);
			if ((ushort)a > 359)
				a -= 360;
			angulo = a;
			return (centro.X + Trig.Seno((short)(a + 90), radio), centro.Y - Trig.Seno((short)a, radio));
		}

		// DISPARO DE FRENTE (FUN_0041a27b, vslot 0x314; unidades sin torreta): la recarga baja 1; con blanco (enlace dado): fuera de su
		// alcance (vslot 0x308) lo suelta; si el rumbo al blanco (FUN_0041a9f8) es válido (< 16) y es EXACTAMENTE el suyo (+0x4d)
		// dispara por la boca (vslot 0x33c); si no y está quieto (+0x32 & 0x13 = 0), el casco da un paso hacia él cada "giro" ticks
		// (+0x4e; tabla 0x4b91f4).
		public enum Frontal { Nada, SoltarBlanco, Disparar }
		public static Frontal DisparoFrontal(ref int recarga, bool hayBlanco, bool enAlcance, int rumboAlBlanco, ref int rumbo,
			ref int esperaGiro, int banderas32, int giroTabla)
		{
			if (recarga != 0)
				recarga--;
			if (!hayBlanco)
				return Frontal.Nada;
			if (!enAlcance)
				return Frontal.SoltarBlanco;
			if (rumboAlBlanco >= 16)
				return Frontal.Nada;
			if (rumboAlBlanco == rumbo)
				return Frontal.Disparar;
			if ((banderas32 & 0x13) == 0)
			{
				if (esperaGiro == 0)
				{
					Rumbo.Paso(ref rumbo, rumboAlBlanco);
					esperaGiro = giroTabla;
				}
				else
					esperaGiro--;
			}
			return Frontal.Nada;
		}

		// FUERZA ENEMIGA CERCANA (FUN_00454b5f, vslot 0x13c): recorre las primeras s² celdas de la espiral (tabla 0x4c9840: s → s² − 1;
		// s = 0 → nada) alrededor de la celda y suma la FUERZA (vslot 0x10c) de cada objeto que sea UNIDAD (vslot 0x24) y esté en guerra con
		// quien pregunta (vslot 0xe0). Es la "amenaza" que la fase 7 de la IA pide con s = 8.
		public static int FuerzaEnemigaCerca<T>(int s, (int X, int Y) celda, System.Func<int, int, T> objetoEn, System.Func<T, bool> enGuerra,
			System.Func<T, bool> esUnidad, System.Func<T, int> fuerza) where T : class
		{
			var total = 0;
			var n = s * s;
			for (var i = 0; i < n && i < Terreno.Espiral.Celdas.Length; i++)
			{
				var (dx, dy) = Terreno.Espiral.Celdas[i];
				var o = objetoEn(celda.X + dx, celda.Y + dy);
				if (o != null && enGuerra(o) && esUnidad(o))
					total += fuerza(o);
			}
			return (short)total;
		}

		static void Acercar<T>(IUnidadCombate<T> u, T b) where T : class
		{
			if ((byte)u.DistMetaABlanco(b) > SaltoMeta)
			{
				u.Parar();
				u.MetaAlBlanco(b);
			}
		}

		static void Abortar<T>(IUnidadCombate<T> u) where T : class
		{
			u.Var18 = 0;
			u.Blanco = null;
			u.Parar();
			u.SacarTrabajo();
		}
	}
}
