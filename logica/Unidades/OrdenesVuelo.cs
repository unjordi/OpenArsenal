using System;

namespace OpenArsenal.Logica.Unidades
{
	// ÓRDENES de un avión EN VUELO (clase Flying y sus hijas) y órdenes genéricas que las usan.
	// · Atacar (FUN_004074b3, vslot 0x2f4): si hay blanco y puede atacarlo (vslot 0x310), enlace 3 = blanco y empuja AirAtak (0x17) si
	//   el blanco vuela (su 0x38) o 0x18 si no; devuelve si lo aceptó.
	// · Buscar y atacar del bombardero (FUN_00407419, vslot 0x418 de AirBomber/AirFortress): solo con carga (+0x70 ≠ 0) y +0x4f en 0;
	//   blanco en tierra (vslot 0x414), se detiene (0x1ac) y lo ataca (0x2f4).
	// · Ocio del bombardero (FUN_0040663b, vslot 0x394): si no se fue a servicio (vslot 0x41c) y vuelve a casa (+0x32 & 0x20): en su
	//   punto de casa (+0x60, +0x62) saca el trabajo; si no, sigue volando hacia él (vslot 0x3f8).
	// · Ir a un edificio, orden del jugador (FUN_00418ff0, vslot 0x2a4 de todas las unidades): con edificio, detenido (0x1ac) y aceptado
	//   por su vslot 0x2a0 → acuse de voz 0.
	// · Aterrizar en un edificio (FUN_004074ff, vslot 0x2a0 de AirBomber): +0x32 |= 0x40, enlace 4 = edificio, empuja 3 y luego WaitLand
	//   (0x16); destino del vuelo (vslot 0x3c4) = (centro px de la celda x + desplazamiento.x + (giro − 1)·velocidad − 1, centro px de la
	//   celda y + 2 + desplazamiento.y), con desplazamiento = (−198, −240) girado al rumbo 0 (DAT_004b78ae, FUN_0040519a) y giro/velocidad
	//   de la tabla de unidades (+0x12/+0x0f); el trabajo actual pasa a 0x1c.
	// · Apagar, orden del jugador (FUN_004194bc, vslot 0x2dc): con blanco y detenida, Apagar (vslot 0x2d8); con finanzas (recurso 0,
	//   vslot 0x118) < 1000 avisa 0x369 "Need money to repair" (~FUN_00442f75, 10, su celda); si no, acuse de voz 1.
	public static class OrdenesVuelo
	{

		public static (int Dx, int Dy) Desplazamiento(int rumbo, int distancia)
		{
			int d = (byte)distancia, m = d >> 1;
			return (byte)rumbo switch
			{
				0 => (-d, 0), 1 => (-d, -m), 2 => (-d, -d), 3 => (-m, -d), 4 => (0, -d), 5 => (m, -d), 6 => (d, -d), 7 => (d, -m),
				8 => (d, 0), 9 => (d, m), 10 => (d, d), 11 => (m, d), 12 => (0, d), 13 => (-m, d), 14 => (-d, d), 15 => (-d, m),
				_ => (0, 0),
			};
		}


		// SOMBRA DEL AVIÓN (FUN_0040590a, vslot 0x14 de los aviones): con altura a (+0x73, con signo) la sombra (sprite base + rumbo) va en
		// (x + a/3 + 2, y + a + a/3 + 2) con la capa 4; luego el indicador de selección (FUN_004185c7).
		public static (int Dx, int Dy) Sombra(int altura)
		{
			var a = (sbyte)altura;
			var s = a / 3 + 2;
			return (s, a + s);
		}

		public const int AirAtak = 0x17, AtaqueATierra = 0x18, WaitLand = 0x16, TrabajoAterrizar = 3, TrabajoTrasAterrizar = 0x1c;

		public const short DesplazX = -198, DesplazY = -240;

		public const int FinanzasMinimas = 1000;

		public static bool Atacar(bool hayBlanco, bool puedeAtacar, bool blancoEnVuelo, Action enlazar, Action<int> empujar)
		{
			if (!hayBlanco || !puedeAtacar)
				return false;
			enlazar();
			empujar(blancoEnVuelo ? AirAtak : AtaqueATierra);
			return true;
		}

		public static bool BuscarYAtacar<T>(int carga, int campo4f, Func<T> blancoEnTierra, Func<bool> detenerse, Func<T, bool> atacar)
			where T : class
		{
			if ((byte)carga == 0 || (byte)campo4f != 0)
				return false;
			var b = blancoEnTierra();
			return b != null && detenerse() && atacar(b);
		}

		public static void Ocio(bool fueAServicio, int banderas32, bool enCasa, Action sacar, Action volarACasa)
		{
			if (fueAServicio || (banderas32 & 0x20) == 0)
				return;
			if (enCasa)
				sacar();
			else
				volarACasa();
		}



		// PASADA DEL KAMIKAZE (FUN_00407ec2, vslot 0x428): sin blanco (enlace 3) vuela a su punto (+0x68, vslot 0x3cc). Con blanco: si
		// se movió (vslot 0x400 = FUN_00406db8) marca +0x32 |= 0x20 y saca el trabajo (replanifica). Si no y ya estaba marcado: modo de
		// vuelo 4 (vslot 0x3e8, picada), el trabajo pasa a 8, evento de puntuación 0xf (FUN_00462d3d) y voz 10 (vslot 0x27c).
		public enum PasoKamikaze { VolarAlPunto, Replanificar, Picada, Nada }
		public static PasoKamikaze Kamikaze(bool hayBlanco, bool blancoSeMovio, ref int banderas32)
		{
			if (!hayBlanco)
				return PasoKamikaze.VolarAlPunto;
			if (blancoSeMovio)
			{
				banderas32 |= 0x20;
				return PasoKamikaze.Replanificar;
			}
			return (banderas32 & 0x20) != 0 ? PasoKamikaze.Picada : PasoKamikaze.Nada;
		}

		public static int CentroPx(int celda) => celda * 0x18 + 0xc;

		public static (short X, short Y) DestinoAterrizaje(int celdaX, int celdaY, int giro, int velocidad)
		{
			var (dx, dy) = Trig.RotarPorRumbo(0, DesplazX, DesplazY);
			return ((short)(CentroPx(celdaX) + dx + ((byte)giro - 1) * (byte)velocidad - 1), (short)(CentroPx(celdaY + 2) + dy));
		}

		public static bool AterrizarEn(bool hayEdificio, Action marcarYEnlazar, Action<int> empujar, Action<short, short> volarA,
			Action<int> reemplazar, int celdaX, int celdaY, int giro, int velocidad)
		{
			if (!hayEdificio)
				return false;
			marcarYEnlazar();
			empujar(TrabajoAterrizar);
			empujar(WaitLand);
			var (x, y) = DestinoAterrizaje(celdaX, celdaY, giro, velocidad);
			volarA(x, y);
			reemplazar(TrabajoTrasAterrizar);
			return true;
		}


		// IR A SERVICIO del avión (FUN_00403c58, vslot 0x454): solo si necesita servicio (0x344) o mejora (0x90). Su base (enlace 4) sirve
		// si hay ruta hasta ella (FUN_0045c3f7) y es del tipo de edificio que lo atiende (su vslot 0xac); si no, el edificio propio más
		// cercano de ese tipo (FUN_0040e645). Se detiene (0x1ac) y va a repararse (FUN_0042e6e2 = TrabajosCombate.TrabajosReparar) o,
		// sin edificio, llama a su vslot 0x490. Antes baja el terreno del punto de reunión del edificio (vslot 0xc4, FUN_004329fc, comprobado en
		// el ensamblador): lo hace el adaptador con TerrenoMutable.
		public static T ServicioAvion<T>(bool necesita, bool mejora, T baseAvion, Func<T, bool> baseSirve, Func<T> masCercano)
			where T : class
		{
			if (!necesita && !mejora)
				return null;
			return baseAvion != null && baseSirve(baseAvion) ? baseAvion : masCercano();
		}

		// PATRULLA EN VUELO del Plane (FUN_00406842, vslot 0x2b4). Sin +0x33 & 0x78 y con la cuenta (+0x4f) en 0: busca la unidad visible
		// más cercana a 0x14 (vslot 0x158) y recarga la cuenta = 24 / velocidad (tabla de unidades +0xf); si es armada (0x8c) registra el
		// avistamiento (FUN_00422fa2) y, si es enemiga (su 0x48) y él tiene base (enlace 4), la ataca (vslot 0x3f0, voz 10). Si no, lo
		// mismo con el blanco en tierra (vslot 0x414). Si no, vuelve a servicio (0x41c) si hace falta. Volviendo (+0x32 & 0x20): en su
		// punto (+0x60, +0x62) arranca la ronda (variable 0x13 = AnguloRonda del rumbo si no existe, centro = su celda, vslot 0x3c0, trabajo
		// Patrol 0x34); si no, sigue volando (0x3f8).
		public static int CuentaPatrulla(int velocidad) => (byte)(0x18 / (byte)velocidad);

		public static int AnguloRonda(int rumbo)
		{
			var a = (8 - (byte)rumbo) * 0x168 / 0x10;
			return a < 0 ? a + 0x168 : a;
		}

		public enum Patrulla { Atacar, Servicio, Ronda, Volar, Nada }

		public static Patrulla PatrullaEnVuelo<T>(int banderas33, ref int cuenta, int velocidad, Func<T> buscar, Func<T> blancoEnTierra,
			Func<T, bool> armado, Func<T, bool> enemigo, bool tieneBase, Action<T> avistar, Func<bool> irAServicio, int banderas32,
			bool enSuPunto, out T blanco) where T : class
		{
			blanco = null;
			if ((banderas33 & 0x78) == 0 && (byte)cuenta == 0)
			{
				var t = buscar();
				cuenta = CuentaPatrulla(velocidad);
				bool Ataca(T c)
				{
					if (c == null || !armado(c))
						return false;
					avistar(c);
					return enemigo(c) && tieneBase;
				}
				if (Ataca(t))
				{
					blanco = t;
					return Patrulla.Atacar;
				}
				var g = blancoEnTierra();
				if (Ataca(g))
				{
					blanco = g;
					return Patrulla.Atacar;
				}
				if (irAServicio())
					return Patrulla.Servicio;
			}
			if ((banderas32 & 0x20) == 0)
				return Patrulla.Nada;
			return enSuPunto ? Patrulla.Ronda : Patrulla.Volar;
		}

		public enum Apagado { Nada, SinDinero, Acuse }

		public static Apagado ApagarDelJugador(bool hayBlanco, Func<bool> detenerse, Action apagar, int finanzas)
		{
			if (!hayBlanco || !detenerse())
				return Apagado.Nada;
			apagar();
			return (uint)finanzas < FinanzasMinimas ? Apagado.SinDinero : Apagado.Acuse;
		}
	}
}
