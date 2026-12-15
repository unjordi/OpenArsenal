using System;
using System.Collections.Generic;
using OpenArsenal.Logica.Unidades;

namespace OpenArsenal.Motor.Unidades
{
	// Ocio: qué hace la unidad sin orden (búsqueda, patrulla, espera, incendio).
	public sealed partial class Unidad
	{
		// Wait (trabajo 4, 0x234 = FUN_00455d10): con la var 0x14 en 0, la borra, saca el trabajo y +0x33 &= ~2; si no, la baja en 1 y
		// +0x33 |= 2
		void Esperar()
		{
			var v = Trabajos.Leer(0x14);
			if ((short)v == 0)
			{
				Trabajos.Borrar(0x14);
				Trabajos.Sacar();
				Movil.Banderas &= ~Movil.Estado.Ocioso;
				return;
			}

			Trabajos.Fijar(0x14, v - 1);
			Movil.Banderas |= Movil.Estado.Ocioso;
		}

		/// <summary>vslot 0x48c = FUN_0042ef96 (búsqueda) en 6–13, 22–24, 27 (y los posados); en 0–5, 14–20, 25, 28 no hace nada
		/// (FUN_004020eb).</summary>
		static bool BuscaEnOcio(int tipo) => tipo is (>= 6 and <= 13) or 22 or 23 or 24 or 27;

		/// <summary>Umbral de reparación del dueño (registro +0x3f), investigación del dueño y aviso de frontera (los da la partida).</summary>
		public System.Func<int> UmbralReparacion = () => 0;
		public System.Func<int, bool> Investigado = _ => false;
		public System.Action<int> AFrontera = _ => { };

		// ocio de GroundObj (0x398 = FUN_0042f785, por el salto FUN_004711a3 → 0x47c = FUN_0042f74e): servicio (0x454 = FUN_0042e787: necesita reparación 0x344 =
		// FUN_004195cd o puede mejorarse 0x90), búsqueda (0x48c = FUN_0042ef96 → 0x484 = FUN_0042eabc: el enlace 0 armado, o el 5 a tiro
		// por ruta) y embarque (0x470 = FUN_0042f6e1, enlace 0x12); sin nada, +0x33 |= 2.
		// Ir a servicio y el enlace 5 de la búsqueda: sin portar (frontera).
		void Ocio()
		{
			if (Tipo is 21 or 44)
			{
				OcioSubmarino();
				return;
			}

			if (IrAServicio())
				return;
			if (Carro(Tipo))   // 0x398 = FUN_004198dd → 0x480 = FUN_0042f72b: servicio y 0x470 = FUN_00419888 → 0x46c = FUN_0042f661
			{
				if (!EsperaCarro())
					Movil.Banderas |= Movil.Estado.Ocioso;
				return;
			}

			if (Tipo is 20 or 3)   // Fire Boat y Fire Engine: 0x398 = FUN_004198dd → 0x480 = FUN_0042f72b (servicio y 0x470 = FUN_00419d75: 0x498 = FUN_004733a2 y 0x46c = FUN_0042f661)
			{
				if (!BuscarIncendio() && !EsperaCarro())
					Movil.Banderas |= Movil.Estado.Ocioso;
				return;
			}

			if (Tipo is 19 or 2)   // tanquero y Gas Truck: lo mismo que el Fire Boat con su 0x498 = FUN_0047308d
			{
				if (!OcioDelTanquero() && !EsperaCarro())
					Movil.Banderas |= Movil.Estado.Ocioso;
				return;
			}

			if (Tipo == 4)   // el jeep: 0x398 = FUN_004198dd → 0x480 = FUN_0042f72b (servicio y 0x470 → 0x44c = FUN_0042f453)
			{
				if (!OcioJeep())
					Movil.Banderas |= Movil.Estado.Ocioso;
				return;
			}

			if (!OcioCola())
				Movil.Banderas |= Movil.Estado.Ocioso;
		}

		/// <summary>0x48c y 0x470 de las clases con la cola común de GroundObj (5–14, 22–24, 26, 27); verdadero si hizo algo.</summary>
		bool OcioCola() => Busqueda48c() || Embarque();   // 0x48c y 0x470 = FUN_0042f6e1

		/// <summary>vslot 0x48c por clase: FUN_00466966 (26), FUN_0047079d (21, 44), FUN_0042ef96 (6–13, 22–24, 27); nada en las demás.</summary>
		bool Busqueda48c() => Tipo switch
		{
			26 => BusquedaPortaaviones(),
			21 or 44 => BuscarSubmarino(RadioSubmarino) is { } b && DefenderSubmarino(b),
			_ => BuscaEnOcio(Tipo) && BuscarEnOcio(),
		};

		// 0x48c del portaaviones = FUN_00466966: suelta el enlace 0; con aviones (sin +0x30 & 0x40), con +0x4f en 0 el avión enemigo a 10
		// celdas (0x158 = FUN_00455384, deja la espera en +0x4f) va al enlace 0x10 (si no, lo suelta); si no, +0x4f − 1
		bool BusquedaPortaaviones()
		{
			Trabajos.Desenlazar(0);
			if (((int)Movil.Banderas & 0x40) != 0)
				return false;
			if (CuentaBarrido != 0)
			{
				CuentaBarrido = (byte)(CuentaBarrido - 1);
				return false;
			}

			var (b, espera) = BuscarAire(this, 10);
			CuentaBarrido = (byte)espera;
			if (b != null)
			{
				Trabajos.Enlazar(0x10, b);
				return true;
			}

			Trabajos.Desenlazar(0x10);
			return false;
		}

		/// <summary>vslot 0x468 por clase: FUN_0041056e (bulldozer), FUN_004734ad (3, 20), FUN_0042f30e (las demás).</summary>
		bool Seguir468(Edificio g) => Tipo switch
		{
			0 => SeguirGrupoBulldozer(g),
			3 or 20 => SeguirGrupoBombero(g),
			_ => SeguirGrupo(g),
		};

		/// <summary>0x47c = FUN_0042f74e: servicio (0x454), 0x48c y 0x470 por clase; si ninguno hizo nada, +0x33 |= 2 y verdadero. 0x454 =
		/// FUN_0042e787 (posados FUN_00403c58); 0x48c = nada (0–5, 14–20, 25, 28), FUN_0042ef96 (6–13, 22–24, 27, 29–38), FUN_0047079d (21, 44),
		/// FUN_00466966 (26); 0x470 = FUN_004105db (0), FUN_00419888 (1, 15–18), FUN_00419d75 (2, 3, 19, 20), FUN_00419946 (4, 21, 44),
		/// FUN_0042f6e1 (5–14, 22–28), FUN_00404b67 (29), FUN_00404947 (30–38).</summary>
		bool Ocio47c()
		{
			if (Estacionado(Tipo) ? ServicioEstacionado() : IrAServicio())
				return false;
			var hizo = Tipo switch
			{
				0 => OcioBulldozer(),
				1 or (>= 15 and <= 18) => EsperaCarro(),
				3 or 20 => BuscarIncendio() || EsperaCarro(),
				2 or 19 => OcioDelTanquero() || EsperaCarro(),
				4 => OcioJeep(),
				21 or 44 => BuscarSubmarino(RadioSubmarino) is { } bs ? DefenderSubmarino(bs) : OcioJeep(),
				>= 29 and <= 38 => BuscarEnOcio() || (Tipo == 29 ? OcioPlane() : OcioPosado()),
				_ => OcioCola(),
			};
			if (hizo)
				return false;
			Movil.Banderas |= Movil.Estado.Ocioso;
			return true;
		}

		/// <summary>0x48c = FUN_0042ef96: el blanco de la búsqueda a la distancia de defensa cercana → Defend.</summary>
		bool BuscarEnOcio()
		{
			if (Buscar(TrabajosCombate.RadioDefensaCercana) is not { } blanco)
				return false;
			OrdenDefender(blanco, TrabajosCombate.RadioDefensaCercana + 1);
			return true;
		}

		// 0x44c del jeep = FUN_0042f453. Humano: con +0x32 &amp; 4 (custodia) recuerda su celda en la var 4 (y 0x1d = 0) la primera vez; si se
		// alejó más de 5 de ella, vuelve (+0x5e, GoDest); sin la bandera, nada. CPU: con grupo (enlace 0x12) lo sigue (0x468) o copia su 0x1000.
		// Luego: servicio (0x454); si no, cuenta la var 0x1d desde 500 y, en 0, sin la palabra anterior 0x200 (0xf4) y con más de 4999 de
		// combustible en el campamento: si le falta combustible y no halla refinería, 0x1d = 500 y nada; si no, TskAbort conservando las
		// vars 0x13 y 4, PATRULLA (trabajo 0x34) y, si le falta combustible, va a la refinería encima.
		bool OcioJeep()
		{
			if (!EsCpu())
			{
				if (((int)Movil.Banderas & 0x40000) == 0)
					return false;
				if (!Trabajos.TryLeer(4, out var casa))
				{
					Trabajos.Fijar(4, GroundObj.Intercambiar(Movil.Celda));
					Trabajos.Fijar(0x1d, 0);
				}
				else if ((byte)Movil.Mundo.Distancia(Movil.Celda & 0xff, Movil.Celda >> 8, GroundObj.Intercambiar(casa) & 0xff,
					         GroundObj.Intercambiar(casa) >> 8) > 5)
				{
					Movil.Destino = GroundObj.Intercambiar(casa);
					Trabajos.Empujar(Trabajos.GoDest);
					return true;
				}
			}
			else if (Trabajos.Enlace<object>(0x12) is { } g)
			{
				if (g is Edificio grupo ? SeguirGrupo(grupo) : Frontera470())
					return true;
				if (g is Edificio ge && (ge.Banderas & 0x1000) != 0)
					Movil.Banderas |= (Movil.Estado)0x1000;
			}

			if (IrAServicio())
				return true;
			if (!Trabajos.TryLeer(0x1d, out var espera))
				espera = 500;
			if ((short)espera != 0)
			{
				Trabajos.Fijar(0x1d, espera - 1);
				return false;
			}

			if (Movil.Palabras.Tiene(0x200) || CombustibleDelCampamento() <= 4999)
				return false;
			Edificio refineria = null;
			if (PocoCombustible() && (refineria = BuscarRefineria(this)) == null)
			{
				Trabajos.Fijar(0x1d, 500);
				return false;
			}

			var tiene13 = Trabajos.TryLeer(0x13, out var v13);
			var tiene4 = Trabajos.TryLeer(4, out var v4);
			Abortar();
			if (tiene13 && (short)v13 != -1)
				Trabajos.Fijar(0x13, v13);
			if (tiene4 && (short)v4 != -1)
				Trabajos.Fijar(4, v4);
			Trabajos.Empujar(TrabajoPatrulla);
			if (PocoCombustible())
				IrARefineria(this, refineria ?? BuscarRefineria(this));
			return true;
		}

		const int TrabajoPatrulla = 0x34;

		// Patrol (0x2b4 = FUN_00473263, Logica.Explorador.PatrullaJeep): sin enemigo avistado (enlace 5) ni falta de combustible, avanza y, si
		// llegó o no puede (≤ 1), para y toma como meta el siguiente punto del círculo de radio 8 alrededor de la meta (0x2b8 = FUN_00419d9b,
		// ángulo en la var 0x13); con enemigo (voz) o sin combustible, para y saca el trabajo
		void Patrullar()
		{
			var r = Explorador.PatrullaJeep(Trabajos.Enlace<object>(5) != null, PocoCombustible(), () => (int)Movil.Seguir(), () => Voz(10, Datos.Voces.Accion[Tipo]));
			if (r == Explorador.Patrulla.Avanza)
				return;
			Movil.Detener();
			if (r == Explorador.Patrulla.Termina)
			{
				Trabajos.Sacar();
				return;
			}

			int? angulo = Trabajos.TryLeer(0x13, out var a) ? a : null;
			var (x, y) = TrabajosCombate.PuntoEnCirculo(ref angulo, Explorador.RadioPatrulla, (Movil.Destino & 0xff, Movil.Destino >> 8), Azar);
			Trabajos.Fijar(0x13, angulo.Value);
			var (ex, ey) = Movil.Mundo.Envolver(x, y);   // FUN_0043111c / FUN_00431140
			Movil.Destino = ex | ey << 8;
		}

		/// <summary>FUN_00431fce (la da la partida): ¿las dos celdas están en la misma zona?</summary>
		public System.Func<int, int, bool> MismaZona = (_, _) => true;

		// 0x470 = FUN_0042f6e1: con grupo (enlace 0x12) lo sigue (0x468); si no hace falta y el grupo trae +0x31 & 0x10, empuja 0x36
		/// <summary>Carros de carga especial: H Bomb 15, V2 16, V1 17 y Cart 18 (el vacío).</summary>
		public static bool Carro(int tipo) => tipo is >= 15 and <= 18;

		// 0x46c de los carros y el Fire Boat = FUN_0042f661: quita 0x1000; cuenta la variable 8 (250 si no existe) hasta 0 y entonces, con grupo (enlace
		// 0x12), lo sigue (0x468 = FUN_0042f30e) o copia su 0x1000
		bool EsperaCarro()
		{
			Movil.Banderas &= ~(Movil.Estado)0x1000;
			if (!Trabajos.TryLeer(8, out var cuenta))
				cuenta = 0xfa;
			if ((short)cuenta != 0)
			{
				Trabajos.Fijar(8, cuenta - 1);
				return false;
			}

			var enlace = Trabajos.Enlace<object>(0x12);
			if (enlace == null)
				return false;
			if (enlace is not Edificio g)
				return Frontera470();
			if (Seguir468(g))
				return true;
			if ((g.Banderas & 0x1000) != 0)
				Movil.Banderas |= (Movil.Estado)0x1000;
			return false;
		}

		/// <summary>Finanzas del campamento del dueño (0x118(0)) y ¿edificio aliado que arde en su zona? (los da la partida).</summary>
		public System.Func<int> FinanzasDelCampamento = () => 0;
		public System.Func<object, bool> EdificioArdeAliado = _ => false;

		// 0x498 del Fire Boat = FUN_004733a2 (Logica.TrabajosCombate.BuscarIncendio sobre la espiral hasta el índice 288, registro 0x4c98a8,
		// cuenta en +0x4f): si halla un edificio aliado ardiendo, se detiene (0x1ac) y le ordena apagarlo (0x2d8 = FUN_00419487).
		internal bool BuscarIncendioDeUnidad() => BuscarIncendio();

		bool BuscarIncendio()
		{
			var cuenta = (int)CuentaBarrido;
			var hallado = TrabajosCombate.BuscarIncendio(FinanzasDelCampamento(), ref cuenta, 288, i => EnEspiral(this, i), _ => true, _ => true,
				o => EdificioArdeAliado(o) ? 0x180 : 0, _ => true);
			CuentaBarrido = (byte)cuenta;
			if (hallado == null)
				return false;
			Abortar();                 // 0x1ac (devuelve siempre verdadero)
			OrdenApagar(hallado);      // 0x2d8
			return true;
		}
	}
}
