using System;
using System.Collections.Generic;
using OpenArsenal.Logica.Unidades;

namespace OpenArsenal.Motor.Unidades
{
	// Combate de la unidad de tierra: daño recibido, agresor, defensa, ataque y munición.
	public sealed partial class Unidad
	{
		/// <summary>Lo que dispara el golpe fuera de la unidad (presentación, puntuación, muerte, diplomacia), en el orden del exe.</summary>
		public sealed class EfectosGolpe
		{
			public Func<Unidad, IAtacante, bool> Guerra = (_, _) => false;      // vslot 0xe0 (FUN_00454759): ¿en guerra?
			public Action<IAtacante, int, string[]> Voz = (_, _, _) => { };     // vslot 0x27c(id, conjunto): 10 = dolor (0x270), 0x4b = derribó (0x26c)
			public Action<Unidad, IAtacante> Puntuacion = (_, _) => { };        // FUN_004628d2(atacante, 5, tipo, posición, dueño víctima)
			public Action<Unidad> Morir = _ => { };                             // vslot 0x244(1)
		}

		/// <summary>GOLPE recibido (vslot 0x178 = FUN_00419724), con el daño del arma y el atacante (o null). Con vida y fuera del editor: daño
		/// efectivo por blindaje y nivel defensivo (0x350); si no la mata, resta, suma XP defensiva (0x378) y, si baja de la mitad de su vida
		/// máxima (o de la cuarta parte, si ya estaba bajo la mitad sin llegar al cuarto), voz de dolor 10; si la mata, el atacante puntúa y dice
		/// 0x4b, la vida queda en 0 y muere (0x244). Con atacante en guerra: XP ofensiva del atacante = fuerza de la víctima (0x110, ya con su
		/// <summary>+0x44: partes animadas de la unidad (0x220 = FUN_00455c07 crea, 0x224 = FUN_00455c33 busca, 0x228 = FUN_00455c4d quita);
		/// el bucle de objetos (FUN_0041c084) las anima (FUN_00446280) entre la 0x380 y la 0x1a8.</summary>
		public readonly List<Efectos.Efecto> Partes = new();

		/// <summary>0x31c del portaaviones = FUN_004665f5 (el lanzamiento) y su despegue 0x498; los da la partida.</summary>
		public Action<Unidad> Lanzamiento = _ => { };

		/// <summary>vslot 0x348 = FUN_0041963c (la misma en los 54 tipos): el aviso de ataque al dueño (lo da la partida).</summary>
		public Action<Unidad, IAtacante> Reportar = (_, _) => { };
		/// <summary>Nació de la fábrica con el id de otro objeto (el posado que sale de un avión al posarse): al guardar no hereda lo que dibujó el objeto del archivo.</summary>
		public bool ObjetoNuevo;

		/// XP nueva) × daño / 100 (0x374), anotación del agresor (0x174 = FUN_00454dda) y reporte (0x348).</summary>
		public void Golpe(int danio, IAtacante atacante, EfectosGolpe e)
		{
			if (Vida == 0)
				return;
			Xp.Mejorada = ((int)Movil.Banderas & 0x8000) != 0;
			var ef = Xp.DanioEfectivo(danio);   // 0x350 = FUN_004196ee
			if (ef <= 0)
				return;
			var vida = (ushort)Vida;
			if (ef < vida)
			{
				var max = (ushort)VidaMax;
				var umbral = max >> 1;
				if (vida < umbral && vida < max >> 2)
					umbral = 0;
				else if (vida < umbral)
					umbral = max >> 2;
				Vida = (ushort)(vida - ef);
				Xp.SumarDef(ef);   // 0x378 = FUN_0041994e (Logica.Unidades.Experiencia.SumarDef)
				if (Vida < umbral)
					e.Voz(this, 10, Datos.Voces.Danio[Tipo]);   // 0x270 = FUN_00418d33
			}
			else
			{
				if (atacante != null)
				{
					e.Puntuacion(this, atacante);
					e.Voz(atacante, 0x4b, Datos.Voces.Accion[atacante.Tipo]);   // 0x26c del atacante = FUN_00418d1e
				}

				Vida = 0;
				e.Morir(this);
			}

			if (atacante == null || !e.Guerra(this, atacante))
				return;
			atacante.Xp.Mejorada = (atacante.Banderas30 & 0x8000) != 0;   // 0x374 lee +0x30 & 0x8000 del atacante
			atacante.Xp.SumarOf(Xp.Fuerza * ef / 100);
			AnotarAgresor(atacante);
			if (Tipo is 21 or 44)   // 0x174 del submarino (21 a flote, 44 sumergido) = FUN_0047011a: además +0x33 |= 0x20
				Movil.Banderas |= (Movil.Estado)0x20000000;
			Reportar(this, atacante);   // vslot 0x348 = FUN_0041963c en TODOS los tipos, sea cual sea su golpe
		}

		/// <summary>Rol del enlace en que FUN_00454dda anota a un agresor de ese tipo: 5 de tierra (vslot 0x28), 0x17 aéreo (0x38), 0x18 el
		/// resto.</summary>
		public static int RolAgresor(int tipo) => tipo < 44 ? 5 : tipo >= 45 ? 0x17 : 0x18;

		// vslot 0x174 = FUN_00454dda: el agresor queda en el enlace 5 (si es de tierra, vslot 0x28), 0x17 (aéreo, 0x38) o 0x18; si ya había
		// uno en ese enlace, solo si el nuevo está más cerca (distancia en celdas desde esta unidad)
		void AnotarAgresor(IAtacante a)
		{
			var rol = RolAgresor(a.Tipo);
			if (Trabajos.Enlace<object>(rol) is { } actual && Movil.Mundo is { } mundo)   // el anotado puede ser un Movil, un Quieto, un edificio o un atacante
			{
				int c = Movil.Celda, ca = actual is IAtacante ia ? ia.CeldaAtacante : CeldaDe(actual), cn = a.CeldaAtacante;
				if ((byte)mundo.Distancia(c & 0xff, c >> 8, ca & 0xff, ca >> 8) <= (byte)mundo.Distancia(c & 0xff, c >> 8, cn & 0xff, cn >> 8))
					return;
			}

			Trabajos.Enlazar(rol, a);
		}

		/// <summary>vslot 0x1ac: el bulldozer (FUN_0041068e) primero deshace su obra (<see cref="AbortarObra"/>); luego, en todas, el TskAbort.</summary>
		// 0x420 del portaaviones = FUN_004668f4 (trabajo 0x1c, el que empuja la orden sobre un objeto 0x2a0 = FUN_00418fcd con el enlace 3):
		// con blanco (enlace 3) y sin +0x30 & 0x40, a tiro (0x168) → enlace 0 = el blanco; si no, con tramo hacia su celda (0x29c) empuja
		// CloseObj (7); en otro caso 0x1ac (Logica.Unidades.TrabajosCombate.Portaaviones)
		void AtaquePortaaviones()
		{
			var b = Trabajos.Enlace<object>(3);
			switch (Logica.Unidades.TrabajosCombate.Portaaviones(b != null, (int)Movil.Banderas, b != null && ATiro(this, b), () => Movil.Mover(CeldaObjeto(b))))
			{
				case Logica.Unidades.TrabajosCombate.AtaquePortaaviones.Disparar:
					Trabajos.Enlazar(0, b);
					break;
				case Logica.Unidades.TrabajosCombate.AtaquePortaaviones.Acercarse:
					Trabajos.Empujar(7);
					break;
				default:
					Abortar();
					break;
			}
		}

		// 0x484 = FUN_0042eabc(salida, radio), con la salida en null: el enlace 0 si está armado; si no, el 5 si 0x310 lo acepta y está a tiro
		// por ruta (FUN_0045c700); si no, suelta el 5 y devuelve el enlace 0 tal como esté (armado o no, o null)
		object Buscar(int radio)
		{
			if (Tipo is 21 or 44)
				return BuscarSubmarino(radio);
			if (Tipo == 22 && Trabajos.Enlace<object>(0x18) is { } s)   // 0x484 del destructor = FUN_00468375: primero el del sonar con ruta
			{
				if (CostoRuta(0x16, Movil.Celda, CeldaDe(s), (short)(radio * 2)))
					return s;
				Trabajos.Desenlazar(0x18);
			}

			var e0 = Trabajos.Enlace<object>(0);
			if (e0 != null && ArmadoDe(e0))
				return e0;
			if (Trabajos.Enlace<object>(5) is { } e5 && AceptaEnlace5(e5, radio))
				return e5;
			Trabajos.Desenlazar(5);
			return e0;
		}

		/// <summary>0x488 = FUN_0042ef15(blanco, radio): para, var 0x18 = radio, ancla (var 4) = su celda, enlaces 3 y 5 = el blanco, y
		/// empuja GoBack (si no está en un grupo, enlace 0x12) y Defend.</summary>
		void OrdenDefender(object blanco, int radio)
		{
			Movil.Detener();
			Trabajos.Fijar(0x18, radio);
			Trabajos.Fijar(4, GroundObj.Intercambiar(Movil.Celda));
			Trabajos.Enlazar(3, blanco);
			Trabajos.Enlazar(5, blanco);
			foreach (var t in TrabajosCombate.OrdenDefender(Trabajos.Enlace<object>(0x12) != null))
				Trabajos.Empujar(t);
		}

		// Defend (trabajo 0xa, 0x410 = FUN_0042ed10). Necesita reparación: para, borra las var 0x18 y 0x1d, suelta el 3 y saca el trabajo.
		// Blanco = el enlace 3 si está armado; si no, busca con radio 1 (→ enlace 3 y paciencia var 0x1d = 50). Con blanco: si no es común,
		// nada; a tiro (0x168) → enlace 0 = él y para; si no, mientras su distancia al ancla (var 4) sea menor que el alcance del arma + la
		// var 0x18, lo persigue (meta al blanco si se alejó más de 3 de la meta +0x5e) y, si avanza, vuelve; si no, para y suelta el 3; y
		// +0x33 |= 2. Sin blanco: para, +0x33 |= 2 y gasta la paciencia (50 si no existe; a 0 queda en 0); con ella en 0, borra 0x18 y
		// 0x1d y saca el trabajo.
		void Defender()
		{
			if (NecesitaReparar())
			{
				Movil.Detener();
				Trabajos.Borrar(0x18);
				Trabajos.Borrar(0x1d);
				Trabajos.Desenlazar(3);
				Trabajos.Sacar();
				return;
			}

			var b = Trabajos.Enlace<object>(3);
			if (b == null || !ArmadoDe(b))
			{
				b = Buscar(1);
				if (b != null)
				{
					Trabajos.Enlazar(3, b);
					Trabajos.Fijar(0x1d, TrabajosCombate.PacienciaDefensa);
				}
			}

			if (b != null)
			{
				if (!TerrestreDe(b))
					return;
				if (ATiro(this, b))
				{
					Trabajos.Enlazar(0, b);
					Movil.Detener();
				}
				else
				{
					var celda = CeldaDe(b);
					var ancla = GroundObj.Intercambiar(Trabajos.Leer(4));
					var mundo = Movil.Mundo;
					if ((byte)mundo.Distancia(celda & 0xff, celda >> 8, ancla & 0xff, ancla >> 8) <
					    (ushort)(Datos.Armas.Alcance[ArmaActual] + (short)Trabajos.Leer(0x18)))
					{
						if ((byte)mundo.Distancia(Movil.Destino & 0xff, Movil.Destino >> 8, celda & 0xff, celda >> 8) > TrabajosCombate.SaltoMeta)
						{
							Movil.Detener();
							Movil.Destino = celda;
						}

						if (Movil.Seguir() != Movil.Seguimiento.Fallo)
							return;
					}

					Movil.Detener();
					Trabajos.Desenlazar(3);
				}

				Movil.Banderas |= Movil.Estado.Ocioso;
				return;
			}

			Movil.Detener();
			Movil.Banderas |= Movil.Estado.Ocioso;
			var paciencia = Trabajos.TryLeer(0x1d, out var v) ? v : TrabajosCombate.PacienciaDefensa;
			if ((short)paciencia != 0)
			{
				Trabajos.Fijar(0x1d, paciencia - 1);
				return;
			}

			Trabajos.Borrar(0x18);
			Trabajos.Borrar(0x1d);
			Trabajos.Sacar();
		}

		// Attack (trabajo 8, 0x40c = FUN_0042eb5c; tipos 0–21, 23–26, 28–38 y 44). Necesita reparación (0x344) → aborta. La CPU (0xe8): con el
		// enlace 3 vacío o desarmado busca (0x484) con el radio de la var 0x18 (→ enlace 3; sin hallar, sin blanco pero el 3 queda); con
		// blanco y grupo (0x12), si la distancia de su celda al punto 5 del grupo (+0x82) pasa de 2 · var 0x18, suelta el 3, para y la meta
		// (+0x5e) es ese punto. Sin blanco: var 0x18 = 5 y el trabajo pasa a CloseGoal (0x47). Con blanco común (0x28): a tiro (0x168) para,
		// enlace 0 = él y +0x33 |= 2; si no, si la meta quedó a más de 3 de él, para y meta = su celda; avanza (0x3dc) y, si puede, sigue.
		// Si no avanza o el blanco no es común, aborta: borra la var 0x18, suelta el 3, para y saca el trabajo. Logica.TrabajosCombate.Attack
		// pone la var 0x18 en 0 en vez de borrarla: el Motor lleva la del exe.
		// 0x40c del destructor (22) = FUN_004682e3: con un sumergido (0x3c) en el enlace 3, para y empuja la persecución (9); si no, éste.
		void Atacar()
		{
			if (Tipo == 22 && Trabajos.Enlace<object>(3) is { } s && Sumergido(s))
			{
				Movil.Detener();
				Trabajos.Empujar(Destructor.TrabajoPersecucion);
				return;
			}

			var b = Trabajos.Enlace<object>(3);
			if (!NecesitaReparar())
			{
				if (EsCpu())
				{
					var radio = Trabajos.Leer(0x18) & 0xffff;
					if (b == null || !ArmadoDe(b))
					{
						b = Buscar(radio);
						if (b != null)
							Trabajos.Enlazar(3, b);
					}

					if (b != null && Trabajos.Enlace<object>(0x12) is Edificio g && radio * 2 < DistanciaCeldas(Movil.Celda, g.Puntos[5]))
					{
						b = null;
						Trabajos.Desenlazar(3);
						Movil.Detener();
						Movil.Destino = g.Puntos[5];
					}
				}

				if (b == null)
				{
					Trabajos.Fijar(0x18, TrabajosCombate.RadioVuelta);
					Trabajos.Reemplazar(0x47);
					return;
				}

				if (TerrestreDe(b))
				{
					if (ATiro(this, b))
					{
						Movil.Detener();
						Trabajos.Enlazar(0, b);
						Movil.Banderas |= Movil.Estado.Ocioso;
						return;
					}

					var celda = CeldaDe(b);
					if (DistanciaCeldas(Movil.Destino, celda) > TrabajosCombate.SaltoMeta)
					{
						Movil.Detener();
						Movil.Destino = celda;
					}

					if (Movil.Seguir() != Movil.Seguimiento.Fallo)
						return;
				}
			}

			Trabajos.Borrar(0x18);
			Trabajos.Desenlazar(3);
			Movil.Detener();
			Trabajos.Sacar();
		}

		/// <summary>AmmoAtak 0x45 (0x434 = FUN_00472ca4): con el lanzador del enlace 3 (V1 Ramp, Toxic, Air Fortress) cargado (+0x30 &amp;
		/// 0x80000) o con recarga, se le acerca (0x464 a 5) y, si no puede, queda ocioso; si no, se detiene (0x39c) y, a tiro (0x168), la
		/// partida lo carga y lo vuelve Cart (<see cref="CargarLanzador"/>); fuera de tiro va hacia él (0x29c) con CloseObj (7), o TskAbort.</summary>
		void AmmoAtak()
		{
			if (Trabajos.Enlace<object>(3) is not { } blanco)
			{
				Abortar();
				return;
			}

			if (UnidadDeEnlace(blanco) is not { } b)
			{
				AFrontera(0x472ca4);   // lanzador que no es unidad del Motor (el Air Fortress en vuelo)
				return;
			}

			if (((int)b.Movil.Banderas & 0x80000) != 0 || (short)b.Recarga != 0)
			{
				if (!AcercarseHasta(5, b.Movil.Celda))
					Movil.Banderas |= Movil.Estado.Ocioso;
				return;
			}

			Movil.Detener();
			if (ATiro(this, blanco))
			{
				CargarLanzador(this, b);
				return;
			}

			if (Movil.Mover(b.Movil.Celda))
				Trabajos.Empujar(7);
			else
				Abortar();
		}

		/// <summary>CloseObj 7 (0x3f8 = FUN_0042d0db): sin enlace 3, CloseDst (0x3f4); a tiro o con el destino +0x5e a 4 o más de él, se detiene y saca el
		/// trabajo; si no, CloseDst.</summary>
		void CloseObj()
		{
			if (Trabajos.Enlace<object>(3) is { } b && (ATiro(this, b)
				|| (byte)Movil.Mundo.Distancia(Movil.Destino & 0xff, Movil.Destino >> 8, CeldaDe(b) & 0xff, CeldaDe(b) >> 8) >= 4))   // +0x5e
			{
				Movil.Detener();
				Trabajos.Sacar();
				return;
			}

			GroundObj.CloseDst(Movil, Trabajos);
		}

		/// <summary>La carga del lanzador a tiro y el relevo del carro por un Cart; la unidad del Motor detrás de un enlace (los da la partida).</summary>
		public System.Action<Unidad, Unidad> CargarLanzador = (_, _) => { };
		public System.Func<object, Unidad> UnidadDeEnlace = _ => null;
	}
}
