using System;
using System.Collections.Generic;
using OpenArsenal.Logica.Unidades;

namespace OpenArsenal.Motor.Unidades
{
	// Naval: transporte (rampa, muelle, abordo), submarino a flote y sumergido.
	public sealed partial class Unidad
	{
		// 0x42c = FUN_0042d4aa (SetFerry): +0x33 |= 8 (espera transporte) y se acerca a 3 celdas (0x464) del extremo de subida (variable 5
		// en SetFerry1, 6 en SetFerry2); si ya llegó o no avanza, +0x33 |= 2. No saca el trabajo: lo saca el abordaje (0x3e0 = FUN_0042d6e4),
		// que da la fase 8 de la IA del campamento (Partida.FaseTransporte = FUN_00426528).
		void EsperarFerry(bool sube)
		{
			Movil.Banderas |= Movil.Estado.EsperaFerry;
			if (!AcercarseHasta(3, GroundObj.Intercambiar(Trabajos.Leer(sube ? 5 : 6))))
				Movil.Banderas |= Movil.Estado.Ocioso;
		}

		/// <summary>0x48c del submarino = FUN_0047079d con blanco: Defend a 10 (0x488) y acercarse (0x4a8).</summary>
		bool DefenderSubmarino(object b)
		{
			OrdenDefender(b, RadioSubmarino);
			Reposicionar(b);
			return true;
		}

		// ── SUBMARINO (21 a flote, 44 sumergido) ──────────────────────────────────────────────────────────────────────────────────

		const int ArmaTorpedo = 0x15, RadioSubmarino = 10, LocomocionSumergido = 0x2c;

		// 0x380 del submarino a flote = FUN_0047096e, tras el tick de tierra: con el contador +0x70 en 0, su blanco (enlace 3) a < 10 celdas
		// pone "quiere bajar" (+0x30 |= 0x20000000); con ella, detenido en su celda siguiente (+0x34 == +0x5c) y en agua profunda (conjunto
		// 0x4c8d18): si ningún sumergido ocupa la celda (FUN_00470f1e), sprite + 0x10, +0x33 |= 0x40 y cambia de objeto (0x498 = FUN_0046fe6f);
		// si lo hay, le pide apartarse hacia su rumbo / 2 (0x18c). Con el contador, lo baja 1.
		void TickAFlote()
		{
			if ((byte)Torreta != 0)
			{
				Torreta = (byte)(Torreta - 1);
				return;
			}

			if (Trabajos.Enlace<object>(3) is { } b && DistanciaCeldas(Movil.Celda, CeldaDe(b)) < RadioSubmarino)
				Movil.Banderas |= (Movil.Estado)0x20000000;
			if (((int)Movil.Banderas & 0x20000000) == 0 || (byte)Movil.Celda != (byte)Movil.Siguiente
			    || (byte)(Movil.Celda >> 8) != (byte)(Movil.Siguiente >> 8) || !Movil.Mundo.Pasable(44, Movil.Celda & 0xff, Movil.Celda >> 8))
				return;
			if (SumergidoEn(Movil.Celda) is IOcupante otro)
			{
				otro.Empujar(Movil.Rumbo >> 1);
				return;
			}

			Sprite = (ushort)(Sprite + 0x10);
			Movil.Banderas |= (Movil.Estado)0x40000000;
			CambiarSubmarino(this);
		}

		// 0x380 del sumergido = FUN_00470a75, tras el tick de tierra: con el contador +0x70, lo baja 1; si no, lo pone en 5 y: sin +0x33 & 8, su
		// blanco (enlace 3) a < 10 pone "quiere bajar"; con ella (no alcanzó su ruta), la quita. Sin "quiere bajar" → SUBIENDO (0x80000000);
		// con ella y subiendo → BAJANDO (0x40000000). Bajando: sprite + 0x10 hasta 0x488 (y deja de bajar). Subiendo, en su celda siguiente y
		// sin nadie en la rejilla de tierra: sprite − 0x10 y, bajo 0x459, cambia de objeto (emerge); con alguien, le pide apartarse.
		void TickSumergido()
		{
			if ((byte)Torreta != 0)
			{
				Torreta = (byte)(Torreta - 1);
				return;
			}

			Torreta = 5;
			var b = (int)Movil.Banderas;
			if ((b & 0x8000000) == 0)
			{
				if (Trabajos.Enlace<object>(3) is { } b3 && DistanciaCeldas(Movil.Celda, CeldaDe(b3)) < RadioSubmarino)
					b |= 0x20000000;
			}
			else
				b &= ~0x20000000;

			if ((b & 0x20000000) == 0)
				b = b & 0x3fffffff | unchecked((int)0x80000000);
			else if ((b & unchecked((int)0x80000000)) != 0)
				b = b & 0x3fffffff | 0x40000000;
			Movil.Banderas = (Movil.Estado)b;
			if ((b & unchecked((int)0x80000000)) == 0)
			{
				if ((b & 0x40000000) != 0)
				{
					Sprite = (ushort)(Sprite + 0x10);
					if ((ushort)Sprite > 0x487)
					{
						Sprite = 0x488;
						Movil.Banderas = (Movil.Estado)(b & ~0x40000000);
					}
				}

				return;
			}

			if ((byte)Movil.Celda != (byte)Movil.Siguiente || (byte)(Movil.Celda >> 8) != (byte)(Movil.Siguiente >> 8))
				return;
			var (vacia, ocupante) = EnTierra(Movil.Celda);
			if (vacia)
			{
				Sprite = (ushort)(Sprite - 0x10);
				if ((ushort)Sprite < 0x459)
					CambiarSubmarino(this);
			}
			else if (ocupante is IOcupante o)
				o.Empujar(Movil.Rumbo >> 1);
		}

		// TRANSPORT y HOVERCRAFT (25/28). 0x380 = FUN_00466add: sin +0x33 & 0xc0, el tick de tierra; con ella se inmoviliza (FUN_0045480a)
		// y anima la rampa (Logica.Transporte.Tick: cuadro +0x70, espera +0x4e).
		void TickRampa()
		{
			Movil.Palabras.Poner(0x100);
			int b30 = (int)Movil.Banderas | 0x100, b32 = 0, espera = Movil.EsperaGiro, cuadro = Torreta, sprite = Sprite,
				rumbo = Movil.Rumbo;
			Transporte.Tick(b30 >> 24 & 0xff, ref b30, ref b32, ref espera, ref cuadro, Datos.Unidades.Sprite[Tipo], ref sprite, Movil.RumboDeseado, ref rumbo);
			b30 &= ~0x03200000;   // el +0x32 &= 0xfcdf del final
			(Movil.Banderas, Movil.EsperaGiro, Torreta, Sprite, Movil.Rumbo) = ((Movil.Estado)b30, espera, cuadro, sprite, rumbo);
		}

		// 0x1a8 = FUN_004676b3: 0x20 descargar (FUN_00466ebe), 0x24 abrir la rampa (FUN_00466dfd), 0x31/0x32 ir a una parada (FUN_004671f0);
		// lo demás, FUN_0042f855 con las vslots propias 0x398 (ocio FUN_004675f5), 0x424 (AlignBch FUN_00466d42), 0x428 (WtBoard
		// FUN_00466e59), 0x420 (GoBoard FUN_00466bd2), 0x42c (parada FUN_0046726c), 0x450 (FUN_00467547) y 0x418 (FUN_004674ae).
		// (Ferry.cs).
		void DespachoTransporte()
		{
			var t = Trabajos.Actual;
			switch (t)
			{
				case Trabajos.NoJob: OcioFerry(); return;
				case 0x24:
				{
					int b30 = (int)Movil.Banderas, sprite = Sprite;
					if (Transporte.AbrirRampa(ref b30, Movil.RumboDeseado, Movil.Rumbo, ref sprite))
					{
						(Movil.Banderas, Sprite) = ((Movil.Estado)b30, sprite);
						Trabajos.Sacar();
					}
					return;
				}
				case 0x1e: AlinearAlMuelle(); return;
				case 0x1d: EsperarAbordo(); return;
				case 0x20: Descargar(); return;               // FUN_00466ebe
				case 0x1c: AcercarseAlMuelle(); return;       // 0x420 = FUN_00466bd2 (GoBoard)
				case 0x2f or 0x30: EnParada(t == 0x2f); return;   // 0x42c = FUN_0046726c
				case 0x31 or 0x32: IrAParada(t == 0x32); return;  // FUN_004671f0
				case 0x36: EsperarAsalto(); return;           // 0x450 = FUN_00467547
				case 0x37: Asaltar(); return;                 // 0x418 = FUN_004674ae
			}

			if (!DespacharTrabajo(t))
				AFrontera(0x1a8);
		}

		// 0x424 = FUN_00466d42 (AlignBch): detenido, el rumbo meta de cara al muelle de la celda de la variable 1 (bytes cruzados), +0x32 |= 2,
		// se inmoviliza (FUN_0045480a) y saca el trabajo
		void AlinearAlMuelle()
		{
			var v = Trabajos.TryLeer(1, out var x) ? x : 0;
			var celda = (v >> 8 & 0xff) | (v & 0xff) << 8;   // FUN_00471ae9
			int b30 = (int)Movil.Banderas, b32 = b30 >> 16 & 0xffff, meta = Movil.RumboDeseado;
			if (!Transporte.AlinearAlMuelle(b30, Movil.Mundo.Celda(celda & 0xff, celda >> 8) & 0x1ff, ref meta, ref b32))
				return;
			Movil.RumboDeseado = meta;
			Movil.Palabras.Poner(0x100);
			Movil.Banderas = (Movil.Estado)((b30 & 0xffff | b32 << 16) | 0x100);
			Trabajos.Sacar();
		}

		// 0x428 = FUN_00466e59 (WtBoard): con la palabra +0x22 & 0xf en 0 nadie sube: cierra la rampa (+0x30 sin 0x20000000, con 0x80000000),
		// saca el trabajo y, sin otro, TskAbort (FUN_0042f78d); si aún suben y sin +0x30 & 8 ni la palabra & 0x20, +0x30 |= 0x10
		void EsperarAbordo()
		{
			var b30 = (int)Movil.Banderas;
			var listo = Transporte.EsperarAbordo(ref b30, (Movil.Palabras.Anterior & 0xf) != 0, (Movil.Palabras.Anterior & 0x20) != 0);
			Movil.Banderas = (Movil.Estado)b30;
			if (!listo)
				return;
			Trabajos.Sacar();
			if (Trabajos.Actual == Trabajos.NoJob)
				TskAbort();   // FUN_0042f78d directo
		}

		// 0x31c del submarino = FUN_004701a0: el arma fija (FUN_0041a566, con su 0x168 = FUN_004700c4 y su 0x330 = FUN_00419f96) y el
		// TORPEDO DE PROA: con +0x72 en 0 y blanco en el enlace 1, si ya no está a tiro lo suelta; si su rumbo (FUN_0041a9f8) es el de la tabla
		// DAT_004ba3ec por el rumbo del casco, la 0x33c del arma 0x15 con ese rumbo y la recarga +0x72. Con +0x72, la baja 1.
		void TiroSubmarino()
		{
			var blanco = Trabajos.Enlace<object>(0);
			int recarga = Recarga, casco = Movil.Rumbo, espera = Movil.EsperaGiro;
			var paso = ArmaTorreta.ArmaFija(ref recarga, blanco != null, blanco != null && ATiro(this, blanco),
				blanco != null ? RumboA(this, blanco) : Rumbo.Ninguno, ref casco, (int)Movil.Banderas >> 16 & 0xff, ref espera, Datos.Unidades.Giro[Tipo]);
			(Recarga, Movil.Rumbo, Movil.EsperaGiro) = (recarga, casco, espera);
			if (paso == ArmaTorreta.PasoFija.Soltar)
				Trabajos.Desenlazar(0);
			else if (paso == ArmaTorreta.PasoFija.Disparar)
				DispararFija(this, blanco);

			if ((short)RecargaTorpedo != 0)
			{
				RecargaTorpedo = (short)(RecargaTorpedo - 1);
				return;
			}

			if (Trabajos.Enlace<object>(1) is not { } b1)
				return;
			if (!ATiro(this, b1))
			{
				Trabajos.Desenlazar(1);
				return;
			}

			var r = RumboA(this, b1);
			if (r == Datos.Barcos.ReposoLanzador[Movil.Rumbo])
				DispararTorpedo(this, b1, r);
		}

		// 0x484 del submarino = FUN_00470714(salida, radio): el enlace 0 si está armado; si no, el 5 si es barco (0x30) y está a tiro de
		// torpedo por ruta (FUN_0045c700 con locomoción 0x2c y el arma 0x15); si no, suelta el 5 y devuelve el enlace 0 tal como esté
		object BuscarSubmarino(int radio)
		{
			var e0 = Trabajos.Enlace<object>(0);
			if (e0 != null && ArmadoDe(e0))
				return e0;
			if (Trabajos.Enlace<object>(5) is { } e5 && AceptaEnlace5Submarino(this, e5, radio))
				return e5;
			Trabajos.Desenlazar(5);
			return e0;
		}

		// 0x4a8 = FUN_00470604(blanco): fuera de agua profunda, la primera celda de agua profunda de la espiral (índices 1…167, anillos 1–6;
		// DAT_004c9890) que, con blanco, quede a ≤ el alcance del torpedo de él: para (0x39c), meta +0x5e = esa celda y empuja GoDest.
		bool Reposicionar(object blanco)
		{
			var mundo = Movil.Mundo;
			int x = Movil.Celda & 0xff, y = Movil.Celda >> 8;
			if (mundo.Pasable(44, x, y))
				return false;
			for (var i = 1; i < 168; i++)
			{
				var (cx, cy) = mundo.Envolver(x + Logica.Terreno.Espiral.Celdas[i].X, y + Logica.Terreno.Espiral.Celdas[i].Y);
				if (!mundo.Pasable(44, cx, cy))
					continue;
				if (blanco != null && DistanciaCeldas(cx | cy << 8, CeldaDe(blanco)) > Datos.Armas.Alcance[ArmaTorpedo])
					continue;
				Movil.Detener();
				Movil.Destino = cx | cy << 8;
				Trabajos.Empujar(Trabajos.GoDest);
				return true;
			}

			return false;
		}

		// 0x398 del submarino = FUN_0047094b: la cadena de GroundObj 0x47c (servicio 0x454, defensa 0x48c = FUN_0047079d y 0x470 = FUN_00419946
		// → 0x44c = FUN_0042f453, la del jeep); sin nada (+0x33 |= 2) y con "quiere bajar", va a agua profunda (0x4a8 sin blanco)
		void OcioSubmarino()
		{
			if (IrAServicio())
				return;
			if (BuscarSubmarino(RadioSubmarino) is { } b && DefenderSubmarino(b))   // 0x48c = FUN_0047079d
				return;

			if (OcioJeep())
				return;
			Movil.Banderas |= Movil.Estado.Ocioso;
			if (((int)Movil.Banderas & 0x20000000) != 0)
				Reposicionar(null);
		}

		// PATRULLA del submarino (0x2b4 = FUN_004707d9): con poco combustible (0x9c) o necesitando servicio (0x344), para y saca el trabajo.
		// Blanco = el enlace 3 si está armado; si no, la búsqueda a 20 (y va al enlace 3). Con blanco: si se reposiciona, listo; a tiro (0x168)
		// → para, enlace 0 = él y +0x33 |= 2; si su meta está a más de 3 de él, para y la meta pasa a su celda. Luego avanza (0x3dc): en camino
		// (> 1), listo; si no, para y prueba hasta 20 puntos del círculo de radio 8 alrededor de su celda (0x2b8, ángulo en la var 0x13): el
		// primero de agua profunda es la meta nueva; si ninguno, saca el trabajo.
		void PatrullarSubmarino()
		{
			if (PocoCombustible() || NecesitaReparar())
			{
				Movil.Detener();
				Trabajos.Sacar();
				return;
			}

			var b = Trabajos.Enlace<object>(3);
			if (b == null || !ArmadoDe(b))
			{
				b = BuscarSubmarino(0x14);
				if (b != null)
					Trabajos.Enlazar(3, b);
			}

			if (b != null)
			{
				if (Reposicionar(b))
					return;
				if (ATiro(this, b))
				{
					Movil.Detener();
					Trabajos.Enlazar(0, b);
					Movil.Banderas |= Movil.Estado.Ocioso;
					return;
				}

				if (DistanciaCeldas(Movil.Destino, CeldaDe(b)) > 3)
				{
					Movil.Detener();
					Movil.Destino = CeldaDe(b);
				}
			}

			if ((int)Movil.Seguir() > 1)
				return;
			Movil.Detener();
			for (var k = 0; k < 0x14; k++)
			{
				int? angulo = Trabajos.TryLeer(0x13, out var a) ? a : null;
				var (x, y) = TrabajosCombate.PuntoEnCirculo(ref angulo, Explorador.RadioPatrulla, (Movil.Celda & 0xff, Movil.Celda >> 8), Azar);
				Trabajos.Fijar(0x13, angulo.Value);
				var (ex, ey) = Movil.Mundo.Envolver(x, y);
				if (Movil.Mundo.Pasable(44, ex, ey))
				{
					Movil.Destino = ex | ey << 8;
					return;
				}
			}

			Trabajos.Sacar();
		}
	}
}
