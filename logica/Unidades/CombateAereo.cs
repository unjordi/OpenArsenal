using System;
using System.Collections.Generic;

namespace OpenArsenal.Logica.Unidades
{
	// COMBATE DEL AVIÓN EN VUELO. El bucle de ticks del juego corre a cada avión de la lista de vuelo su tick de movimiento (vslot
	// 0x380) y luego su despachador de trabajos (vslot 0x1a8); en ocio (trabajo 0, vslot 0x398) intenta ADQUIRIR un blanco (vslot
	// 0x418 = FUN_00407350), así que el avión en vuelo ataca solo, prefiriendo aviones:
	//  · su blanco del enlace 5 si está a ≤ 0xef px; si no, y sin enfriamiento (+0x4f), el AVIÓN enemigo más cercano que pueda
	//    enfrentar (vslot 0x410 = FUN_004072b0, con FUN_00406ae8 y la puntería FUN_004069fe); si no, algo EN TIERRA delante de él
	//    (vslot 0x414 = FUN_004071d8, con el avance por rumbo FUN_00405b26).
	//  · El ataque (vslot 0x2f4) pone el trabajo 0x17 si el blanco vuela (combate aéreo, vslot 0x420, que dispara el arma aire-aire
	//    de la tabla de vuelo 0x4b7680, byte +0) o 0x18 si está en tierra (pasada, vslot 0x434, que ametralla con el byte +1).
	//    Portadas aquí las reglas del duelo, su disparo y la ráfaga (Duelo, Dispara, PasoRafaga). PENDIENTE: el ocio completo (espera 250
	//    ticks y vuelve al enlace 4) y la aproximación de pasada (vslot 0x434).
	public static class CombateAereo
	{
		public const int AlcanceEnlace5 = 0xef, AlcanceAvion = 600, EnfriamientoAvion = 0x19, EnfriamientoTierra = 5, AdelantoTierra = 0x54, UltimaCeldaTierra = 80;

		// RESTAURAR EL VUELO (FUN_00405d3e, vslot 0x3e0 de Flying): el "giro" (+0x4e) y la velocidad (+0x6f) vuelven a los de su tabla de
		// unidades (0x4b91f4 / 0x4b91f1) — el duelo los cambia al igualar al perseguido —, y las banderas +0x30 quedan & 0x85feffff | 0x20000,
		// más 0x2000000 si se pide.
		public const uint MascaraRestaurar = 0x85feffff, BanderaRestaurado = 0x20000, BanderaExtra = 0x2000000;

		public static (int Giro, int Velocidad, uint Banderas) RestaurarVuelo(int giroTabla, int velocidadTabla, uint banderas, bool extra) =>
			(giroTabla, velocidadTabla, (banderas & MascaraRestaurar) | BanderaRestaurado | (extra ? BanderaExtra : 0));

		// AVANCE (FUN_00405b26): desplazamiento de d px en el rumbo (16; 0 = oeste, 4 = norte), por k. Los rumbos impares avanzan d/2
		// en el eje secundario. El original envuelve el resultado (toroide, EPIC aparte): aquí no.
		public static (int Dx, int Dy) Avance(int rumbo, int d, int k)
		{
			int dx = 0, dy = 0, m = (short)d / 2;
			switch (rumbo & 0xff)
			{
				case 0: dx = -d; break;
				case 1: dx = -d; dy = (short)d / -2; break;
				case 2: dx = -d; dy = -d; break;
				case 3: dx = (short)d / -2; dy = -d; break;
				case 4: dy = -d; break;
				case 5: dx = m; dy = -d; break;
				case 6: dx = d; dy = -d; break;
				case 7: dx = d; dy = (short)d / -2; break;
				case 8: dx = d; break;
				case 9: dx = d; dy = m; break;
				case 10: dx = d; dy = d; break;
				case 11: dx = m; dy = d; break;
				case 12: dy = d; break;
				case 13: dx = (short)d / -2; dy = d; break;
				case 14: dx = -d; dy = d; break;
				case 15: dx = -d; dy = m; break;
			}

			return ((short)(k * dx), (short)(k * dy));
		}

		// PUNTERÍA ADELANTADA (FUN_004069fe): el punto al que apuntar = el blanco adelantado en SU rumbo por
		// |v|·distancia / (velocidad del proyectil − v), con v = velocidad del blanco (+0x6f), negativa si viene de frente (el rumbo
		// propio→blanco difiere del rumbo del blanco en más de 6). Devuelve también esa diferencia (0..8) como "giro".
		// velProyectil = byte +3 del arma (tabla 0x4bc3c2). NOTA DEL REMAKE [INFER-mío]: divisor 0 (imposible con la tabla) → sin adelanto.
		public static (int X, int Y, int Giro) Punteria(int bx, int by, int rumboBlanco, int velBlanco, int ax, int ay, int rumboPropio,
			int velProyectil, int distancia)
		{
			var hacia = Rumbo.DesdeDelta(bx - ax, by - ay);
			if (hacia > 0xf)
				hacia = rumboPropio;
			var giro = Math.Abs(Rumbo.Diferencia(rumboBlanco, hacia));
			var v = giro > 6 ? -velBlanco : velBlanco;
			var div = velProyectil - v;
			var adelanto = div == 0 ? 0 : Math.Abs(v) * (distancia & 0xffff) / div;
			var (dx, dy) = Avance(rumboBlanco, adelanto, 1);
			return (bx + dx, by + dy, giro);
		}


		// AVIÓN MÁS CERCANO (FUN_004072b0): entre los aviones en vuelo que no traen +0x33 & 0x40, enemigos y enfrentables, el de menor
		// distancia de puntería por debajo de 600. enfrentar(t) → (sí/no, distancia). Sin ninguno: enfriamiento = 0x19.
		public static T ElegirAvion<T>(IEnumerable<T> enVuelo, Func<T, bool> descartado, Func<T, bool> enemigo, Func<T, (bool Si, int Dist)> enfrentar,
			ref int enfriamiento) where T : class
		{
			T mejor = null;
			var d = AlcanceAvion;
			foreach (var t in enVuelo)
			{
				if (descartado(t) || !enemigo(t))
					continue;
				var (si, dist) = enfrentar(t);
				if (si && (short)dist < (short)d)
				{
					d = dist;
					mejor = t;
				}
			}

			if (mejor == null)
				enfriamiento = EnfriamientoAvion;
			return mejor;
		}

		// BLANCO EN TIERRA (FUN_004071d8): el punto 2·0x54 px delante (Avance(rumbo, 2, 0x54)) con la altura +0x73 sumada a y, en celdas;
		// recorre la espiral 0..80 (9×9) y devuelve la primera unidad enemiga ARMADA (vslot 0x8c); si no hay, la primera enemiga con
		// vslot 0x20. Sin ninguna: enfriamiento = 5.
		public static T ElegirTierra<T>(int x, int y, int rumbo, int altura, Func<int, int, T> unidadEn, Func<T, bool> enemigo, Func<T, bool> armada,
			Func<T, bool> otra, ref int enfriamiento) where T : class
		{
			var (dx, dy) = Avance(rumbo, 2, AdelantoTierra);
			int cx = (short)(x + dx) / 24, cy = (altura + (short)(y + dy)) / 24;
			T reserva = null;
			for (var i = 0; i <= UltimaCeldaTierra; i++)
			{
				var (ox, oy) = Terreno.Espiral.Celdas[i];
				var u = unidadEn(cx + ox, cy + oy);
				if (u == null || !enemigo(u))
					continue;
				if (armada(u))
					return u;
				if (reserva == null && otra(u))
					reserva = u;
			}

			if (reserva == null)
				enfriamiento = EnfriamientoTierra;
			return reserva;
		}

		// ADQUIRIR (FUN_00407350): el blanco del enlace 5 a ≤ 0xef px; si no, sin enfriamiento, avión (0x410) y luego tierra (0x414).
		// null = nada que atacar (el llamador sigue con su ocio). La voz 0x4b (blanco armado y en vuelo a < 0x168 px) la emite el adaptador.
		public static T Adquirir<T>(T enlace5, Func<T, int> distancia, int enfriamiento, Func<T> avion, Func<T> tierra) where T : class
		{
			if (enlace5 != null && (ushort)distancia(enlace5) <= AlcanceEnlace5)
				return enlace5;
			if (enfriamiento != 0)
				return null;
			return avion() ?? tierra();
		}

		// DUELO (trabajo 0x17, vslot 0x420 = FUN_00406bab), una vez por celda nueva y sin espera pendiente (var 0x1d). La velocidad se REPONE
		// a la de su tipo (tabla +0xf) en cada llamada; tras maniobrar y quizá disparar (Dispara), por la distancia en px al blanco:
		//  · d ≥ 169 → sigue y espera 6;
		//  · 20 ≤ d y desvío (Rumbo.Desvio) < 5 → sigue sin espera; a d ≤ 71, si es más rápido que el blanco, baja 1 (iguala al perseguido);
		//  · si no (encima del blanco o desviado) → ROMPE el ataque (+0x32 &= ~0x10) y espera giro (tabla +0x12) · 8.
		public const int DueloLejos = 0xa9, DueloEncima = 0x14, DueloCerca = 0x47, DueloDesvioMax = 5, DueloEsperaLejos = 6, DueloEsperaPorGiro = 8;


		public readonly struct PasoDuelo
		{
			public readonly bool Persigue;   // +0x32 & 0x10
			public readonly int Espera;      // var 0x1d
			public readonly int Velocidad;   // +0x6f
			public PasoDuelo(bool persigue, int espera, int velocidad) { Persigue = persigue; Espera = espera; Velocidad = velocidad; }
		}

		public static PasoDuelo Duelo(int distancia, int desvio, int velocidadTipo, int velocidadBlanco, int giro)
		{
			if (distancia >= DueloLejos)
				return new PasoDuelo(true, DueloEsperaLejos, velocidadTipo);
			if (distancia > DueloEncima - 1 && desvio < DueloDesvioMax)
				return new PasoDuelo(true, 0, distancia <= DueloCerca && velocidadTipo > velocidadBlanco ? velocidadTipo - 1 : velocidadTipo);
			return new PasoDuelo(false, giro * DueloEsperaPorGiro, velocidadTipo);
		}

		// DISPARO DEL DUELO (vslot 0x3fc = FUN_00406b4a): con arma aérea (tabla de vuelo +0), solo si la distancia al punto de mira ≤ alcance
		// del arma · 24 px y el rumbo del avión es EXACTAMENTE el rumbo hacia ese punto (Rumbo.DesdeDelta).
		public static bool Dispara(int arma, int distancia, int alcanceCeldas, int rumbo, int rumboAlPunto) =>
			arma != 0 && distancia <= alcanceCeldas * 24 && rumbo == rumboAlPunto;

		// RÁFAGA de ametrallamiento (trabajo 8, vslot 0x424 = FUN_00406cde): contador de pasada +0x6c; con 2 ≤ contador < 7 y el
		// enfriamiento +0x54 en 0 dispara (enfriamiento 3) el arma de ametrallamiento con una dispersión LATERAL de
		// ((contador − 3)·2 − e/3)·10 px (e = espera de giro del momento, byte +0x4e), rotada por el rumbo (~FUN_00405028). Contador ≥ 7 → la pasada termina (siguiente trabajo).
		public const int RafagaFin = 7;

		public enum Rafaga { Espera, Dispara, Termina }

		public static Rafaga PasoRafaga(int contador, int enfriamiento) =>
			contador >= RafagaFin ? Rafaga.Termina : enfriamiento == 0 && contador > 1 ? Rafaga.Dispara : Rafaga.Espera;

	}
}
