using System;
using System.Collections.Generic;
using OpenArsenal.Logica.Unidades;

namespace OpenArsenal.Motor.Unidades
{
	// Tiro de torretas, defensas y barcos de guerra: giro, recarga, blanco y disparo.
	public sealed partial class Unidad
	{
		/// <summary>vslot 0x380 de la defensa = FUN_00416ac0: tiro 0x31c (el arma fija FUN_0041a566), barrido 0x328 y el bit 0x100 en la
		/// rejilla de terreno de su celda (FUN_00430e46); antes la 0xf0 y, con +0x30 &amp; 0x684 en 0, el despacho 0x1a8 = FUN_00416b9c (con
		/// el trabajo Rotate 0x46, la 0x38c = FUN_0041ad18: Rotate()).</summary>
		void TickDefensa()
		{
			Movil.Palabras.PasarRecuento();   // 0xf0 = FUN_004547cf
			FinalDelTick();
			MarcarTerreno(Movil.Celda & 0xff, Movil.Celda >> 8, 0x100);
			if (!Congelada && ((int)Movil.Banderas & 0x684) == 0 && Trabajos.Actual == TrabajosCombate.TrabajoGirar)
				Rotate();
		}

		/// <summary>Trabajo Rotate 0x46 (vslot 0x38c = FUN_0041ad18): con la variable 0x1c gira en el sitio (0x388 = FUN_0041acb0 =
		/// TrabajosCombate.PasoGiro: quieto, sin blanco en el enlace 0, un paso cada "giro" de la tabla; el Super Tank, FUN_004712c9, no gira con
		/// el enlace 0xf); al terminar o sin ella borra la 0x1c
		/// (0x1e4) y saca el trabajo (0x1bc).</summary>
		void Rotate()
		{
			int? pendiente = Trabajos.TryLeer(TrabajosCombate.VariableRumbo, out var r) ? r : null;
			var sigue = TrabajosCombate.Rotate(pendiente, PasoGiro388);
			if (sigue)
				return;
			Trabajos.Borrar(TrabajosCombate.VariableRumbo);
			Trabajos.Sacar();
		}

		/// <summary>0x388 = FUN_0041acb0 (TrabajosCombate.PasoGiro); la del Super Tank = FUN_004712c9: con blanco frontal (enlace 0xf) no gira
		/// y sigue.</summary>
		bool PasoGiro388(int destino)
		{
			if (Tipo == 12 && Trabajos.Enlace<object>(0xf) != null)
				return true;
			int rumbo = Movil.Rumbo, espera = Movil.EsperaGiro;
			var s = TrabajosCombate.PasoGiro(ref rumbo, ref espera, destino, ((int)Movil.Banderas >> 16 & 0x13) != 0,
				Trabajos.Enlace<object>(0) != null, Datos.Unidades.Giro[Tipo]);
			(Movil.Rumbo, Movil.EsperaGiro) = (rumbo, espera);
			return s;
		}

		/// <summary>El disparo de la Flak 40 (FUN_00416bc8); lo da la partida.</summary>
		public System.Action<Unidad> DispararFlak = _ => { };

		/// <summary>FUN_00473824 (la selección del jugador, presentación): la unidad entra a un edificio; lo da la partida.</summary>
		public System.Action<Unidad> SalirDeLaSeleccion = _ => { };

		/// <summary>FUN_00430e46: ORa los bits en la palabra de terreno de la celda (envuelta); lo da la partida.</summary>
		public System.Action<int, int, int> MarcarTerreno = (_, _, _) => { };

		/// <summary>0x330 de la defensa al alinearse: 39 y 42 el arma fija (FUN_00419f96); 43 FUN_00416df4 (solo con el misil cargado, +0x32 &amp; 8 =
		/// +0x30 &amp; 0x80000, y la recarga en 0: el arma fija y lo descarga; el aviso 0x318 al blanco (AvisoMisil); la puntuación es presentación); 41 FUN_00416fac = la ráfaga
		/// 0x340 (FUN_0041a1bc) de Logica.Rafaga.Katucha con el rumbo del casco; 40 FUN_00416bc8 (DispararFlak).</summary>
		void DispararDefensa(object blanco)
		{
			switch (Tipo)
			{
				case 43:
					if (((int)Movil.Banderas & 0x80000) != 0 && (short)Recarga == 0 && Trabajos.Enlace<object>(0) is { } b)
					{
						DispararFija(this, b);
						Movil.Banderas &= ~(Movil.Estado)0x80000;
						PuntuarEvento(this, 0xe);   // FUN_00462d3d(0xe): lanzar la V1 (−100)
						AvisoMisil(b);   // FUN_00442f75(0x318, …) tras la puntuación FUN_00462d3d(0xe)
					}
					break;
				case 41:
					DispararRafaga(this, Logica.Unidades.Rafaga.Katucha, Movil.Rumbo);
					break;
				case 40:
					DispararFlak(this);   // FUN_00416bc8
					break;
				default:
					DispararFija(this, blanco);
					break;
			}
		}

		/// <summary>La ráfaga 0x340 (FUN_0041a1bc) con el blanco del enlace 0, la ráfaga dada y el rumbo de su boca; la da la partida.</summary>
		public System.Action<Unidad, Logica.Unidades.Rafaga, int> DispararRafaga = (_, _, _) => { };

		/// <summary>El disparo del arma fija (0x330 = FUN_00419f96) y la búsqueda de la artillería (0x328 = FUN_00470f82); los da la partida.</summary>
		public System.Action<Unidad, object> DispararFija = (_, _) => { };
		public System.Action<Unidad> BarrerArtilleria = _ => { };

		/// <summary>Clases cuyo tiro (0x31c) es FUN_004710ff, el de la torreta: 3, 5, 8–11, 13, 20.</summary>
		public static bool TiroDeTorreta(int tipo) => tipo is 3 or 5 or (>= 8 and <= 13) or 20;

		/// <summary>Clases cuyo barrido (0x328) es FUN_0041a627: 8–11, 13, 14, 27, el crucero 23 (su 0x4a4 = thunk FUN_00467a68) y el acorazado
		/// 24 (thunk FUN_0041ac0c).</summary>
		public static bool BarridoComun(int tipo) => tipo is (>= 8 and <= 11) or 13 or 14 or 23 or 24 or 27;

		/// <summary>Lo de los barcos de guerra que da la partida: los dos cañones (0x330: crucero FUN_00468633, acorazado FUN_00468b0a), la
		/// torreta de popa del acorazado (FUN_00468bef al disparar), ¿misil a alcance? (0x498 = FUN_00467c12), la
		/// búsqueda del misil (0x158 = FUN_00455384: el blanco y la espera nueva) y el disparo del misil (0x4ac = FUN_00468809).</summary>
		public System.Action<Unidad, object> DispararCrucero = (_, _) => { };
		public System.Action<Unidad, object> DispararPopa = (_, _) => { };
		public System.Func<Unidad, object, bool> MisilAAlcance = (_, _) => false;
		public System.Func<Unidad, (object Blanco, int Espera)> BuscarMisil = _ => (null, 0);
		public System.Func<Unidad, int, (object Blanco, int Espera)> BuscarAire = (_, _) => (null, 0);
		public System.Action<Unidad, object> DispararMisil = (_, _) => { };
		public System.Action<Unidad> SoltarCarga = _ => { };              // destructor: la carga de profundidad (arma 0x26)

		/// <summary>Lo del submarino que da la partida: el torpedo de proa (0x33c del arma 0x15 con la recarga +0x72), el barrido (candidatos,
		/// su elección FUN_0047036d, el torpedo de proa del mejorado FUN_0047026d y el sonar FUN_0047012e), el enlace 5 de su búsqueda (barco a
		/// tiro de torpedo por ruta con locomoción 0x2c), el sumergido que ocupa una celda (FUN_00470f1e) y el cambio de objeto (0x498).</summary>
		public System.Action<Unidad, object, int> DispararTorpedo = (_, _, _) => { };
		public System.Action<Unidad> BarrerSubmarino = _ => { };
		public System.Func<Unidad, object, int, bool> AceptaEnlace5Submarino = (_, _, _) => false;
		public System.Func<int, object> SumergidoEn = _ => null;
		public System.Action<Unidad> CambiarSubmarino = _ => { };

		// 0x31c del crucero y del acorazado = FUN_00467a84: la recarga (+0x54) baja 1, torreta (0x49c = FUN_00467ac8, Logica.TorretaBarco), la
		// recarga +0x74 baja 1 y 0x4a8: el lanzador de misiles del crucero (FUN_00467c33) o la torreta de popa del acorazado (FUN_00468bef)
		void TiroBarco()
		{
			if ((short)Recarga != 0)
				Recarga = (short)(Recarga - 1);
			var blanco = Trabajos.Enlace<object>(0);
			var t = new TorretaBarco { Torreta = Torreta, Casco = Movil.Rumbo, Espera = EsperaTorreta, EsperaCasco = Movil.EsperaGiro };
			var accion = t.Tick(blanco != null, blanco != null && ATiro(this, blanco), blanco != null ? RumboA(this, blanco) : Rumbo.Ninguno,
				(int)Movil.Banderas >> 16 & 0xff, Datos.Unidades.Giro[Tipo]);
			(Torreta, Movil.Rumbo, EsperaTorreta, Movil.EsperaGiro) = (t.Torreta, t.Casco, t.Espera, t.EsperaCasco);
			if (accion == TorretaBarco.Accion.SoltarBlanco)
				Trabajos.Desenlazar(0);
			else if (accion == TorretaBarco.Accion.Dispara)
				DispararCrucero(this, blanco);
			if ((byte)RecargaMisil != 0)
				RecargaMisil--;
			if (Tipo == 24)
				TorretaDePopa();
			else
				LanzadorDeMisil();
			if (Tipo == 22)
				CargaDeProfundidad();
		}

		// 0x32c = FUN_0041a69a: con la cuenta (+0x4f) en 0 la pone en 50 y, si el enlace 0 no tiene ya un blanco armado (0x8c), busca en la
		// lista de vuelo (0x158 = FUN_00455384) al alcance de su arma: la cuenta queda en la espera de la búsqueda y lo hallado va al enlace 0
		void BarridoAereo()
		{
			if (CuentaBarrido != 0)
			{
				CuentaBarrido--;
				return;
			}

			CuentaBarrido = 0x32;
			if (Trabajos.Enlace<object>(0) is { } e0 && ArmadoDe(e0))
				return;
			var (b, espera) = BuscarAire(this, Datos.Armas.Alcance[ArmaActual]);
			CuentaBarrido = espera;
			if (b != null)
				Trabajos.Enlazar(0, b);
		}

		const int SuperTankArma = 0xc, SuperTankEnlace = 0xf;

		// 0x31c del Toxic Lnchr = FUN_0047141f (Logica.LanzadorToxico): recarga, inmóvil con el lanzador arriba (FUN_0045480a: palabra 0x100
		// y +0x30 |= 0x100), sube/baja el lanzador (sprite +0x14 en cuadros de 0x10), gira el casco y, arriba y alineado, dispara (0x330 =
		// FUN_00419f96) con +0x32 &= ~8; la puntuación y el aviso de misil en camino son presentación
		void TiroToxico()
		{
			var blanco = Trabajos.Enlace<object>(0);
			int recarga = Recarga, b30 = (int)Movil.Banderas, sprite = Sprite, espera = Movil.EsperaGiro, casco = Movil.Rumbo;
			var paso = LanzadorToxico.Tick(ref recarga, ref b30, ref sprite, ref espera, ref casco, blanco != null,
				blanco != null && ATiro(this, blanco), blanco != null ? RumboA(this, blanco) : Rumbo.Ninguno, out var inmovil, out var soltar);
			if (inmovil)
			{
				Movil.Palabras.Poner(0x100);
				b30 |= 0x100;
			}

			(Recarga, Movil.Banderas, Sprite, Movil.EsperaGiro, Movil.Rumbo) = (recarga, (Movil.Estado)b30, sprite, espera, casco);
			if (soltar)
				Trabajos.Desenlazar(0);
			if (paso == LanzadorToxico.Paso.Disparar)
			{
				DispararFija(this, blanco);
				Movil.Banderas &= ~(Movil.Estado)0x80000;
				PuntuarEvento(this, 0xd);   // FUN_00462d3d(0xd): lanzar el tóxico (−500)
				AvisoMisil(blanco);   // FUN_00442f75(0x318, …) tras la puntuación FUN_00462d3d(0xd)
			}
		}

		/// <summary>Aviso del misil lanzado (V1 Ramp FUN_00416df4, Toxic FUN_0047141f): FUN_00442f75(0x318 "misil en camino", dueño del blanco,
		/// vida 0x14, celda del blanco = su 0xbc FUN_0040c3fe); lo da la partida.</summary>
		public System.Action<object> AvisoMisil = _ => { };
		/// <summary>FUN_00462d3d(cat): la unidad puntúa para su dueño; lo da la partida.</summary>
		public System.Action<Unidad, int> PuntuarEvento = (_, _) => { };

		/// <summary>Lo del super tank que da la partida: el barrido con su segunda arma (0x324(lista, 0xc, 0xf) y el respaldo del enlace 0),
		/// ¿a tiro con un arma? (0x308 = FUN_00419efb) y la 0x33c con boca, rumbo y recarga +0x74.</summary>
		public System.Action<Unidad> BarrerSuperTank = _ => { };
		public System.Func<Unidad, object, int, bool> ATiroConArma = (_, _, _) => false;
		public System.Action<Unidad, object, int, sbyte[], int> DisparoFrontal33c = (_, _, _, _, _) => { };

		// 0x314 = FUN_0041a27b(arma, boca, &recarga, enlace) = Logica.TrabajosCombate.DisparoFrontal: la recarga +0x74 baja 1; con blanco en el
		// enlace: fuera de tiro (0x308) lo suelta; con rumbo al blanco igual al casco, la 0x33c con ese rumbo; si no y está quieto, el casco
		// da un paso hacia él cada "giro" ticks (+0x4e)
		void DisparoFrontal(int arma, sbyte[] boca, int enlace)
		{
			var blanco = Trabajos.Enlace<object>(enlace);
			int recarga = (short)RecargaMisil, rumbo = Movil.Rumbo, espera = Movil.EsperaGiro;
			var r = TrabajosCombate.DisparoFrontal(ref recarga, blanco != null, blanco != null && ATiroConArma(this, blanco, arma),
				blanco != null ? RumboA(this, blanco) : Rumbo.Ninguno, ref rumbo, ref espera, (int)Movil.Banderas >> 16 & 0xff, Datos.Unidades.Giro[Tipo]);
			(RecargaMisil, Movil.Rumbo, Movil.EsperaGiro) = (recarga, rumbo, espera);
			if (r == TrabajosCombate.Frontal.SoltarBlanco)
				Trabajos.Desenlazar(enlace);
			else if (r == TrabajosCombate.Frontal.Disparar)
				DisparoFrontal33c(this, blanco, arma, boca, Movil.Rumbo);
		}

		// lo propio del 0x31c del destructor (FUN_00467ec7), tras el de los barcos: con la recarga +0x78 en 0 y un objeto en el enlace 2, a
		// menos de 2 celdas (FUN_0043121b) suelta la CARGA DE PROFUNDIDAD (SoltarCarga: arma 0x26); más lejos suelta el enlace 2. Con
		// recarga, la baja 1.
		void CargaDeProfundidad()
		{
			if ((byte)RecargaCarga != 0)
			{
				RecargaCarga--;
				return;
			}

			if (Trabajos.Enlace<object>(2) is not { } b)
				return;
			var c = CeldaDe(b);
			if ((byte)Movil.Mundo.Distancia(Movil.Celda & 0xff, Movil.Celda >> 8, c & 0xff, c >> 8) < 2)
				SoltarCarga(this);
			else
				Trabajos.Desenlazar(2);
		}

		// PERSECUCIÓN del sumergido (trabajo 9, 0x4b0 = FUN_00468139): sin blanco en el enlace 3, saca el trabajo. En SU MISMA celda
		// (FUN_0045aebb): si se mueve (+0x32 &amp; 0x13) espera; si no, enlace 2 = el blanco (la carga) y meta +0x5e = su celda + 2 × el paso del
		// tramo (+0x64/+0x65, envuelto: FUN_0043111c/FUN_00431140) y empuja GoDest. En otra celda, ruta hacia la del blanco (0x29c =
		// FUN_0042c105): si la halla empuja GoDest; si no, suelta el enlace 3 y saca el trabajo.
		void Perseguir()
		{
			if (Trabajos.Enlace<object>(3) is not { } b)
			{
				Trabajos.Sacar();
				return;
			}

			var c = CeldaDe(b);
			if (c == Movil.Celda)
			{
				if (((int)Movil.Banderas >> 16 & 0x13) != 0)
					return;
				Trabajos.Enlazar(2, b);
				var (x, y) = Movil.Mundo.Envolver((Movil.Celda & 0xff) + 2 * (sbyte)Movil.DirX, (Movil.Celda >> 8) + 2 * (sbyte)Movil.DirY);
				Movil.Destino = (byte)x | (byte)y << 8;
			}
			else if (!Movil.Mover(c))
			{
				Trabajos.Desenlazar(3);
				Trabajos.Sacar();
				return;
			}

			Trabajos.Empujar(Trabajos.GoDest);
		}

		/// <summary>Lo del destructor que da la partida: el sonar (0x4b4 = FUN_004681f2), el costo de ruta (FUN_0045c488) y ¿sumergido?
		/// (vslot 0x3c del blanco).</summary>
		public System.Action<Unidad> Sonar = _ => { };
		public System.Func<int, int, int, int, bool> CostoRuta = (_, _, _, _) => false;
		public System.Func<object, bool> Sumergido = _ => false;

		// 0x4a8 del acorazado = FUN_00468bef (Logica.TorretaPopa): torreta de popa +0x72, espera +0x73, recarga +0x74, referencia = el rumbo
		// opuesto al casco; al disparar, el arma 0xf
		void TorretaDePopa()
		{
			var blanco = Trabajos.Enlace<object>(0);
			var t = new TorretaPopa { Torreta = Lanzador, Espera = EsperaLanzador, Recarga = RecargaMisil };
			int casco = Movil.Rumbo, espera = Movil.EsperaGiro;
			var r = Datos.Armas.Registro[TorretaPopa.ArmaPopa];
			var accion = t.Tick(ref casco, ref espera, blanco != null, blanco != null && ATiro(this, blanco), blanco != null ? RumboA(this, blanco) : Rumbo.Ninguno,
				(int)Movil.Banderas >> 16 & 0xff, Datos.Unidades.Giro[Tipo], r[0xc]);
			(Lanzador, EsperaLanzador, RecargaMisil, Movil.Rumbo, Movil.EsperaGiro) = (t.Torreta, t.Espera, t.Recarga, casco, espera);
			if (accion == TorretaPopa.Accion.SoltarBlanco)
				Trabajos.Desenlazar(0);
			else if (accion == TorretaPopa.Accion.Dispara)
				DispararPopa(this, blanco);
		}

		// 0x4a8 = FUN_00467c33: con la espera (+0x73) en 0. Sin blanco del misil (enlace 1) y en movimiento (+0x32 & 3), el lanzador (+0x72)
		// vuelve a su reposo (tabla 0x4ba3ec por rumbo del casco): a menos de 2 (resta sin envolver) de golpe, si no un paso y espera 1. Con
		// blanco: fuera de alcance (0x498) lo suelta; si no, con rumbo al blanco (FUN_0041a9f8, ≠ 0xff) da un paso hacia él (espera 2) o, ya
		// alineado, dispara (0x4ac).
		void LanzadorDeMisil()
		{
			if (EsperaLanzador != 0)
			{
				EsperaLanzador--;
				return;
			}

			var reposo = (int)Datos.Barcos.ReposoLanzador[Movil.Rumbo];
			var blanco = Trabajos.Enlace<object>(1);
			if (blanco == null)
			{
				if (((int)Movil.Banderas >> 16 & 3) == 0)
					return;
				if (System.Math.Abs(reposo - Lanzador) < 2)
					Lanzador = (byte)reposo;
				else
				{
					var l = Lanzador;
					Rumbo.Paso(ref l, (byte)reposo);
					(Lanzador, EsperaLanzador) = (l, 1);
				}
			}
			else if (!MisilAAlcance(this, blanco))
				Trabajos.Desenlazar(1);
			else
			{
				var r = RumboA(this, blanco);
				if (r == Rumbo.Ninguno)
					return;
				var l = Lanzador;
				if (Rumbo.Paso(ref l, r))
					(Lanzador, EsperaLanzador) = (l, 2);
				else
					DispararMisil(this, blanco);
			}
		}

		// 0x4a0 = FUN_004679cf (Logica.Destructor.AdquirirMisil): con la espera (+0x75) en 0 y sin blanco en el enlace 1, el del enlace 0x17
		// si está a alcance de misil; si no, la búsqueda (0x158), que fija la espera; lo hallado va al enlace 1
		void AdquirirMisil()
		{
			var espera = (byte)EsperaMisil;
			int? fijada = null;
			var nuevo = Destructor.AdquirirMisil(false, ref espera, Trabajos.Enlace<object>(1), Trabajos.Enlace<object>(0x17),
				o => MisilAAlcance(this, o), () =>
				{
					var (b, e) = BuscarMisil(this);
					fijada = e;
					return b;
				});
			EsperaMisil = fijada ?? espera;
			if (nuevo != null)
				Trabajos.Enlazar(1, nuevo);
		}

		// 0x380 del portaaviones = FUN_0046658e con la palabra ANTERIOR & 0x7f: FUN_0045480a (palabra 0x100 y +0x30 |= 0x100); sin +0x30 &
		// 0x30600: con el rumbo 0 lanza (0x31c) y nada más; si no, +0x30 &= 0xfd2fffff, sin puntos de ruta (FUN_0045aeed), +0x4c = 0 y +0x32 |=
		// 2. Luego 0xf8(0x80) y el tick de tierra (FUN_0042ca59).
		void TickPortaaviones()
		{
			Movil.Palabras.Poner(0x100);
			Movil.Banderas |= (Movil.Estado)0x100;
			if (((int)Movil.Banderas & 0x30600) == 0)
			{
				if (Movil.Rumbo == 0)
				{
					Lanzamiento(this);
					return;
				}

				Movil.Banderas = (Movil.Estado)((int)Movil.Banderas & unchecked((int)0xfd2fffff) | 0x20000);
				Movil.Puntos.Clear();
				Movil.RumboDeseado = 0;
			}

			Movil.Palabras.Poner(0x80);
			Movil.Tick();
		}

		// final del tick de tierra: 0x31c FUN_004710ff = ArmaTorreta.Tick sin blanco (recarga − 1, espera de giro, la torreta vuelve al
		// casco) y 0x328 FUN_0041a627 = cada 51 ticks (cuenta +0x4f, Autoapuntado.Toca) busca candidatos (0x14c) y elige blancos (0x154).
		// Con blanco en el enlace 0 (el tiro con blanco, sin portar) la unidad queda congelada; las demás clases, sin portar.
		void FinalDelTick()
		{
			if (Congelada)
				return;
			if (Estacionado(Tipo))
			{
				BarrerEstacionado(this);   // 0x31c = FUN_00419887 no hace nada; 0x328 = FUN_004045e2
				return;
			}

			if (TiroDeTorreta(Tipo))
			{
				var blanco = Trabajos.Enlace<object>(0);
				if (blanco != null && (Disparar == null || ATiro == null))
				{
					Congelada = true;   // sin Partida que dispare (sonda sola)
					return;
				}

				int recarga = Recarga, espera = EsperaTorreta, torreta = Torreta;
				var paso = ArmaTorreta.Tick(ref recarga, ref espera, blanco != null, blanco != null && ATiro(this, blanco),
					blanco != null ? RumboA(this, blanco) : 0xff, ref torreta, Movil.Rumbo);
				(Recarga, EsperaTorreta, Torreta) = (recarga, espera, torreta);
				if (paso == ArmaTorreta.Paso.Soltar)
					Trabajos.Desenlazar(0);
				else if (paso == ArmaTorreta.Paso.Disparar)
					Disparar(this, blanco);
			}

			else if (Tipo is 22 or 23 or 24)
				TiroBarco();
			else if (Tipo == 26)
				Lanzamiento(this);   // 0x31c del portaaviones = FUN_004665f5
			else if (Tipo == 0 && (Movil.Banderas & Movil.Estado.CambioDeCelda) != 0)
				BajarTerreno(Movil.Celda & 0xff, Movil.Celda >> 8);   // 0x31c del bulldozer = FUN_0040f88d: rasura la celda que pisa

			if (Tipo == 14)
				TiroToxico();

			if (Tipo == 12)   // 0x31c del super tank = FUN_004712ed: la torreta (arriba) y el disparo frontal 0x314(0xc, boca, +0x74, 0xf)
				DisparoFrontal(SuperTankArma, Datos.Barcos.BocaSuperTank, SuperTankEnlace);

			else if (TiroFijo(Tipo))
			{
				var blanco = Trabajos.Enlace<object>(0);
				int recarga = Recarga, casco = Movil.Rumbo, espera = Movil.EsperaGiro;
				var paso = ArmaTorreta.ArmaFija(ref recarga, blanco != null, blanco != null && ATiro(this, blanco),
					blanco != null ? RumboA(this, blanco) : Rumbo.Ninguno, ref casco, (int)Movil.Banderas >> 16 & 0xff, ref espera, Datos.Unidades.Giro[Tipo]);
				(Recarga, Movil.Rumbo, Movil.EsperaGiro) = (recarga, casco, espera);
				if (paso == ArmaTorreta.PasoFija.Soltar)
					Trabajos.Desenlazar(0);
				else if (paso == ArmaTorreta.PasoFija.Disparar)
				{
					if (Defensa(Tipo))
						DispararDefensa(blanco);
					else
						DispararFija(this, blanco);
				}
			}
			else if (Tipo is 21 or 44)
				TiroSubmarino();

			if (Tipo is 21 or 44)   // 0x328 = FUN_00470569: cada 51 ticks (+0x4f), sin "quiere bajar", su barrido y el sonar
			{
				if (CuentaBarrido != 0)
					CuentaBarrido--;
				else
				{
					CuentaBarrido = 0x32;
					if (((int)Movil.Banderas & 1) != 0)
						SonidoEn(0x34, Movil.Celda, 0);
					Movil.Banderas &= (Movil.Estado)~0x20000000;
					BarrerSubmarino(this);
				}
			}
			else if (Tipo is 6 or 7)   // 0x328 = FUN_00470f82
			{
				var cuenta = CuentaBarrido;
				var busca = ArmaTorreta.BusquedaArtilleria(false, ref cuenta);
				CuentaBarrido = (byte)cuenta;
				if (busca)
					BarrerArtilleria(this);
			}
			else if (BarridoComun(Tipo))
			{
				var cuenta = CuentaBarrido;
				var busca = Autoapuntado.Toca(ref cuenta);
				CuentaBarrido = (byte)cuenta;
				if (busca)
					Barrer(this);   // todas estas clases tienen su tiro portado (el 0x31c del PT Boat 27 es vacío, FUN_00419887)
				if (Tipo == 23)
					AdquirirMisil();   // 0x328 = FUN_00467a6d: 0x4a4 (thunk de FUN_0041a627) y 0x4a0
			}
			else if (Tipo is 5 or 40)   // 0x328 = FUN_0041b381 → 0x32c = FUN_0041a69a (también la Flak)
				BarridoAereo();
			else if (Tipo is 39 or 41)   // 0x328 = FUN_0041a627, el común (Super Gun y V1 Ramp: FUN_0047b934, vacía)
			{
				var cuenta = CuentaBarrido;
				if (Autoapuntado.Toca(ref cuenta))
				{
					CuentaBarrido = (byte)cuenta;
					Barrer(this);
				}
				else
					CuentaBarrido = (byte)cuenta;
			}
			else if (Tipo == 12)   // 0x328 = FUN_00471224 (Logica.Destructor.BarridoSuperTank)
			{
				var cuenta = CuentaBarrido;
				var busca = ArmaTorreta.BusquedaArtilleria(false, ref cuenta);   // cada 51: +0x4f en 0 → 50
				CuentaBarrido = (byte)cuenta;
				if (busca)
					BarrerSuperTank(this);
			}
			else if (Tipo == 4)   // 0x328 = FUN_004731b5 (Logica.Explorador): cada 5 ticks, el primer enemigo armado del anillo 6 → enlace 5
			{
				var cuenta = CuentaBarrido;
				var toca = Explorador.Toca(ref cuenta);
				CuentaBarrido = cuenta;
				if (toca && Explorador.Avistar(i => EnEspiral(this, i), Enemigo, ArmadoDe) is { } visto)
				{
					Trabajos.Enlazar(5, visto);
					Avistar(visto);
				}
			}
			else if (Tipo == 22)   // 0x328 = FUN_00467a6d: 0x4a4 = FUN_0046828a (el común con el sonar 0x4b4 antes) y 0x4a0
			{
				var cuenta = CuentaBarrido;
				var busca = Autoapuntado.Toca(ref cuenta);
				CuentaBarrido = (byte)cuenta;
				if (busca)
				{
					Sonar(this);
					Barrer(this);
				}

				AdquirirMisil();
			}
		}

		/// <summary>Clases con torreta: vslot 0x320 = FUN_00419c93 (+0x70 = rumbo de la torreta).</summary>
		public static bool ConTorreta(int tipo) => tipo is 3 or 5 or (>= 8 and <= 13) or 20;

		/// <summary>vslot 0x320: en las clases con torreta (FUN_00419c93) +0x70 = rumbo; en los barcos de guerra 22–24 (FUN_00467ab7,
		/// Logica.TorretaPopa.Fijar) además el lanzador / la torreta de popa (+0x72) = rumbo − 8.</summary>
		public void FijarTorreta(int rumbo)
		{
			if (ConTorreta(Tipo))
				Torreta = rumbo;
			else if (Tipo is >= 22 and <= 24)
				(Torreta, Lanzador) = TorretaPopa.Fijar(rumbo);
		}
	}
}
