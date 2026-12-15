using System.Collections.Generic;

namespace OpenArsenal.Motor.Unidades
{
	// FERRY DE LA CPU (docs/diseno-juego.md §🚢 Ferry de la CPU). La fase 8 de la IA (Partida.FaseTransporte = FUN_00426528) le da a cada
	// unidad que espera transporte (+0x33 & 8, SetFerry) un Transport/Hovercraft: el que ya va a su muelle o el libre más cercano por mar.
	// · La UNIDAD aborda (0x3e0 = FUN_0042d6e4): destino = la vecina transitable del muelle, enlace 7 = el transporte y la pila 0x1f
	//   (0x41c), 0x1c (0x420 GoBoard), 0x1e (0x424 AlignBoard) y 0x1d (0x428): reserva plaza, camina al muelle, se alinea y entra
	//   (+0x30 &amp; 0x400 con el paso +0x62/+0x63 → FUN_0042da50 → vslot 0x2ac = FUN_00419100: sube, a la lista de adentro).
	// · El TRANSPORTE recibe la misión (FUN_0046736c): variables 5/6 = las paradas, 0x2f (recoger en la 5) o 0x30 (en la 6) y embarca
	//   (0x4a0 = FUN_00467064: GoBoard, AlignBch, rampa y WtBoard). En la parada (0x42c = FUN_0046726c) espera a que suban (variable
	//   0x14, 500) y toma el tramo 0x31/0x32 (FUN_004671f0) hacia la otra, donde desembarca (FUN_004670d8: … y 0x20 = FUN_00466ebe, un
	//   pasajero por tick que sale por FUN_0042dc77). Los trabajos 0x36/0x37 (FUN_00467547 / FUN_004674ae) son el asalto con el grupo de
	//   la IA y el ocio (0x398 = FUN_004675f5) lleva a la CPU cargada a la ruta naval de su campamento (FUN_00467162).
	public sealed partial class Unidad
	{
		/// <summary>Lo que el ferry pide a la partida: la primera unidad de adentro enlazada (rol 7) al transporte (FUN_00419028), su carga
		/// (vslot 0x108 = FUN_004190b4: esas unidades + el contador de sus palabras), subirse (vslot 0x2ac = FUN_00419100 con 4), bajar del
		/// transporte (FUN_0042dc77 hacia la celda con el rumbo), si un desembarco es válido (FUN_00466b65) y las rutas navales del
		/// campamento (DAT_004c83d0 + j·0x20, sus orígenes).</summary>
		public System.Func<Unidad, Unidad> PrimeroAdentro = _ => null;
		public System.Func<Unidad, int> CargaDe = _ => 0;
		public System.Action<Unidad, Unidad> SubirATransporte = (_, _) => { };
		public System.Action<Unidad, Unidad, int, int> BajarDeTransporte = (_, _, _, _) => { };
		public System.Func<Unidad, int, int, bool> DesembarcoValido = (_, _, _) => false;
		public System.Func<int, IReadOnlyList<int>> RutasNavales = _ => System.Array.Empty<int>();
		/// <summary>El transporte del enlace 7 como unidad (el que corre, o el cuerpo de uno del archivo).</summary>
		public System.Func<object, Unidad> TransporteDe = o => o as Unidad;

		int B30 { get => (int)Movil.Banderas; set => Movil.Banderas = (Movil.Estado)value; }
		void B33(int poner, int quitar = 0) => B30 = B30 & ~(quitar << 24) | poner << 24;

		int Tile(int c) => Movil.Mundo.Celda(c & 0xff, c >> 8) & 0x1ff;
		static bool EsMuelle(int tile) => tile is 0x4a or 0x4d or 0x50 or 0x53;

		/// <summary>FUN_00467005: la celda de agua frente a un muelle (envuelta); si no es muelle, la misma.</summary>
		int Frente(int c)
		{
			int x = c & 0xff, y = c >> 8;
			var (fx, fy) = Logica.Terreno.Muelle.Frente(Tile(c), x, y);
			(fx, fy) = Movil.Mundo.Envolver(fx, fy);
			return fx | fy << 8;
		}

		// ── LA UNIDAD QUE ABORDA ─────────────────────────────────────────────────────────────────────────────────────────────────

		/// <summary>0x3e0 = FUN_0042d6e4(celda, transporte): destino (+0x5e) = la celda y luego su vecina transitable más cercana (0x288 =
		/// FUN_0041a71b), enlace 7 = el transporte y apila 0x1d, 0x1e, 0x1c y 0x1f (corre primero).</summary>
		public void Abordar(int celda, object transporte)
		{
			Movil.Destino = VecinaTransitable(celda);
			Trabajos.Enlazar(7, transporte);
			Trabajos.Empujar(0x1d);
			Trabajos.Empujar(0x1e);
			Trabajos.Empujar(0x1c);
			Trabajos.Empujar(0x1f);
		}

		// FUN_0042d85d: el transporte del enlace 7, si no está lleno (+0x30 & 0x20) y tiene la rampa abierta (+0x30 & 0x20000000)
		Unidad TransporteAbordable()
		{
			var t = Trabajos.Enlace<object>(7) is { } o ? TransporteDe(o) : null;
			return t != null && ((int)t.Movil.Banderas & 0x20) == 0 && ((int)t.Movil.Banderas & 0x20000000) != 0 ? t : null;
		}

		// 0x41c = FUN_0042d80a (trabajo 0x1f): con el transporte abordable y carga < 4, le sube el contador (0x100), acusa la orden (0x280(0))
		// y saca el trabajo; si no, aborta
		void ReservarPlaza()
		{
			if (TransporteAbordable() is { } t && CargaDe(t) < 4)
			{
				t.Movil.Palabras.Subir();
				Acuse(0);
				Trabajos.Sacar();
				return;
			}

			Abortar();
		}

		// 0x420 = FUN_0042d88c (trabajo 0x1c, GoBoard): sin transporte abordable aborta; si no, le sube el contador y, a menos de 5 del
		// destino, para (0x39c) y saca el trabajo; si no, GoDest (0x394)
		void IrAlMuelle()
		{
			if (TransporteAbordable() is not { } t)
			{
				Abortar();
				return;
			}

			t.Movil.Palabras.Subir();
			if (DistanciaCeldas(Movil.Celda, Movil.Destino) < 5)
			{
				Movil.Detener();
				Trabajos.Sacar();
			}
			else
				GroundObj.GoDest(Movil, Trabajos, Abortar);
		}

		// 0x424 = FUN_0042d8eb (trabajo 0x1e): sin transporte abordable aborta; le sube el contador; si el transporte no espera (+0x30 & 0x10)
		// queda ociosa (+0x33 |= 2); si no, destino = el muelle (variable 1 del transporte) y, al llegar (0x3dc = 1), el rumbo meta (+0x4c) y
		// el paso de entrada (+0x62/+0x63) por el tile del muelle, +0x30 sin 0x02000000 y con 0x20000 (gira) y saca el trabajo
		void AlinearseAlTransporte()
		{
			if (TransporteAbordable() is not { } t)
			{
				Abortar();
				return;
			}

			t.Movil.Palabras.Subir();
			if (((int)t.Movil.Banderas & 0x10) == 0)
			{
				Movil.Banderas |= Movil.Estado.Ocioso;
				return;
			}

			Movil.Destino = GroundObj.Intercambiar(t.Trabajos.Leer(1));
			if (Movil.Seguir() != Movil.Seguimiento.Llego)
				return;
			switch (Tile(Movil.Destino))
			{
				case 0x4a: Movil.RumboDeseado = 0xc; Movil.FijarPasoDeEntrada(0, 1); break;
				case 0x4d: Movil.RumboDeseado = 4; Movil.FijarPasoDeEntrada(0, -1); break;
				case 0x50: Movil.RumboDeseado = 0; Movil.FijarPasoDeEntrada(-1, 0); break;
				case 0x53: Movil.RumboDeseado = 8; Movil.FijarPasoDeEntrada(1, 0); break;
			}

			B30 = B30 & ~0x02000000 | 0x20000;
			Trabajos.Sacar();
		}

		// 0x428 = FUN_0042d9cb (trabajo 0x1d): sin transporte abordable aborta; le sube el contador; ya alineada (+0x30 sin 0x20000): entra
		// (+0x30 |= 0x400), las palabras del transporte con 0x20, suelta su celda (FUN_00455e85 a 0), +9 = 1 (no se modela), +0x4e = 0x18 y
		// saca el trabajo
		void EntrarAlTransporte()
		{
			if (TransporteAbordable() is not { } t)
			{
				Abortar();
				return;
			}

			t.Movil.Palabras.Subir();
			if ((B30 & 0x20000) != 0)
				return;
			B30 |= 0x400;
			t.Movil.Palabras.Poner(0x20);
			Movil.VaciarCelda();
			Movil.EsperaGiro = 0x18;
			Trabajos.Sacar();
		}

		// FUN_0042da50 con el transporte en el enlace 7: le sube el contador; con +0x4e en 0 le quita la 0x20 y sube (es unidad, vslot 0x24:
		// 0x2ac(transporte, 4)); si no, un paso (FUN_0046fb8b con +0x62/+0x63) y le pone la 0x20
		void EntrarTickTransporte(Unidad t)
		{
			t.Movil.Palabras.Subir();
			if (Movil.EsperaGiro == 0)
			{
				t.Movil.Palabras.Quitar(0x20);
				SubirATransporte(this, t);
				return;
			}

			Movil.PasoDeEntrada();
			t.Movil.Palabras.Poner(0x20);
		}

		// ── EL TRANSPORTE ────────────────────────────────────────────────────────────────────────────────────────────────────────

		/// <summary>FUN_0046736c(v5, v6, sube): aborta (0x1ac), variables 5 y 6 = las paradas; subiendo por la 5: +0x33 |= 0x10 y trabajo
		/// 0x2f; si no: +0x33 &amp;= ~0x10 y 0x30; si la celda de esa parada es muelle (0x494) embarca ahí (0x4a0) y +0x33 |= 8.</summary>
		public void MisionFerry(int v5, int v6, bool sube)
		{
			Abortar();
			Trabajos.Fijar(5, v5);
			Trabajos.Fijar(6, v6);
			int c;
			if (!sube)
			{
				B33(0, 0x10);
				Trabajos.Empujar(0x30);
				c = GroundObj.Intercambiar(v6);
			}
			else
			{
				B33(0x10);
				Trabajos.Empujar(0x2f);
				c = GroundObj.Intercambiar(v5);
			}

			if (NoEsMuelle(c))
				return;
			EmbarcarEn(c);
			B33(8);
		}

		/// <summary>La orden de abordar al transporte (FUN_0042d741): 0x494(celda) y, si es muelle, 0x4a0(celda); devuelve si embarcó.</summary>
		internal bool EmbarcarPorOrden(int c)
		{
			if (NoEsMuelle(c))
				return false;
			EmbarcarEn(c);
			return true;
		}

		// 0x494 = FUN_0042f7de: si la celda no es muelle (FUN_0042f7a8), aborta (0x1ac) y verdadero
		bool NoEsMuelle(int c)
		{
			if (EsMuelle(Tile(c)))
				return false;
			Abortar();
			return true;
		}

		// 0x4a0 = FUN_00467064: si es muelle, +0x33 |= 0x20, destino = su frente, variable 1 = la celda (bytes cruzados) y apila WtBoard 0x1d,
		// la rampa 0x24, AlignBch 0x1e y GoBoard 0x1c
		void EmbarcarEn(int c)
		{
			if (NoEsMuelle(c))
				return;
			B33(0x20);
			Movil.Destino = Frente(c);
			Trabajos.Fijar(1, GroundObj.Intercambiar(c));
			Trabajos.Empujar(0x1d);
			Trabajos.Empujar(0x24);
			Trabajos.Empujar(0x1e);
			Trabajos.Empujar(0x1c);
		}

		// FUN_004670d8(muelle, segunda): si es muelle, destino = su frente, variable 1 = el muelle y 2 = la segunda celda (bytes cruzados; la
		// orden de mover pasa su destino, los demás llamadores el mismo muelle) y apila la descarga 0x20, la rampa 0x24, AlignBch 0x1e y GoBoard 0x1c
		void DesembarcarEn(int c, int? segunda = null)
		{
			if (NoEsMuelle(c))
				return;
			Movil.Destino = Frente(c);
			Trabajos.Fijar(1, GroundObj.Intercambiar(c));
			Trabajos.Fijar(2, GroundObj.Intercambiar(segunda ?? c));
			Trabajos.Empujar(0x20);
			Trabajos.Empujar(0x24);
			Trabajos.Empujar(0x1e);
			Trabajos.Empujar(0x1c);
		}

		static readonly (int Dx, int Dy)[][] VecinosMuelle =   // tabla 0x4c4584: muelles 0x4a/0x4d en X, 0x50/0x53 en Y
		{
			new[] { (1, 0), (-1, 0), (2, 0), (-2, 0), (3, 0), (-3, 0) },
			new[] { (0, 1), (0, -1), (0, 2), (0, -2), (0, 3), (0, -3) },
		};

		// 0x420 = FUN_00466bd2 (trabajo 0x1c, GoBoard): sigue la ruta (0x3dc); no puede → aborta; llegó → saca el trabajo; en camino, a 5 o
		// menos del destino y con el desembarco del muelle (variable 1) inválido (FUN_00466b65): los 6 vecinos del mismo tile en su línea
		// (tabla 0x4c4584) — cada uno válido para, re-apunta el destino a su frente y lo deja en la variable 1 (gana el último) —; un muelle
		// que no es de los 4 tiles aborta
		void AcercarseAlMuelle()
		{
			var r = Movil.Seguir();
			if (r == Movil.Seguimiento.Fallo)
			{
				Abortar();
				return;
			}

			if (r == Movil.Seguimiento.Llego)
			{
				Trabajos.Sacar();
				return;
			}

			if (DistanciaCeldas(Movil.Celda, Movil.Destino) > 5)
				return;
			var c = GroundObj.Intercambiar(Trabajos.Leer(1));
			if (DesembarcoValido(this, c, Movil.Destino))
				return;
			var tile = Tile(c);
			int fila = tile is 0x4a or 0x4d ? 0 : tile is 0x50 or 0x53 ? 1 : -1;
			if (fila < 0)
			{
				Abortar();
				return;
			}

			foreach (var (dx, dy) in VecinosMuelle[fila])
			{
				var (x, y) = Movil.Mundo.Envolver((c & 0xff) + dx, (c >> 8) + dy);
				var v = x | y << 8;
				if (Tile(v) != tile)
					continue;
				var f = Frente(v);
				if (!DesembarcoValido(this, v, f))
					continue;
				Movil.Detener();
				Movil.Destino = f;
				Trabajos.Fijar(1, GroundObj.Intercambiar(v));
			}
		}

		// 0x20 = FUN_00466ebe (descarga, un pasajero por tick): +0x30 &= ~0x10; con la puerta en uso (palabras 0x40) o la rampa en marcha
		// (+0x30 & 8), nada. Sin pasajeros: +0x30 sin 0x04000000 y con 0x80000040 (vacío, cierra la rampa), saca el trabajo y, sin otro,
		// TskAbort (FUN_0042f78d). Con uno: su celda y sus píxeles = los del transporte, sale (FUN_0042dc77) hacia la vecina por el rumbo meta
		// (+0x4c: 0 → x − 1, 4 → y − 1, 12 → y + 1, otro → x + 1) con ese rumbo; si su trabajo era 4 lo saca y borra su variable 0x14; con la
		// variable 2 del transporte, su destino (+0x5e) = ella y, si no tenía trabajo, GoDest (1); +0x30 &= ~0x20 y 0x198 (el panel)
		void Descargar()
		{
			B30 &= ~0x10;
			if (Movil.Palabras.Tiene(0x40) || (B30 & 8) != 0)
				return;
			if (PrimeroAdentro(this) is not { } p)
			{
				B30 = B30 & ~0x04000000 | unchecked((int)0x80000040);
				Trabajos.Sacar();
				if (Trabajos.Actual == Trabajos.NoJob)
					TskAbort();
				return;
			}

			var (dx, dy) = (byte)Movil.RumboDeseado switch { 0 => (-1, 0), 4 => (0, -1), 0xc => (0, 1), _ => (1, 0) };
			var (x, y) = Movil.Mundo.Envolver((Movil.Celda & 0xff) + dx, (Movil.Celda >> 8) + dy);
			p.Movil.Celda = Movil.Celda;
			(p.Movil.Px, p.Movil.Py) = (Movil.Px, Movil.Py);
			BajarDeTransporte(p, this, x | y << 8, Movil.RumboDeseado);
			var trabajo = (byte)p.Trabajos.Actual;
			if (trabajo == 4)
			{
				p.Trabajos.Sacar();
				p.Trabajos.Borrar(0x14);
			}

			if (Trabajos.TryLeer(2, out var v2))
			{
				p.Movil.Destino = GroundObj.Intercambiar(v2);
				if (trabajo == 0)
					p.Trabajos.Empujar(Trabajos.GoDest);
			}

			B30 &= ~0x20;
			Rearmar(this);   // 0x198
		}

		// 0x42c = FUN_0046726c (trabajos 0x2f con 1 / 0x30 con 0): la espera (variable 0x14, 500 si no existe) baja 1 si no es 0; sin nadie
		// subiendo (contador de las palabras), vacío (+0x30 & 0x40) y con espera: ocioso (+0x30 |= 0x2000000). Si no: borra la espera, con 1
		// el destino es la parada 5 y el trabajo pasa a 0x32 (+0x33 |= 0x10), con 0 la 6 y 0x31 (+0x33 &= ~0x10); si alguien sube y es muelle
		// (0x494), embarca ahí (0x4a0)
		void EnParada(bool enLaUno)
		{
			var espera = Trabajos.TryLeer(0x14, out var e) ? e : 500;
			if ((short)espera != 0)
			{
				espera = (ushort)(espera - 1);
				Trabajos.Fijar(0x14, espera);
			}

			if ((Movil.Palabras.Anterior & 0xf) == 0 && (B30 & 0x40) != 0 && (short)espera != 0)
			{
				B30 |= 0x2000000;
				return;
			}

			Trabajos.Borrar(0x14);
			int c;
			if (!enLaUno)
			{
				c = GroundObj.Intercambiar(Trabajos.Leer(6));
				Trabajos.Reemplazar(0x31);
				B33(0, 0x10);
			}
			else
			{
				c = GroundObj.Intercambiar(Trabajos.Leer(5));
				Trabajos.Reemplazar(0x32);
				B33(0x10);
			}

			if ((Movil.Palabras.Anterior & 0xf) != 0 && !NoEsMuelle(c))
				EmbarcarEn(c);
		}

		// FUN_004671f0 (trabajos 0x31 con 0 / 0x32 con 1): con 0 la parada 5 y el trabajo pasa a 0x2f (+0x33 |= 0x10); con 1 la 6 y 0x30
		// (+0x33 &= ~0x10); vacío (+0x30 & 0x40) aborta (0x1ac); si no, desembarca ahí (FUN_004670d8)
		void IrAParada(bool aLaDos)
		{
			int c;
			if (!aLaDos)
			{
				c = GroundObj.Intercambiar(Trabajos.Leer(5));
				Trabajos.Reemplazar(0x2f);
				B33(0x10);
			}
			else
			{
				c = GroundObj.Intercambiar(Trabajos.Leer(6));
				Trabajos.Reemplazar(0x30);
				B33(0, 0x10);
			}

			if ((B30 & 0x40) == 0)
				DesembarcarEn(c);
			else
				Abortar();
		}

		// 0x450 = FUN_00467547 (trabajo 0x36): +0x30 &= 0xfbffefff; sin reparación pendiente (0x344), sin enlace 5 y con el grupo (enlace
		// 0x12) asaltando (+0x30 & 0x20000000): cargado y con el grupo en 0x18000000 → trabajo 0x37 y +0x33 |= 4; si no, se acerca a 5 del
		// frente del punto de agua del grupo (+0x7c, 0x464); sin poder, +0x30 |= 0x2001000. Si no, aborta
		void EsperarAsalto()
		{
			B30 &= unchecked((int)0xfbffefff);
			if (!NecesitaReparar() && Trabajos.Enlace<object>(5) == null && Trabajos.Enlace<object>(0x12) is Edificio g &&
			    (g.Banderas & 0x20000000) != 0)
			{
				if ((B30 & 0x40) == 0 && (g.Banderas & 0x18000000) != 0)
				{
					Trabajos.Reemplazar(0x37);
					B33(4);
					return;
				}

				if (!AcercarseHasta(5, Frente(g.Puntos[2])))
					B30 |= 0x2001000;
				return;
			}

			Abortar();
		}

		// 0x418 = FUN_004674ae (trabajo 0x37): sin reparación pendiente y con el grupo asaltando: si el grupo no está en 0x8000000 o su punto
		// 3 (+0x7e) queda a más de 14, lo sigue (0x468) y, sin poder, +0x33 |= 2; si no, el trabajo pasa a 0x36 y desembarca en ese punto.
		// Si no, aborta
		void Asaltar()
		{
			if (!NecesitaReparar() && Trabajos.Enlace<object>(0x12) is Edificio g && (g.Banderas & 0x20000000) != 0)
			{
				var p = (int)g.Puntos[3];
				if ((g.Banderas & 0x8000000) == 0 || DistanciaCeldas(Movil.Celda, p) > 0xe)
				{
					if (!SeguirGrupo(g))
						B33(2);
				}
				else
				{
					Trabajos.Reemplazar(0x36);
					DesembarcarEn(p);
				}

				return;
			}

			Abortar();
		}

		// 0x398 = FUN_004675f5: ir a servicio (0x454); la CPU cargada va a la ruta naval de su campamento (FUN_00467162); con grupo (enlace
		// 0x12): si no cruza por mar (+0x33 & 0x20) se acerca a 4 de su punto de agua (+0x7a, 0x464); si cruza, empuja 0x36; luego (y sin
		// grupo) +0x33 |= 2
		void OcioFerry()
		{
			if (IrAServicio())
				return;
			if (EsCpu() && RutaDelCargado())
				return;
			if (Trabajos.Enlace<object>(0x12) is Edificio g)
			{
				if ((g.Banderas >> 24 & 0x20) == 0)
				{
					if (AcercarseHasta(4, g.Puntos[1]))
						return;
				}
				else
					Trabajos.Empujar(0x36);
			}

			B33(2);
		}

		/// <summary>Orden de mover del transporte y el aerodeslizador (comandos 8, 0xf, 0x10 → vslot 0x290 = FUN_00467423(celda)): tras su
		/// 0x1ac, cargado (+0x30 sin 0x40) y con la celda en tierra (banda &gt; 3, FUN_004320b1), el muelle de FUN_0042d2e8 → desembarca ahí
		/// (FUN_004670d8; la voz 7 al humano, ~FUN_0046b21a, es presentación); si no, se mueve como uno de tierra (FUN_0042c5cb).</summary>
		public void OrdenMoverTransporte(int celda)
		{
			Abortar();
			if ((B30 & 0x40) == 0 && Logica.Terreno.TerrenoMutable.Banda(Tile(celda) & 0xff) > 3 && MuelleHacia(celda, out var muelle))
			{
				DesembarcarEn(muelle, celda);
				return;
			}

			OrdenMoverTierra(celda);
		}

		/// <summary>FUN_0042d2e8(su celda siguiente +0x5c, destino): el centro es donde acaba su ruta por mar hacia el destino (FUN_0045c720 con
		/// 0x19, que reescribe el destino); por la espiral 0x4c9978 (0–0x3c0) alrededor del centro, la primera celda
		/// de muelle (0x4a, 0x4d, 0x50, 0x53) desde la que el jeep (4) llega por ruta al destino y a cuyo frente (FUN_00467005) llega él por
		/// mar (0x19); llegar = FUN_0045c3f7 (misma zona y los tramos del buscador hasta el destino con costo &lt; 0xff = Mundo.CostoRuta con
		/// tope 0xff).</summary>
		bool MuelleHacia(int destino, out int muelle)
		{
			var m = Movil.Mundo;
			var centro = m.Buscador(0x19).Ruta(Movil.Siguiente, destino).Llegada;
			for (var k = 0; k < Logica.Unidades.EjercitoInicial.PosicionesEspiral; k++)
			{
				var (x, y) = m.Envolver((centro & 0xff) + Logica.Terreno.Espiral.Celdas[k].X, (centro >> 8) + Logica.Terreno.Espiral.Celdas[k].Y);
				muelle = x | y << 8;
				if (EsMuelle(Tile(muelle)) && m.CostoRuta(4, muelle, destino, 0xff, out _) && m.CostoRuta(0x19, Movil.Siguiente, Frente(muelle), 0xff, out _))
					return true;
			}

			muelle = 0;
			return false;
		}

		// FUN_00467162: cargado (+0x30 sin 0x40), de las rutas navales de su campamento original (+0x1d) el origen cuyo frente (FUN_00467005)
		// alcanza por mar desde su celda siguiente (+0x5c) con el trayecto más corto (FUN_0045c3f7, estrictamente menor desde 0x7fff):
		// aborta (0x1ac) y desembarca ahí (FUN_004670d8)
		bool RutaDelCargado()
		{
			if ((B30 & 0x40) != 0)
				return false;
			int mejor = 0x7fff, elegido = 0;
			foreach (var a in RutasNavales(DuenoOriginal))
				if (Movil.Mundo.CostoRuta(0x19, Movil.Siguiente, Frente(a), 0xff, out var costo) && (short)costo < (short)mejor)
				{
					mejor = costo;
					elegido = a;
				}

			if ((short)mejor >= 0x7fff)
				return false;
			Abortar();
			DesembarcarEn(elegido);
			return true;
		}
	}
}
