using System;
using System.Collections.Generic;
using OpenArsenal.Logica.Unidades;

namespace OpenArsenal.Motor.Unidades
{
	// Grupo y ruta: punto de reunión, seguir el grupo, formación, embarque y bulldozer del grupo.
	public sealed partial class Unidad
	{
		/// <summary>El grupo de reunión del edificio para esta unidad (FUN_004258fa con su dueño); lo da la partida.</summary>
		public System.Func<Edificio, Edificio> GrupoDe = _ => null;

		// trabajo 0x49 (vslot 0x408 = FUN_0042f1de): sin grupo del edificio del enlace 4, saca el trabajo y para; si no, en la zona de su punto
		// 5 (+0x82) va al punto de la ruta (FUN_0045c234) y, al llegar, saca el trabajo; si no puede o está en otra zona, 0x490 (sin portar)
		void IrAlPuntoDeReunion()
		{
			var g = Trabajos.Enlace<object>(4) is Edificio b ? GrupoDe(b) : null;
			if (g == null)
			{
				Trabajos.Sacar();
				Movil.Detener();
				return;
			}

			if (!MismaZona(Movil.Celda, g.Puntos[5]))
			{
				VolverABase();
				return;
			}

			PuntoDeRuta(g.Ruta, Movil.Celda, g.Puntos[5], out var punto);
			if (Movil.Destino != punto)
			{
				Movil.Detener();
				Movil.Destino = punto;
			}

			var r = Movil.Seguir();
			if (r == Movil.Seguimiento.Fallo)
				VolverABase();
			else if (r == Movil.Seguimiento.Llego)
				Trabajos.Sacar();
		}

		// 0x490 = FUN_0042e923, volver a la base: aborta; con grupo, si lo sigue por su ruta (0x45c) empuja 0x3b y si no va a su punto 0 (tierra)
		// o 1 (agua); sin grupo, a la entrada de tierra (0xb4) o de agua (0xb8) del edificio del enlace 4; sin él, al punto de base del
		// campamento. En la misma zona y a más de 5 celdas de +0x5c: ruta larga (FUN_0045b8a1, cerca 0, tope 10000) a +0x6c, destino +0x5e y
		// GoDest. En otra zona la CPU de tierra prueba el ferry (FUN_0042d4f1): variables 5/6 = los extremos de la ruta naval, apila TskAbort,
		// variable 2 = el destino, GoGoal y SetFerry1 (0x2f, sube por A) o SetFerry2 (0x30, sube por B). Si no, espera 1500 (0x238 = FUN_00455cef).
		void VolverABase()
		{
			var tierra = DeTierra(Tipo);
			Abortar();
			int destino;
			if (Trabajos.Enlace<object>(0x12) is Edificio g)
			{
				if (SeguirRutaDelGrupo(g))
				{
					Trabajos.Empujar(0x3b);
					return;
				}

				destino = tierra ? g.Puntos[0] : g.Puntos[1];
			}
			else if (Trabajos.Enlace<object>(0x12) != null)
			{
				AFrontera(0x45c);
				return;
			}
			else if (Trabajos.Enlace<object>(4) is Edificio b)
				destino = tierra ? b.Entrada(Movil.Mundo) : b.PuntoAgua(Movil.Mundo);
			else
				destino = PuntoDeBase(tierra);

			var mundo = Movil.Mundo;
			if (MismaZona(Movil.Celda, destino))
			{
				var sig = Movil.Siguiente;
				if ((byte)mundo.Distancia(sig & 0xff, sig >> 8, destino & 0xff, destino >> 8) > 5 &&
				    mundo.RutaLarga(Tipo, sig, destino, 0, 10000, out var lista))
				{
					Movil.Puntos.Clear();
					Movil.Puntos.AddRange(lista);
					Movil.Destino = destino;
					Trabajos.Empujar(Trabajos.GoDest);
					return;
				}
			}
			else if (EsCpu() && tierra && MejorCruce(Movil.Celda, destino) is { } c)
			{
				Trabajos.Fijar(5, GroundObj.Intercambiar(c.A));
				Trabajos.Fijar(6, GroundObj.Intercambiar(c.B));
				Trabajos.Empujar(Trabajos.TskAbort);
				Trabajos.Fijar(2, GroundObj.Intercambiar(destino));
				Trabajos.Empujar(Trabajos.GoGoal);
				Trabajos.Empujar(c.Sentido ? 0x2f : 0x30);
				return;
			}

			Trabajos.Fijar(0x14, 1500);   // 0x238 = FUN_00455cef
			Trabajos.Empujar(Trabajos.Wait);
		}

		// 0x45c = FUN_0042e86b: con grupo, en la zona de su punto 4 (+0x80) y a más de 4 celdas, el siguiente punto de su ruta (FUN_0045c234)
		// como meta; si al seguirla sigue en camino (> 1), verdadero; si no, aborta y falso
		bool SeguirRutaDelGrupo(Edificio g)
		{
			var punto = (int)g.Puntos[4];
			var mundo = Movil.Mundo;
			if (MismaZona(Movil.Celda, punto) &&
			    (byte)mundo.Distancia(Movil.Celda & 0xff, Movil.Celda >> 8, punto & 0xff, punto >> 8) > 4 &&
			    PuntoDeRuta(g.Ruta, Movil.Celda, punto, out punto))
			{
				if (Movil.Destino != punto)
				{
					Movil.Detener();
					Movil.Destino = punto;
				}

				if ((int)Movil.Seguir() > 1)
					return true;
			}

			Abortar();
			return false;
		}

		/// <summary>Trabajo 6 (0x3f0 = FUN_0042d295, GoGroup): si no avanza a la variable 2 (0x458), con humano y la 0x47c en falso nada; si no,
		/// con la variable 0x1c, un paso de giro hacia ella (0x388). No saca el trabajo.</summary>
		void GoGroup()
		{
			if (AvanzarAlDestino())
				return;
			if (!EsCpu() && !Ocio47c())
				return;
			if (Trabajos.TryLeer(TrabajosCombate.VariableRumbo, out var r))
				PasoGiro388(r);
		}

		/// <summary>vslot 0x284 de tierra, barcos, defensas y sumergido = FUN_0042295a(celda, rumbo): la CPU (0xe8) solo fija la variable 2
		/// (la celda con los bytes cambiados, FUN_00471b00) y la 0x1c (el rumbo); el humano: TskAbort, empuja 6 (GoGroup) y las dos variables.
		/// Del avión posado = FUN_00403fb8: TskAbort, 0x4b8, variable 0x1c, empuja GoDest (1) y despega hacia la celda (0x4bc).</summary>
		public void OrdenFormacion(int celda, int rumbo)
		{
			if (Estacionado(Tipo))
			{
				Abortar();
				if (!PuedeLlenarse())
					return;
				Trabajos.Fijar(TrabajosCombate.VariableRumbo, (byte)rumbo);
				Trabajos.Empujar(Trabajos.GoDest);
				if (Despegar(celda))
					Acuse(0);   // 0x280(0)
				return;
			}

			var humano = !EsCpu();
			if (humano)
			{
				if (Defensa(Tipo))
					Trabajos.Reiniciar(((int)Movil.Banderas & 0x800) != 0);
				else
					Abortar();
				Trabajos.Empujar(6);
			}

			Trabajos.Fijar(2, (celda & 0xff) << 8 | celda >> 8 & 0xff);
			Trabajos.Fijar(TrabajosCombate.VariableRumbo, (byte)rumbo);
			if (humano)
				Acuse(0);   // 0x280(0)
		}

		bool Embarque()
		{
			if (Trabajos.Enlace<object>(0x12) is not Edificio g)
				return Trabajos.Enlace<object>(0x12) != null && Frontera470();
			if (SeguirGrupo(g))
				return true;
			if ((g.Banderas & 0x1000) == 0)
				return false;
			Trabajos.Empujar(0x36);
			return true;
		}

		/// <summary>FUN_004329fc sobre una celda (lo da la partida).</summary>
		public System.Action<int, int> BajarTerreno = (_, _) => { };

		// 0x1a8 del bulldozer = FUN_0041082e: sin trabajo, el ocio 0x398 (→ 0x480 = FUN_0042f72b); la obra 0xd/0xe/0xf (vslots 0x4a0/0x4a4/0x4a8,
		// Obra.cs) y 0x10/0x11/0x48 (0x4ac/0x4b0/0x4b4, Obra.cs); el resto, FUN_0042f855.
		void DespachoBulldozer()
		{
			var t = Trabajos.Actual;
			if (t == Trabajos.NoJob)
			{
				if (!IrAServicio() && !OcioBulldozer())   // 0x454 y 0x470 = FUN_004105db; sin nada, +0x33 |= 2
					Movil.Banderas |= Movil.Estado.Ocioso;
			}
			else if (t == 0xd)
				ObraBajar();
			else if (t == 0xe)
				ObraSubir();
			else if (t == 0xf)
				ObraRecorrer();
			else if (t == 0x10)
				ObraConstruir();
			else if (t == 0x11)
				ObraJuntoALaMina();
			else if (t == 0x48)
				ObraNivelarZona();
			else if (!DespacharTrabajo(t))
				AFrontera(0x1a8);
		}

		// 0x470 del bulldozer = FUN_004105db (Logica.Construccion.Obra.Ocio) con 0x468 = FUN_0041056e
		bool OcioBulldozer()
		{
			Movil.Banderas &= ~(Movil.Estado)0x1000;   // +0x31 &= ~0x10 sobre el objeto, antes de seguir al grupo (0x468 escribe +0x30)
			int b30 = (int)Movil.Banderas;
			var g = Trabajos.Enlace<object>(0x12) as Edificio;
			if (g == null && Trabajos.Enlace<object>(0x12) != null)
				return Frontera470();
			int? v8 = Trabajos.TryLeer(8, out var v) ? v : null;
			var v8Antes = v8;
			var r = Logica.Construccion.Obra.Ocio(ref b30, g != null, g?.Banderas33 ?? 0, (int)(g?.Banderas ?? 0),
				() => MismaZona(Movil.Celda, g.Puntos[5]), ref v8, () => SeguirGrupoBulldozer(g));
			if (v8 is int nv && nv != v8Antes)   // el exe solo escribe la variable 8 al contar atrás (0x1e0); seguir al grupo puede reiniciar y vaciarla
				Trabajos.Fijar(8, nv);
			if (r == Logica.Construccion.Obra.OcioBulldozer.Apilar)
				Trabajos.Empujar(0x36);
			return r != Logica.Construccion.Obra.OcioBulldozer.Nada;
		}

		// 0x468 del bulldozer = FUN_0041056e: toma +0x1d del grupo; FUN_0042f30e o, en la zona de su punto 5, el punto de la ruta del grupo
		// que da FUN_0045c2b2 (Obra.cs: PuntoDeObraEnRuta) como meta y GoDest
		bool SeguirGrupoBulldozer(Edificio g)
		{
			DuenoOriginal = g.DuenoOriginal;
			if (SeguirGrupo(g))
				return true;
			if (!MismaZona(Movil.Celda, g.Puntos[5]) || !PuntoDeObraEnRuta(g.Ruta, g.Puntos[5], out var p))
				return false;
			Movil.Destino = p;
			Trabajos.Empujar(Trabajos.GoDest);
			return true;
		}

		bool Frontera470()
		{
			AFrontera(0x470);
			return true;
		}

		// 0x468 = FUN_0042f30e: en la zona del punto 5 del grupo (+0x82), el siguiente punto de su ruta hacia él (FUN_0045c234) a 0 celdas,
		// o el punto mismo a 4 si la ruta no da uno; fuera de esa zona, el punto 2 (+0x7c) a 5 celdas; luego 0x464 (AcercarseHasta)
		internal bool SeguirGrupo(Edificio g)
		{
			int destino, tope;
			if (MismaZona(Movil.Celda, g.Puntos[5]))
			{
				var hay = PuntoDeRuta(g.Ruta, Movil.Celda, g.Puntos[5], out destino);
				tope = hay ? 0 : 4;
			}
			else
				(destino, tope) = (g.Puntos[2], 5);

			return AcercarseHasta(tope, destino);
		}

		// FUN_0045c234: sin ruta o ya en el punto, no; si no, el punto de la ruta más cercano a la unidad (FUN_0045c131, distancia FUN_0045b843)
		// y, si no es el más cercano al punto, el anterior mejor (hacia atrás) o el siguiente de la ruta (hacia adelante)
		bool PuntoDeRuta(List<ushort> ruta, int celda, int punto, out int salida)
		{
			salida = punto;
			if (ruta.Count == 0 || celda == punto)
				return false;
			var iPunto = MasCercano(ruta, punto, out _, out _);
			var iCelda = MasCercano(ruta, celda, out var mejor, out var antes);
			salida = ruta[mejor];
			if (iPunto == iCelda)
				return false;
			if (iPunto < iCelda)
				salida = ruta[antes];
			else if (mejor + 1 < ruta.Count)
				salida = ruta[mejor + 1];
			return true;
		}

		// FUN_0045c131: índice del punto de la ruta más cercano a la celda (el primero con la distancia mínima; para en distancia 0), con el
		// mejor anterior (el que era el mejor antes del último cambio)
		int MasCercano(List<ushort> ruta, int celda, out int mejor, out int antes)
		{
			mejor = antes = 0;
			var minimo = 0x7ffffffe;
			for (var i = 0; i < ruta.Count; i++)
			{
				var d = Movil.Mundo.DistanciaCuadrada(celda, ruta[i]);
				if (d < minimo)
				{
					antes = mejor;
					mejor = i;
					minimo = d;
					if (d == 0)
						return i;
				}
			}

			return mejor;
		}

		// 0x464 = FUN_0042f169: a más de tope celdas del destino, lo fija como meta (+0x5e; si cambia, para antes con 0x39c) y sigue la ruta
		// (0x3dc = FUN_0042cf64); llegó → falso; no puede → 0x490 (orden de mover completa, sin portar: frontera) y verdadero. A tope o
		// menos: para y falso.
		bool AcercarseHasta(int tope, int destino)
		{
			if ((byte)Movil.Mundo.Distancia(Movil.Celda & 0xff, Movil.Celda >> 8, destino & 0xff, destino >> 8) <= tope)
			{
				Movil.Detener();
				return false;
			}

			if (Movil.Destino != destino)
			{
				Movil.Detener();
				Movil.Destino = destino;
			}

			var r = Movil.Seguir();
			if (r == Movil.Seguimiento.Fallo)
			{
				VolverABase();
				return true;
			}

			return r != Movil.Seguimiento.Llego;
		}
	}
}
