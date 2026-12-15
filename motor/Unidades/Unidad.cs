using System;
using System.Collections.Generic;
using OpenArsenal.Logica.Unidades;

namespace OpenArsenal.Motor.Unidades
{
	// UNIDAD DE TIERRA creada en la partida (la que entrega un edificio): su movimiento (Movil, que lleva +0x30 y las palabras), pila de
	// trabajos, vida, sprite, nombre, XP y torreta, con el offset del exe.
	public sealed partial class Unidad
	{
		public readonly int Tipo;
		/// <summary>vslot 0x8: el nombre de su clase en el exe (Datos.Clases).</summary>
		public string Clase => Datos.Clases.Unidad[Tipo];
		public uint Id;                                   // +0x2c
		public int Dueno, DuenoOriginal;                  // +0x1c, +0x1d
		public readonly Movil Movil;
		public readonly Trabajos Trabajos = new();        // +0x38, +0x3c, +0x40
		public int Vida, Sprite, Nombre, Torreta;         // +0x26, +0x14, +0x28, +0x70
		public readonly Experiencia Xp;                   // +0x1e/+0x24 ofensiva, +0x51/+0x56 defensiva

		public int Recarga, EsperaTorreta, CuentaBarrido; // +0x54, +0x71, +0x4f
		public int Lanzador, EsperaLanzador, RecargaMisil, EsperaMisil;   // barcos de guerra 22–24: +0x72, +0x73, +0x74, +0x75
		public int RecargaCarga;                                          // destructor: +0x78 (carga de profundidad)
		public int RecargaTorpedo;                                        // submarino (21/44): +0x72 (torpedo de proa); su +0x70 (contador) va en Torreta
		public byte[] Vuelo;                                              // aviones en vuelo: +0x5c…+0x73 del archivo (índice = offset − 0x5c)

		/// <summary>Detenida en una función sin portar (tiro con blanco 0x31c, barrido con candidatos 0x328): el Motor deja de correrla.</summary>
		public bool Congelada { get => congelada; set { if (value && !congelada) Infra.Contadores.Sube("Unidad.Congelada"); congelada = value; } }
		bool congelada;

		/// <summary>Barrido con candidatos (0x14c + 0x154; lo da la Partida, que tiene la rejilla): liga los blancos y dice si quedó blanco en el
		/// enlace 0.</summary>
		public System.Func<Unidad, bool> Barrer = _ => false;

		/// <summary>Tiro de la torreta con blanco (los da la Partida): ¿a tiro? (vslot 0x168 = FUN_00419e62), rumbo al blanco (FUN_0041a9f8)
		/// y disparo (0x330 → 0x33c).</summary>
		public System.Func<Unidad, object, bool> ATiro;
		public System.Func<Unidad, object, int> RumboA;
		public System.Action<Unidad, object> Disparar;

		public Unidad(int tipo, Movil movil)
		{
			Tipo = tipo;
			Movil = movil;
			Xp = new Experiencia(Datos.Unidades.BaseXp[tipo], Datos.Unidades.Blindaje[tipo]);   // base XP = vslot 0x354 = FUN_004198eb (tabla +0x11)
			movil.AlFinalDelTick = FinalDelTick;
			movil.EntrarTick = EntrarTick;
			Torreta = TorretaInicial(tipo);
		}

		/// <summary>+0x70 con que nace la clase (el constructor de la fábrica FUN_00417936): 0x28 en los aviones posados 29–38 (Aircraft
		/// FUN_0041a0fe, y por él NavyFighter FUN_0041822b, SuperFighter FUN_0041823d, Bomber FUN_0041824f…); 0 en el resto (el transporte
		/// FUN_0041a9dc lo pone en 0 tras FUN_0041a995; el carro FUN_00418211 y el Fire Engine FUN_004181ff no lo tocan).</summary>
		public static int TorretaInicial(int tipo) => tipo is >= 29 and <= 38 ? 0x28 : 0;

		/// <summary>El transporte, el portaaviones y el aerodeslizador nacen vacíos: su constructor FUN_0041a995 pone +0x30 |= 0x40.</summary>
		public static bool NaceVacio(int tipo) => tipo is 25 or 26 or 28;

		/// <summary>El CUERPO de un objeto que corre por su cuenta (el camión): comparte su Movil y su pila de trabajos y no toma el final del
		/// tick de tierra (su clase no tira ni barre).</summary>
		public Unidad(int tipo, Movil movil, Trabajos trabajos)
		{
			Tipo = tipo;
			Movil = movil;
			Trabajos = trabajos;
			Xp = new Experiencia(Datos.Unidades.BaseXp[tipo], Datos.Unidades.Blindaje[tipo]);
			movil.EntrarTick = EntrarTick;
		}

		/// <summary>Clases cuyo tiro (0x31c) es el ARMA FIJA FUN_0041a566 (gira el casco hacia el blanco y dispara con su 0x330): la artillería
		/// 6 y 7 y las defensas montadas 39–43.</summary>
		public static bool TiroFijo(int tipo) => tipo is 6 or 7 or (>= 39 and <= 43);

		/// <summary>¿Defensa montada (39–43: Battery, Flak, Rocket Batry, Super Gun, V1 Ramp)? Su 0x380 es FUN_00416ac0, no el tick de tierra.</summary>
		public static bool Defensa(int tipo) => tipo is >= 39 and <= 43;

		/// <summary>vslot 0x78 = FUN_0041a67f (solo el Air Fortress posado 36 y en vuelo 52; en el resto vale falso): +0x30 &amp; 0x80000, la bomba atómica
		/// cargada. La piden el radar (aviso del bombardero atómico) y la baja de la unidad (FUN_00418b98: aviso 0x31a).</summary>
		public static bool BombaAtomica(int tipo, uint banderas) => (tipo == 36 || tipo == 52) && (banderas & 0x80000) == 0x80000;

		/// <summary>vslot 0x8c: ¿armada? (recibe el nivel ofensivo del comandante).</summary>
		public static bool Armada(int tipo) => tipo is (>= 5 and <= 14) or (>= 21 and <= 24) or 27 or (>= 30 and <= 44) or >= 46;

		/// <summary>Clases cuyo tick de tierra (vslot 0x380) es FUN_0042ca59 = <see cref="Movil.Tick"/> (medido creando cada tipo): 0, 2–20, 22–24,
		/// 27. El camión (1) es un Camion; submarino, transporte, portaaviones y aerodeslizador tienen el suyo.</summary>
		public static bool TickDeTierra(int tipo) => tipo is 0 or (>= 2 and <= 20) or (>= 22 and <= 24) or 27;

		/// <summary>vslot 0x40: sin nombre propio (las defensas 39–43).</summary>
		public static bool SinNombre(int tipo) => tipo is >= 39 and <= 43;

		/// <summary>vslot 0x90 (FUN_004711b6, FUN_00404c54, FUN_00404c79 (TacBomber: tecnología 0x24), FUN_0046fe2a, FUN_004683fa): ¿pide la MEJORA de su clase? Sin mejorar
		/// (+0x31 &amp; 0x80) y con la investigación de la tabla hecha por su dueño.</summary>
		public static int Mejora(int tipo) => tipo switch { 9 => 0x22, 31 => 0x23, 32 => 0x24, 21 or 44 => 0x25, 23 => 0x26, _ => -1 };

		public void Abortar()
		{
			if (Tipo == 0)
				AbortarObra();
			AbortarBase();
		}

		/// <summary>TskAbort (FUN_0042f78d): detiene el movimiento (0x39c), quita las banderas 0x2, 0x1000 y 0x0e000000 y vacía
		/// trabajos, variables y enlaces salvo los que sobreviven (FUN_00455d68). Antes, el transporte y el aerodeslizador (su 0x1ac).</summary>
		void AbortarBase()
		{
			if (Tipo is 25 or 28)   // 0x1ac del transporte y el aerodeslizador = FUN_00467695: con +0x30 & 0x40000000 pone 0x80000000; &= 0xd7ffffef
			{
				var t = (int)Movil.Banderas;
				if ((t & 0x40000000) != 0)
					t |= unchecked((int)0x80000000);
				Movil.Banderas = (Movil.Estado)(t & unchecked((int)0xd7ffffef));
			}

			TskAbort();
		}

		/// <summary>FUN_0042f78d sin el 0x1ac propio del transporte (lo llaman directo su WtBoard y su descarga).</summary>
		void TskAbort()
		{
			Movil.Detener();
			var b = (int)Movil.Banderas & unchecked((int)0xf1ffeffd);
			Movil.Banderas = (Movil.Estado)b;
			Trabajos.Reiniciar((b & 0x800) != 0);
		}

		/// <summary>Muerta (+0x30 &amp; 4): en la cola de bajas, ya no corre.</summary>
		public bool Muerta => ((int)Movil.Banderas & 4) != 0;

				/// <summary>Restaura una unidad del archivo (objeto base, unidad y vehículo) sin ponerla en la rejilla.</summary>
		public static Unidad Restaurar(Mundo mundo, Ocupacion ocupacion, Archivos.Unidad a)
		{
			var u = new Unidad(a.Tipo, Movil.Restaurar(mundo, ocupacion, a, ocupar: false))
			{
				Id = a.Id, Dueno = a.Dueno, DuenoOriginal = a.DuenoOriginal, Vida = a.Vida, Sprite = a.Sprite, Nombre = a.Nombre,
				Torreta = (ConTorreta(a.Tipo) || a.Tipo is >= 22 and <= 25 or 28 or >= 29 and <= 38) && a.Propio.Length > 0 ? a.Propio[0] : 0,
				EsperaTorreta = (ConTorreta(a.Tipo) || a.Tipo is >= 22 and <= 24) && a.Propio.Length > 1 ? a.Propio[1] : 0, Recarga = a.U54,
				CuentaBarrido = a.B4c[3],
			};
			if (a.Tipo is >= 22 and <= 24 && a.Propio.Length >= 6)   // FUN_00467968: +0x70…+0x75
				(u.Lanzador, u.EsperaLanzador, u.RecargaMisil, u.EsperaMisil) = (a.Propio[2], a.Propio[3], a.Propio[4], a.Propio[5]);
			if (a.Tipo == 22 && a.Propio.Length >= 7)   // FUN_00467d1e: +0x78
				u.RecargaCarga = a.Propio[6];
			if (a.Tipo == 19 && a.Propio.Length >= 2)   // tanquero: +0x70 (u16) la carga
				u.Torreta = a.Propio[0] | a.Propio[1] << 8;
			if (a.Tipo is 21 or 44 && a.Propio.Length >= 3)   // FUN_0046fe00: +0x70 (contador) y +0x72 (u16, recarga del torpedo)
				(u.Torreta, u.RecargaTorpedo) = (a.Propio[0], (short)(a.Propio[1] | a.Propio[2] << 8));
			u.Movil.IdObjeto = a.Id;
			u.Movil.Dueno = a.Dueno;
			u.Vuelo = (byte[])a.Vuelo?.Clone();
			u.Xp.Restaurar(a.NivelDef, a.XpDef, a.NivelOf, a.XpOf);
			return u;
		}

		/// <summary>Cuadros que dibuja (vslot 0x18): el casco = base de sprite (+0x14) + rumbo (+0x4d); con torreta, ésta = base + 0x10 + su
		/// rumbo (+0x70), + 0x10 más si está mejorada (+0x30 &amp; 0x8000).</summary>
		public static (int Casco, int Torreta) Cuadros(int tipo, int sprite, int rumbo, int torreta, int banderas30) =>
			(sprite + (rumbo & 15), ConTorreta(tipo) ? sprite + 0x10 + ((banderas30 & 0x8000) != 0 ? 0x10 : 0) + (torreta & 15) : -1);

		public int VidaMax => Datos.Unidades.VidaMax[Tipo];
		public bool Adentro => ((int)Movil.Banderas & 0x80) != 0;

		/// <summary>Llegó a una función sin portar (0x3e4: ir al punto de reunión del humano).</summary>
		public int Frontera { get => frontera; set { if (value != 0 && value != frontera) Infra.Contadores.Sube("Unidad.Frontera"); frontera = value; } }
		int frontera;

		/// <summary>Bucle de objetos (FUN_0041c084): 0xf0 (pasar las palabras), 0x380 (tick de tierra) y, con +0x30 &amp; 0x684 en 0, el despacho
		/// 0x1a8 = FUN_0042f855 de las clases de <see cref="OcioDeGroundObj"/> (hoy solo el ocio: <see cref="Ocio"/>). SIN PORTAR (frontera): el 0x1a8 de las demás
		/// clases (bulldozer FUN_0041082e…) y los trabajos que no son NoJob.</summary>
		public void Tick()
		{
			if (Congelada)
				return;
			if (Defensa(Tipo))
			{
				TickDefensa();
				return;
			}

			Movil.Palabras.PasarRecuento();
			if (Tipo is 25 or 28 && ((int)Movil.Banderas >> 24 & 0xc0) != 0)
				TickRampa();                                  // 0x380 = FUN_00466add con la rampa en marcha
			else if (Tipo == 26 && (Movil.Palabras.Anterior & 0x7f) != 0)
				TickPortaaviones();                           // 0x380 = FUN_0046658e con la palabra & 0x7f: lanzando aviones
			else
			{
				if (Tipo == 26)
					Movil.Palabras.Poner(0x80);               // FUN_0046658e sin lanzamiento: 0xf8(0x80) y el tick de tierra
				Movil.Tick();
			}
			if (Estacionado(Tipo))
				TickEstacionado();
			if (Tipo == 21)
				TickAFlote();
			else if (Tipo == 44)
				TickSumergido();
			if (Partes.Count > 0)   // FUN_0041c084: la lista +0x44 (FUN_00446280) entre la 0x380 y la 0x1a8
				Efectos.Efecto.TickLista(Partes, Movil.Mundo.Ancho * 24, Movil.Mundo.Alto * 24);
			if (Congelada || ((int)Movil.Banderas & (Tipo == 44 ? 0x84 : 0x684)) != 0)   // en la lista de sumergidos el exe mira +0x30 & 0x84
				return;
			if (Estacionado(Tipo))
			{
				DespachoEstacionado();
				return;
			}

			if (Tipo == 0)
			{
				DespachoBulldozer();
				return;
			}

			if (Tipo is 25 or 28)
			{
				DespachoTransporte();
				return;
			}

			if (Tipo == 19)
			{
				DespachoTanquero();
				return;
			}

			if (!OcioDeGroundObj(Tipo))
				return;   // otro despacho u otro ocio (sin portar)
			if (Trabajos.Actual == Trabajos.NoJob)
				Ocio();                                       // 0x398
			else if (!DespacharTrabajo(Trabajos.Actual))
				AFrontera(0x1a8);
		}

		/// <summary>La vslot 0x434 (AmmoAtak) es FUN_00419887 (ret) en todas las clases menos los carros 15–18 (FUN_00472ca4), las defensas 39–43 y los aviones en vuelo 45–54.</summary>
		static bool Vslot434Vacia(int tipo) => tipo <= 14 || tipo is >= 19 and <= 38 || tipo == 44;

		/// <summary>Los trabajos de GroundObj (FUN_0042f855) portados para esta unidad; falso si el trabajo no lo está. Lo usa también el
		/// camión para lo que su despacho (FUN_00473011) no cubre.</summary>
		internal bool DespacharTrabajo(int trabajo)
		{
			switch (trabajo)
			{
				case Trabajos.GoDest: GroundObj.GoDest(Movil, Trabajos, Abortar); break;
				case 2: GroundObj.CloseDst(Movil, Trabajos); break;
				case Trabajos.GoGoal: GroundObj.IrA(Movil, Trabajos, 2); break;
				case Trabajos.GoBack: GroundObj.IrA(Movil, Trabajos, 4); break;
				case Trabajos.TskAbort: Abortar(); break;     // 0x1ac
				case Trabajos.Wait: Esperar(); break;         // 0x234
				case 0x3b:                                    // 0x45c = FUN_0042e86b: seguir la ruta del grupo (enlace 0x12); al no avanzar aborta
					if (Trabajos.Enlace<object>(0x12) is Edificio grupo)
						SeguirRutaDelGrupo(grupo);
					else
						Abortar();
					break;
				case TrabajosCombate.TrabajoDefend when Tipo == 22 && Trabajos.Enlace<object>(3) is { } b3 && Sumergido(b3):
					Movil.Detener();                              // 0x410 del destructor = FUN_0046832c: el sumergido se persigue
					Trabajos.Empujar(Destructor.TrabajoPersecucion);
					break;
				case TrabajosCombate.TrabajoDefend: Defender(); break;   // 0x410
				case TrabajosCombate.TrabajoAttack when Tipo != 27: Atacar(); break;
				case TrabajosCombate.TrabajoAttack: AtaquePtBoat(); break;   // 0x40c del PT Boat 27 = FUN_00467780 (PtBoat.cs)
				case 0x37 when Tipo == 27: AsaltoPtBoat(); break;   // 0x418 del PT Boat = FUN_00467847 (PtBoat.cs)
				case 0x47: GroundObj.CloseGoal(Movil, Trabajos, Abortar); break;   // 0x404 = FUN_0042d1a6
				case 0x38: TrabajoSinCombustible(); break;    // 0x3ec = FUN_0042df7b; 2 y 19 = FUN_00473075 (Combustible38.cs)   // 0x40c = FUN_0042eb5c (destructor: FUN_004682e3)
				case Destructor.TrabajoPersecucion when Tipo == 22: Perseguir(); break;   // 0x4b0 = FUN_00468139 (desde FUN_004683d4)
				case 0x40: IniRepai(); break;                 // FUN_0042e63e
				case 0x41: GoRepair(); break;                 // FUN_0042e563
				case 0x44: AlignRep(); break;                 // FUN_0042e4ca
				case 0x49: IrAlPuntoDeReunion(); break;       // 0x408
				case 0x37 when Tipo == 0: ObraAsalto(); break;
				case 0x37 when Tipo is not (25 or 27 or 28): AsaltoEnGrupo(); break;   // 0x418 = FUN_0042effa (Obra.cs); el PT Boat (27) tiene el suyo   // 0x418 del bulldozer = FUN_004102c8 (Obra.cs)
				case 0x36: ObraEnGrupo(); break;                 // 0x450 = FUN_0042f375 (Obra.cs; en el grupo de la IA)
				case 0x3c or 0x3d or 0x3e or 0x3f when Tipo == 0: return TrabajoToma(trabajo);   // la toma del HQ (Obra.cs; 0x474/0x478 medidos en el bulldozer)
				case TrabajoPatrulla when Tipo == 4: Patrullar(); break;   // 0x2b4
				case 0x45 when Carro(Tipo): AmmoAtak(); break;   // 0x434 = FUN_00472ca4
				case 0x45 when Vslot434Vacia(Tipo): break;       // 0x434 de las demás clases de tierra y mar y de los posados = FUN_00419887 (ret): el trabajo se queda en la pila
				case 0x0b when Tipo <= 14: break;               // FUN_0042f855 no tiene caso para el trabajo 0xb: no hace nada (lo empuja la orden 0x25, 0x2e8 = FUN_00419578)
				case 7 when Carro(Tipo) || Tipo == 26: CloseObj(); break;      // 0x3f8 = FUN_0042d0db (también la del portaaviones)
				case TrabajoPatrulla when Tipo is 21 or 44: PatrullarSubmarino(); break;   // 0x2b4 del submarino = FUN_004707d9
				case 0x1f: ReservarPlaza(); break;            // 0x41c = FUN_0042d80a (abordaje del ferry, Ferry.cs)
				case 0x1c when Tipo == 26: AtaquePortaaviones(); break;   // 0x420 del portaaviones = FUN_004668f4
				case 0x1c: IrAlMuelle(); break;               // 0x420 = FUN_0042d88c
				case 0x1e: AlinearseAlTransporte(); break;    // 0x424 = FUN_0042d8eb
				case 0x1d: EntrarAlTransporte(); break;       // 0x428 = FUN_0042d9cb
				case 0x2f: EsperarFerry(true); break;          // 0x42c(1) SetFerry1
				case 0x30: EsperarFerry(false); break;         // 0x42c(0) SetFerry2
				case 0x28: RepostarEnRefineria(this); break;   // 0x444 = FUN_0042e069 (tipos 0–38 y 44)
				case TrabajoReabastecer:                       // 0x43c = FUN_0042dfaf: el paso 0x438 sobre el enlace 3; si no sigue, TskAbort
					if (!PasoReabastecer(this, Trabajos.Enlace<object>(3)))
						Abortar();
					break;
				case TrabajoAutoabastecer:                     // 0x440 = FUN_0042df93: el paso 0x438 sobre sí misma; si no sigue, saca el trabajo
					if (!PasoReabastecer(this, this))
						Trabajos.Sacar();
					break;
				case TrabajoApagar: Apagar(); break;          // 0x430 = FUN_0042ddaa
				case TrabajosCombate.TrabajoGirar: Rotate(); break;   // 0x38c = FUN_0041ad18
				case 6: GoGroup(); break;                     // 0x3f0 = FUN_0042d295
				default: return false;
			}

			return true;
		}

		/// <summary>Lo que la unidad consulta de otros objetos (lo da la partida): su celda (+0x34), si está armado (vslot 0x8c) y si es
		/// "común" (vslot 0x28: tipos 0–43 y edificios).</summary>
		public System.Func<object, int> CeldaDe = _ => 0;
		public System.Func<object, bool> ArmadoDe = _ => false;
		public System.Func<object, bool> TerrestreDe = _ => true;

		/// <summary>El enlace 5 en la búsqueda: 0x310 lo acepta y está a tiro por ruta del arma (FUN_0045c700 → FUN_0045c580) con el radio;
		/// lo da la partida.</summary>
		public System.Func<object, int, bool> AceptaEnlace5 = (_, _) => false;

		/// <summary>Vslot 0x344 = FUN_004195cd: vida bajo el umbral de reparación del dueño.</summary>
		public bool NecesitaReparar() => Servicio.NecesitaReparacion(Vida, VidaMax, UmbralReparacion());

		/// <summary>vslot 0xb0, medida por clase: tanques 8–10 = FUN_004711a8 (mejorado: arma 9), crucero 23 = FUN_0046841f (mejorado: arma 0x18),
		/// las demás = FUN_00419e4a (la de la tabla, +0x2a).</summary>
		internal int ArmaActual => Arma(Tipo, (int)Movil.Banderas);

		// 0xb0 por clase: tanques 8–10 FUN_004711a8 (mejorado → 9), crucero mejorado 0x18; el resto, defensas 39–43 incluidas (FUN_00419e4a),
		// el arma de la tabla
		public static int Arma(int tipo, int banderas30) => tipo is 8 or 9 or 10 ? ArmaTorreta.ArmaTanque(banderas30, Datos.Unidades.Arma[tipo])
			: tipo == 23 && (banderas30 & 0x8000) != 0 ? 0x18 : Datos.Unidades.Arma[tipo];

		/// <summary>Clases con el despacho 0x1a8 = FUN_0042f855 y el ocio de GroundObj portado (0x398 → 0x47c = FUN_0042f74e con 0x454
		/// FUN_0042e787, 0x344 FUN_004195cd, 0x484 FUN_0042eabc, 0x470 FUN_0042f6e1, 0x468 FUN_0042f30e, 0x464 FUN_0042f169, 0x3dc
		/// FUN_0042cf64), medido creando cada tipo con FUN_00417936. El destructor 22 entra con su 0x1a8 = FUN_004683d4 (trabajo 9 → su
		/// persecución; lo demás, FUN_0042f855) y su 0x484 = FUN_00468375.</summary>
		public static bool OcioDeGroundObj(int tipo) => tipo is 2 or 3 or (>= 4 and <= 18) or 20 or 21 or 22 or 23 or 24 or 26 or 27 or 44;   // el 2 (Gas Truck) con el ocio del tanquero   // el 26 con su 0x48c propio; el 44 sumergido: 0x1a8 = FUN_0042f855, 0x398 = FUN_0047094b como el 21

		/// <summary>vslot 0x90: puede mejorarse (no mejorada, +0x30 &amp; 0x8000, y su tecnología investigada por el dueño).</summary>
		bool PuedeMejorar() => Mejora(Tipo) is >= 0 and var tec && ((int)Movil.Banderas & 0x8000) == 0 && Investigado(tec);

		/// <summary>CPU del dueño (vslot 0xe8) y el punto de base del campamento del dueño original (registro: tierra 0x4c83d4, agua
		/// 0x4c83d6 + dueño·0x20 = CiudadPos / CiudadPos2 del archivo); los da la partida.</summary>
		public System.Func<bool> EsCpu = () => false;
		public System.Func<bool, int> PuntoDeBase = _ => 0;

		/// <summary>FUN_0042d4f1: el mejor cruce por mar (Logica.Cruce.Mejor) desde una celda hasta otra entre las rutas navales del
		/// campamento del dueño original (DAT_004c83d0 + j·0x20); null si ninguna sirve. Lo da la partida.</summary>
		public System.Func<int, int, (int A, int B, bool Sentido)?> MejorCruce = (_, _) => null;

		/// <summary>vslot 0x2c, ¿de tierra? (medido creando cada tipo: FUN_00401f6e = 1, FUN_004020eb = 0): 0–18 y 29–43 (vehículos, aviones
		/// posados y defensas); no los barcos 19–28, el submarino 44 ni los aviones en vuelo.</summary>
		public static bool DeTierra(int tipo) => tipo is (>= 0 and <= 18) or (>= 29 and <= 43);

		/// <summary>FUN_00455e57 en la rejilla de tierra: (¿vacía, sin reserva?, el objeto o null si es una reserva); la da la partida.</summary>
		public System.Func<int, (bool Vacia, object Objeto)> EnTierra = _ => (true, null);

		int DistanciaCeldas(int a, int b) => (byte)Movil.Mundo.Distancia(a & 0xff, a >> 8, b & 0xff, b >> 8);   // FUN_0043121b
	}
}
