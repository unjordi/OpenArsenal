using System;
using System.Collections.Generic;

namespace OpenArsenal.Logica.Unidades
{
	// AUTOAPUNTADO de las unidades (vslot 0x328 = FUN_0041a627; docs/diseno-juego.md §Autoapuntado): cada 51 ticks junta candidatos
	// (FUN_00454f5e) y elige los blancos de sus cuatro enlaces (FUN_00455153): 0 = arma principal, 5 = tierra, 0x17 y 0x18.
	public static class Autoapuntado
	{
		public const int Recarga = 50;       // contador +0x4f: en 0 busca y vuelve a 50 → una búsqueda cada 51 ticks
		public const int RadioSecundario = 360;  // px de los enlaces 5 / 0x17 / 0x18

		// radio del enlace 0: alcance del arma (tabla de armas +10, en celdas) · 24 + 12 px
		public static int RadioArma(int alcanceCeldas) => alcanceCeldas * 24 + 12;

		// BLANCO EN UN RADIO DE ESPIRAL (FUN_0045542c, vslot 0x15c): fuera del editor recorre la espiral 1..n alrededor de la celda dada (n =
		// celdas del radio, tabla 0x4c9848 + radio·12) y, entre los objetos con los que está en guerra (vslot 0xe0): una UNIDAD armada (0x8c)
		// con +0x30 & 0x4100 o sin +0x30 & 0x30000 se devuelve EN EL ACTO; un EDIFICIO atacable (vslot 0x20) se guarda si está estrictamente
		// más cerca (Chebyshev desde su celda) que el guardado. Devuelve el edificio guardado o null.
		public static T BlancoEnRadio<T>(bool editor, int celdas, Func<int, T> objetoEnIndice, Func<T, bool> enGuerra, Func<T, bool> esUnidad,
			Func<T, bool> armado, Func<T, int> banderas30, Func<T, bool> atacable, Func<T, int> distancia) where T : class
		{
			if (editor)
				return null;
			T mejor = null;
			for (var i = 1; i <= (short)celdas; i++)
			{
				var o = objetoEnIndice(i);
				if (o == null || !enGuerra(o))
					continue;
				if (esUnidad(o))
				{
					if (armado(o) && ((banderas30(o) & 0x4100) != 0 || (banderas30(o) & 0x30000) == 0))
						return o;
				}
				else if (atacable(o) && (mejor == null || (byte)distancia(o) < (byte)distancia(mejor)))
					mejor = o;
			}

			return mejor;
		}

		// FUN_0041a627: ¿busca este tick? (avanza el contador)
		public static bool Toca(ref int contador)
		{
			if (contador != 0) { contador--; return false; }
			contador = Recarga;
			return true;
		}

		// FUN_00454f5e: `objetos` = lo que hay en cada celda de la espiral de radio visión (sin la celda propia), en su orden. Enemigo y
		// blanco directo (vslot 0x20; no casa/HQ/plataforma/mina) → candidato; no enemigo → sus blancos de los enlaces 5/0x17/0x18 que
		// sean enemigos. Sin repetidos, en orden de aparición.
		public static List<T> Candidatos<T>(IEnumerable<T> objetos, Func<T, bool> enemigo, Func<T, bool> blancoDirecto,
			Func<T, IEnumerable<T>> enlacesCompartidos) where T : class
		{
			var l = new List<T>();
			void Sumar(T x) { if (!l.Contains(x)) l.Add(x); }
			foreach (var o in objetos)
			{
				if (o == null)
					continue;
				if (!enemigo(o))
				{
					foreach (var b in enlacesCompartidos(o))
						if (b != null && enemigo(b))
							Sumar(b);
				}
				else if (blancoDirecto(o))
					Sumar(o);
			}

			return l;
		}

		public sealed class Predicados<T>
		{
			public Func<T, int> Distancia;   // Chebyshev en px desde la unidad (~FUN_004313d7)
			public Func<T, bool> Armado;     // vslot 0x8c
			public Func<T, bool> Unidad;     // vslot 0x24 (falso en edificios)
			public Func<T, bool> Comun = _ => true;      // vslot 0x28
			public Func<T, bool> Enlace17 = _ => false;  // vslot 0x38
			public Func<T, bool> Enlace18 = _ => false;  // vslot 0x3c
		}

		// FUN_00455153: blancos nuevos de los enlaces (0, 5, 0x17, 0x18) a partir de los actuales y los candidatos
		public static (T E0, T E5, T E17, T E18) Elegir<T>(List<T> candidatos, (T E0, T E5, T E17, T E18) actuales, int radioArma,
			Predicados<T> p) where T : class
		{
			var tope0 = radioArma;
			int tope5 = RadioSecundario, tope17 = RadioSecundario, tope18 = RadioSecundario;
			var e0 = Conservar(actuales.E0, ref tope0, p);
			var e5 = Conservar(actuales.E5, ref tope5, p);
			var e17 = Conservar(actuales.E17, ref tope17, p);
			var e18 = Conservar(actuales.E18, ref tope18, p);
			int topeUnidad = radioArma, topeEdificio = radioArma;
			T unidadDesarmada = null, edificio = null;
			foreach (var c in candidatos)
			{
				var d = p.Distancia(c);
				if (!p.Comun(c))
				{
					if (p.Enlace17(c)) { if (d < tope17) { tope17 = d; e17 = c; } }
					else if (p.Enlace18(c) && d < tope18) { tope18 = d; e18 = c; }
					continue;
				}

				var armado = p.Armado(c);
				if (d < tope5 && (armado || e5 == null || !p.Armado(e5)))
				{
					e5 = c;
					if (armado)
						tope5 = d;
				}

				if (d < tope0)
				{
					if (armado) { tope0 = d; e0 = c; }
					else if (!p.Unidad(c)) { if (d < topeEdificio) { topeEdificio = d; edificio = c; } }
					else if (d < topeUnidad) { topeUnidad = d; unidadDesarmada = c; }
				}
			}

			if (e0 == null)
				e0 = unidadDesarmada ?? edificio;
			else if (unidadDesarmada != null && !p.Unidad(e0))
				e0 = unidadDesarmada;
			if (e0 != null)
				e5 = e0;  // el exe liga el enlace 0 y pasa el mismo blanco al 5
			return (e0, e5, e17, e18);
		}

		// AVIONES ESTACIONADOS (vslot 0x328 = FUN_004045e2, en vez de FUN_0041a627): mismo contador de 51 ticks y mismos candidatos
		// (FUN_00454f5e), pero solo cuentan los ARMADOS (vslot 0x8c) y solo liga dos enlaces: 5 = el de tierra (vslot 0x28) más cercano a
		// < 240 px, 0x17 = el aéreo (vslot 0x38) más cercano a < 360 px; los actuales se conservan por FUN_004550ec. No toca el enlace 0.
		public const int RadioTierraAvion = 0xf0;

		public static (T E5, T E17) ElegirAvion<T>(List<T> candidatos, (T E5, T E17) actuales, Predicados<T> p) where T : class
		{
			int tope5 = RadioTierraAvion, tope17 = RadioSecundario;
			var e5 = Conservar(actuales.E5, ref tope5, p);
			var e17 = Conservar(actuales.E17, ref tope17, p);
			foreach (var c in candidatos)
			{
				if (!p.Armado(c))
					continue;
				var d = p.Distancia(c);
				if (p.Comun(c))
				{
					if (d < tope5) { tope5 = d; e5 = c; }
				}
				else if (p.Enlace17(c) && d < tope17) { tope17 = d; e17 = c; }
			}

			return (e5, e17);
		}

		// SUBMARINO (vslot 0x154 = FUN_0047036d, desde ~FUN_00470569 cada 51 ticks): como FUN_00455153 pero
		//  · el enlace 0 (torpedo) solo a BARCOS (vslot 0x30) entre 24 px (> 0x17) y el alcance del torpedo, prefiriendo armados;
		//  · todo candidato de superficie ARMADO se avista (FUN_00422fa2);
		//  · tomar un blanco para el enlace 5 (< 360 px, prefiriendo armados) marca "quiere estar abajo" (+0x33 |= 0x20);
		//  · aéreos → 0x17, sumergidos → 0x18, como siempre; con blanco de torpedo, el 5 = el 0.
		public static (T E0, T E5, T E17, T E18, bool Baja) ElegirSubmarino<T>(List<T> candidatos, (T E0, T E5, T E17, T E18) actuales,
			int radioTorpedo, Predicados<T> p, Func<T, bool> barco, Action<T> avistar) where T : class
		{
			var tope0 = radioTorpedo;
			int tope5 = RadioSecundario, tope17 = RadioSecundario, tope18 = RadioSecundario;
			var e0 = Conservar(actuales.E0, ref tope0, p);
			var e5 = Conservar(actuales.E5, ref tope5, p);
			var e17 = Conservar(actuales.E17, ref tope17, p);
			var e18 = Conservar(actuales.E18, ref tope18, p);
			var baja = false;
			foreach (var c in candidatos)
			{
				var d = p.Distancia(c);
				if (!p.Comun(c))
				{
					if (p.Enlace17(c)) { if (d < tope17) { tope17 = d; e17 = c; } }
					else if (p.Enlace18(c) && d < tope18) { tope18 = d; e18 = c; }
					continue;
				}

				var armado = p.Armado(c);
				if (armado)
					avistar(c);
				if (d < tope5 && (armado || e5 == null || !p.Armado(e5)))
				{
					baja = true;
					e5 = c;
					if (armado)
						tope5 = d;
				}

				if (barco(c) && d < tope0 && d > 0x17 && (armado || e0 == null || !p.Armado(e0)))
				{
					e0 = c;
					if (armado)
						tope0 = d;
				}
			}

			if (e0 != null)
				e5 = e0;
			return (e0, e5, e17, e18, baja);
		}

		// TORPEDO DE PROA del submarino MEJORADO (vslot 0x4a4 = FUN_0047026d, desde ~FUN_00470569): el barco (vslot 0x30) a más de 24 px
		// (> 0x17) y a menos del alcance del torpedo (alcance · 24 + 1) cuyo rumbo (FUN_0041a9f8) es EXACTAMENTE el del submarino (tabla
		// 0x4ba3ec[+0x4d]); prefiere armados (un desarmado no desplaza a un armado; un armado fija el tope). → enlace 1. Lo dispara
		// FUN_004701a0 (vslot 0x31c) con el arma 0x15 cuando el rumbo sigue coincidiendo y su enfriamiento +0x72 está en 0.
		public static T TorpedoProa<T>(IEnumerable<T> candidatos, int rumboPropio, int alcanceCeldas, Func<T, int> distanciaPx, Func<T, bool> barco,
			Func<T, bool> armado, Func<T, int> rumboHacia) where T : class
		{
			var tope = alcanceCeldas * 24 + 1;
			T elegido = null;
			foreach (var c in candidatos)
			{
				var d = distanciaPx(c);
				if (!barco(c) || d >= tope || d <= 0x17 || rumboHacia(c) != rumboPropio)
					continue;
				if (!armado(c) && elegido != null && armado(elegido))
					continue;
				elegido = c;
				if (armado(c))
					tope = d;
			}

			return elegido;
		}

		// FUN_004550ec: el blanco actual sigue si está a ≤ tope; si está armado, su distancia pasa a ser el tope
		static T Conservar<T>(T actual, ref int tope, Predicados<T> p) where T : class
		{
			if (actual == null)
				return null;
			var d = p.Distancia(actual);
			if (tope < d)
				return null;
			if (p.Armado(actual))
				tope = d;
			return actual;
		}
	}
}
