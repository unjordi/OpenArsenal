using System.Collections.Generic;
using OpenArsenal.Motor.Unidades;

namespace OpenArsenal.Motor
{
	// Órdenes del jugador a una unidad: los comandos de FUN_004745c6 (el manejador de comandos de red) que llaman una vslot de la unidad.
	// El acuse 0x280 = FUN_00418dcc (AcuseDeOrden, Unidad.Acuse) tras cada orden aceptada; su voz es presentación.
	public sealed partial class Partida
	{
		/// <summary>+0x30 |= <paramref name="mascara"/> del objeto que corre (la perilla BANDERAS de los diferenciales).</summary>
		public void SumarBanderas(object o, uint mascara)
		{
			if (o is Avion a)
				a.Banderas |= mascara;
			else if (MovilQueCorre(o) is { } m)
				m.Banderas |= (Movil.Estado)mascara;
			else if (o is Quieto q)
				q.BanderasObjeto |= (int)mascara;
		}

		/// <summary>+0x30 ^= <paramref name="mascara"/> del objeto (FUN_00456b92, «Keep» del editor, con 0x80000000).</summary>
		public void AlternarBanderas(object o, uint mascara)
		{
			if (o is Avion a)
				a.Banderas ^= mascara;
			else if (MovilQueCorre(o) is { } m)
				m.Banderas = (Movil.Estado)((uint)m.Banderas ^ mascara);
			else if (o is Quieto q)
				q.BanderasObjeto = (int)((uint)q.BanderasObjeto ^ mascara);
		}

		// El movimiento de lo que corre: el del camión (no el de su cuerpo) o el de la unidad (también por su Quieto del archivo)
		Movil MovilQueCorre(object o)
		{
			var u = UnidadDe(o);
			return o is Camion c0 ? c0.Movil : Camiones.Find(c => c.Cuerpo == u)?.Movil ?? u?.Movil;
		}

		/// <summary>El acuse de una unidad (Unidad.Acuse): con +0x30 y la celda de lo que corre.</summary>
		internal void AcuseDe(Unidad u, int n)
		{
			var m = MovilQueCorre(u);
			AcuseDeOrden(u.Dueno, (uint)m.Banderas, m.Celda, u.Tipo, n);
		}

		/// <summary>0x280 de las unidades = FUN_00418dcc(voz): de una unidad del jugador local con +0x31 &amp; 0x40 (+0x30 &amp; 0x4000, sin
		/// combustible), el aviso 0x367 con vida 5 en su celda +0x34 (FUN_00442f75); si no, la voz del acuse (n = 0 mover, 1 atacar;
		/// <see cref="AcuseVoz"/>).</summary>
		internal void AcuseDeOrden(int dueno, uint banderas30, int celda, int tipo, int n)
		{
			if (dueno != Local)
				return;
			if ((banderas30 & 0x4000) != 0)
				Avisar(0x367, dueno, 5, celda, 0);
			else if (tipo is >= 0 and < 55)
				AcuseVoz(celda, n, Datos.Voces.Mover[tipo], Datos.Voces.Atacar[tipo]);
		}

		/// <summary>Órdenes a objetos que no corren en el Motor (del archivo, aviones) o de clases sin portar: no hacen nada.</summary>
		public int FronteraOrdenes { get => fronteraOrdenes; set { if (value > fronteraOrdenes) Infra.Contadores.Sube(nameof(FronteraOrdenes)); fronteraOrdenes = value; } }
		int fronteraOrdenes;

		/// <summary>Comando 0x26 = vslot 0x2c0 = FUN_00418e9c(destino): solo camión (1) y tanquero (0x13). La mina (12; plataforma 11 del
		/// tanquero) es la del enlace 8 o la que halla FUN_0040e645 (sin dueño, tope 0x32) desde su celda; con ella, TskAbort (0x1ac) y
		/// 0x2bc(destino, mina).</summary>
		public void OrdenDescargar(object unidad, object destino)
		{
			if (destino == null || Corriendo(unidad) is not { } u)
				return;
			var mina = u.Tipo switch { 1 => 12, 0x13 => 11, _ => -1 };
			if (mina < 0)
				return;
			var m = u.Trabajos.Enlace<object>(Camion.RolMina) ?? BuscarEdificio(u.Tipo, mina, u.Movil.Celda, 0x32, 0xff);
			if (m == null)
				return;
			u.Abortar();
			Encaminar(u, destino, m);
			u.Acuse(1);   // 0x280(1)
		}

		/// <summary>Comando 0x11 = vslot 0x2c4 = FUN_00418f35(mina): solo camión (1) y tanquero (0x13). La fundición (2; refinería 5 del
		/// tanquero) es la del enlace 10 o la que halla FUN_0040e645 (del dueño, tope 0x32) desde su celda; con ella, TskAbort (0x1ac) y
		/// 0x2bc(fundición, mina).</summary>
		public void OrdenExplotar(object unidad, object mina)
		{
			if (mina == null || Corriendo(unidad) is not { } u)
				return;
			var fundicion = u.Tipo switch { 1 => 2, 0x13 => 5, _ => -1 };
			if (fundicion < 0)
				return;
			var f = u.Trabajos.Enlace<object>(Camion.RolFundicion) ?? BuscarEdificio(u.Tipo, fundicion, u.Movil.Celda, 0x32, (byte)u.Dueno);
			if (f == null)
				return;
			u.Abortar();
			Encaminar(u, f, mina);
			u.Acuse(1);   // 0x280(1)
		}

		/// <summary>Comando 0x28 = vslot 0x298 = FUN_0041ac68(celda): el rumbo de su celda a la celda (FUN_0041aaff, 16 rumbos con vuelta
		/// toroidal); si la hay, TskAbort (0x1ac; el de las defensas 39–43 = FUN_00455d68 por el thunk FUN_0041adf9, solo vacía) y 0x294 = FUN_0041ac42: variable 0x1c
		/// = el rumbo y empuja Rotate (0x46).</summary>
		public void OrdenGirar(object unidad, int celda)
		{
			if (Corriendo(unidad) is not { } u)
				return;
			var c = u.Movil.Celda;
			var rumbo = RumboCeldas(c, celda);
			if (rumbo >= 0x10)
				return;
			TskAbort(u);
			u.Trabajos.Fijar(Logica.Unidades.TrabajosCombate.VariableRumbo, rumbo);
			u.Trabajos.Empujar(Logica.Unidades.TrabajosCombate.TrabajoGirar);
			u.Acuse(0);   // 0x280(0)
		}

		/// <summary>Comandos 8, 0xf y 0x10 = vslot 0x290(celda): tierra (0–24, 26, 27, 44) FUN_0042c5cb, avión posado (29–38) FUN_00403f18;
		/// transporte y aerodeslizador FUN_00467423 (Unidad.OrdenMoverTransporte); defensas 39–43 FUN_00416bb9 = su 0x298 (girar hacia la celda);
		/// avión en vuelo FUN_00406704 (Avion.OrdenMover).</summary>
		public void OrdenMover(object unidad, int celda)
		{
			if (unidad is Avion av && Vuelo.Contains(av))   // avión en vuelo (45–54): 0x290 = FUN_00406704
			{
				av.OrdenMover(celda);
				return;
			}
			if (Corriendo(unidad) is not { } u)
				return;
			if (Unidad.Estacionado(u.Tipo))
				u.OrdenMoverEstacionado(celda);
			else if (u.Tipo is (>= 0 and <= 24) or 26 or 27 or 44)
				u.OrdenMoverTierra(celda);
			else if (u.Tipo is 25 or 28)
				u.OrdenMoverTransporte(celda);
			else if (Unidad.Defensa(u.Tipo))
				OrdenGirar(unidad, celda);
			else
				FronteraOrdenes++;
		}

		/// <summary>Comando 0x13 = vslot 0x2fc(objeto): avión posado (29–38) FUN_00403d4e; tierra y barcos (0–28, 44) FUN_0042e750: TskAbort y
		/// a repararse en él (FUN_0042e6e2); defensas: vacía (FUN_00401f71).</summary>
		public void OrdenIrA(object unidad, object objeto)
		{
			if (objeto == null || Corriendo(unidad) is not { } u)
				return;
			if (Unidad.Estacionado(u.Tipo))
				u.OrdenIrAEdificio(objeto);
			else if (!Unidad.Defensa(u.Tipo))
			{
				if (objeto is Unidades.Edificio e)
					u.OrdenReparar(e);
				else
					FronteraOrdenes++;   // la 0xc4 de una unidad
			}
		}

		/// <summary>Órdenes sobre un objeto (FUN_004745c6), con TskAbort (0x1ac; el de las defensas 39–43 = FUN_00455d68) y su vslot:
		/// 0xe → 0x2a4: posado FUN_00403ed2 (aterrizar volando en él); las demás FUN_00418ff0 → 0x2a0 = FUN_00418fcd (enlace 3, empuja 0x1c) ·
		/// 0x12 → 0x2f0 = FUN_0042e038 (0–38, 44): ir a la refinería (FUN_0042dfd7) · 0x14 → 0x2cc = FUN_00419408 → 0x2c8 = FUN_004193d3
		/// (palabra 0x200 al objeto, enlace 3, FuelAtak 0x27) · 0x15 → 0x300 = FUN_0042e499 (0–38, 44): la toma (FUN_0042e42b) · 0x24 → 0x2dc =
		/// FUN_004194bc → 0x2d8 = FUN_00419487 (palabra 0x400, enlace 3, apagar 0x43) y, con finanzas &lt; 1000, aviso 0x369 (vida 10, su
		/// celda) · 0x25 → 0x2ec = FUN_00419599 → 0x2e8 = FUN_00419578 (enlace 6, empuja 0xb) · 0x27 → 0x2e4 = FUN_0041953e → 0x2e0 =
		/// FUN_0041951d (enlace 3, AmmoAtak 0x45). Las de objeto nulo no hacen nada.</summary>
		public void OrdenSobre(int comando, object unidad, object objeto)
		{
			if (objeto == null || Corriendo(unidad) is not { } u)
				return;
			var conTierra = !Unidad.Defensa(u.Tipo);   // 0x2f0 y 0x300: vacías (FUN_00401f71) en las defensas
			switch (comando)
			{
				case 0xe when Unidad.Estacionado(u.Tipo):
					if (objeto is Unidades.Edificio e)
						u.OrdenAterrizar(e);
					else
						FronteraOrdenes++;   // base unidad (portaaviones)
					return;
				case 0x12 when conTierra:
					if (objeto is not Unidades.Edificio r)
					{
						FronteraOrdenes++;
						return;
					}

					TskAbort(u);
					IrARefineria(u, r);
					u.Acuse(0);   // 0x280(0)
					return;
				case 0x15 when conTierra:
					if (objeto is Unidades.Edificio hq)
					{
						u.TomarHQ(hq);
						u.Acuse(1);   // 0x280(1)
					}
					else
						FronteraOrdenes++;
					return;
				case 0x12 or 0x15:
					return;
			}

			var (rol, trabajo, palabra) = comando switch
			{
				0xe => (3, 0x1c, (ushort)0),
				0x14 => (3, 0x27, (ushort)0x200),
				0x24 => (3, 0x43, (ushort)0x400),
				0x25 => (6, 0xb, (ushort)0),
				0x27 => (3, 0x45, (ushort)0),
				_ => (-1, 0, (ushort)0),
			};
			if (rol < 0)
			{
				FronteraOrdenes++;
				return;
			}

			TskAbort(u);
			if (palabra != 0)
				PonerPalabra(objeto, palabra);
			u.Trabajos.Enlazar(rol, objeto);
			u.Trabajos.Empujar(trabajo);
			if (comando == 0x24 && (uint)Finanzas[u.Dueno & 7] < 1000)
				Avisar(0x369, u.Dueno, 10, u.Movil.Celda, 0);
			else
				u.Acuse(comando is 0xe or 0x25 ? 0 : 1);   // 0x280: 0 en 0xe y 0x25, 1 en 0x14, 0x24 y 0x27
		}

		/// <summary>Comandos 7 y 0xa = vslot 0x2f8 = FUN_00419d23(blanco): sin efecto en 0, 1, 2, 4, 15–19 y 29 (FUN_00401f71). Si su 0x310
		/// lo acepta (tierra y barcos: <see cref="PuedeAtacar"/> = FUN_0042efc5 / FUN_00473525 / FUN_004676fd; submarino FUN_00470194: unidades
		/// 19–27), TskAbort y 0x2f4 = FUN_00419cf0 (enlace 3 = el blanco, empuja Attack 8); si no, 0x30c (vacía en ellos). Posados 30–38:
		/// <see cref="Unidad.OrdenAtacarPosado"/>. Defensas 39–43: 0x310 = FUN_00416b4c (ni en vuelo ni sumergido y a tiro, 0x168) → TskAbort
		/// (FUN_00455d68) y 0x2f4 = FUN_00416b89 (enlace 0 = el blanco); si no, 0x30c = FUN_00416af3: del jugador local → aviso 0x368 (vida 3).</summary>
		public void OrdenAtacar(object unidad, object blanco)
		{
			if (blanco != null && unidad is Avion av && Vuelo.Contains(av))   // avión en vuelo (45–54): 0x2f8 = FUN_00419d23
			{
				av.OrdenAtacarDelJugador(blanco);
				return;
			}

			if (blanco == null || Corriendo(unidad) is not { } u || u.Tipo is (>= 0 and <= 2) or 4 or (>= 15 and <= 19) or 29)
				return;
			if (Unidad.Estacionado(u.Tipo))
			{
				u.OrdenAtacarPosado(blanco, EsUnidad(blanco) && Tipo(blanco) == 44, u.Dueno == Local);
				return;
			}

			bool enVuelo = EsUnidad(blanco) && Tipo(blanco) >= 45, sumergido = EsUnidad(blanco) && Tipo(blanco) == 44;
			if (Unidad.Defensa(u.Tipo))   // 0x310 = FUN_00416b4c, 0x2f4 = FUN_00416b89, 0x30c = FUN_00416af3
			{
				var aTiro = !enVuelo && !sumergido && u.ATiro(u, blanco);   // 0x168 = FUN_00419e62
				if (aTiro)
				{
					TskAbort(u);
					u.Trabajos.Enlazar(0, blanco);
					u.Acuse(1);   // 0x280(1)
				}
				else if (u.Dueno == Local && !enVuelo && !sumergido)
					Avisar(0x368, u.Dueno, 3, u.Movil.Celda, 0);
				return;
			}

			if (u.Tipo is 21 or 44 ? !(EsUnidad(blanco) && Tipo(blanco) is >= 19 and <= 27) : !PuedeAtacar(u, blanco))   // 0x310 del submarino =
				return;                                                                                                  // FUN_00470194: la 0x30 del blanco
			u.Abortar();
			u.Trabajos.Enlazar(3, blanco);
			u.Trabajos.Empujar(8);
			u.Acuse(1);   // 0x280(1)
		}

		/// <summary>Comando 0xc = vslot 0x2a8 = FUN_0042d741(transporte) (0–38, 44; vacía en defensas): con el transporte con menos de 4 (0x108).
		/// Si no está atracando (+0x33 &amp; 0x20): un muelle (FUN_0042d3c9) → la unidad lo aborda (0x3e0), el transporte hace TskAbort y, si la
		/// celda es muelle (0x494), embarca ahí (0x4a0) y, de un jugador local, suena el 7 en la celda del transporte. Si atraca: aborda en su variable 1
		/// (bytes cruzados).</summary>
		public void OrdenAbordar(object unidad, object transporte)
		{
			if (transporte == null || Corriendo(unidad) is not { } u || Unidad.Defensa(u.Tipo))
				return;
			if (UnidadDe(transporte) is not { } t || !Unidades.Contains(t) || t.Tipo is not (25 or 28))
			{
				FronteraOrdenes++;   // un transporte del archivo que no corre
				return;
			}

			if (CargaFerry(transporte) >= 4)
				return;
			if (((int)t.Movil.Banderas & 0x20000000) == 0)
			{
				if (MuelleParaAbordar(u.Movil.Siguiente, t.Movil.Celda) is not int muelle)
					return;
				u.Abordar(muelle, transporte);
				t.Abortar();
				if (t.EmbarcarPorOrden(muelle) && u.Dueno == Local)
					SonarEn(7, t.Movil.Celda);   // el sonido 7 en la celda del transporte
			}
			else
				u.Abordar(GroundObj.Intercambiar(t.Trabajos.Leer(1)), transporte);
		}

		/// <summary>FUN_0042d3c9(origen, barco): la celda donde acaba la ruta de tierra del origen hacia el barco (FUN_0045c720 con la
		/// locomoción 4); en la espiral 0x4c9978 (961 celdas) alrededor de ella, la primera de muelle (0x4a, 0x4d, 0x50, 0x53) con ruta de
		/// tierra desde el origen (FUN_0045c3f7 con 4) y cuyo frente (FUN_00467005) alcanza el barco por mar (con 0x19).</summary>
		int? MuelleParaAbordar(int origen, int barco)
		{
			var centro = Mundo.Buscador(4).Ruta(origen, barco).Llegada;
			for (var i = 0; i < 0x3c1; i++)
			{
				var (x, y) = Mundo.Envolver((centro & 0xff) + Logica.Terreno.Espiral.Celdas[i].X, (centro >> 8) + Logica.Terreno.Espiral.Celdas[i].Y);
				var c = x | y << 8;
				if ((Mundo.Celda(x, y) & 0x1ff) is not (0x4a or 0x4d or 0x50 or 0x53))
					continue;
				if (Mundo.CostoRuta(4, origen, c, 0xff, out _) && Mundo.CostoRuta(0x19, barco, Muelle(c), 0xff, out _))
					return c;
			}

			return null;
		}

		/// <summary>vslot 0x1ac de la unidad: TskAbort (FUN_0042f78d y las suyas); el de las defensas 39–43 = FUN_00455d68 solo vacía pila,
		/// variables y enlaces.</summary>
		static void TskAbort(Unidad u)
		{
			if (Unidad.Defensa(u.Tipo))
				u.Trabajos.Reiniciar(((int)u.Movil.Banderas & 0x800) != 0);
			else
				u.Abortar();
		}

		/// <summary>FUN_0040f7ad (el receptor de la orden de obra que manda FUN_0040f774 con tipo, x, y y el id del bulldozer): TskAbort de la unidad
		/// (0x1ac; el del bulldozer devuelve lo cobrado) y, si el tipo no es 0xff, la orden de construir (0x498 = FUN_0040f8a7) y el acuse 0x280(1).
		/// El fin de la colocación y el menú (0x198) que rearma son de la interfaz.</summary>
		public void OrdenObraDelJugador(object unidad, int tipo, int x, int y)
		{
			if (Corriendo(unidad) is not { } u)
				return;
			u.Abortar();
			if ((byte)tipo == 0xff)
				return;
			u.OrdenObra(tipo, x, y);
			u.Acuse(1);
		}

		/// <summary>FUN_00456432 (el comando de red 8 «alternar la patrulla»; el Motor lo llama directo con la unidad): +0x30 ^= 0x40000. Al encenderla,
		/// el acuse 0x280(0), la variable 4 = su celda con los bytes cambiados (FUN_00471b00 sobre +0x34) y la 0x1d en 0; al apagarla, TskAbort (0x1ac).</summary>
		public void OrdenPatrulla(object unidad)
		{
			if (Corriendo(unidad) is not { } u)
				return;
			u.Movil.Banderas ^= (Movil.Estado)0x40000;
			if (((int)u.Movil.Banderas & 0x40000) != 0)
			{
				u.Acuse(0);
				u.Trabajos.Fijar(4, OpenArsenal.Motor.Unidades.GroundObj.Intercambiar(u.Movil.Celda));
				u.Trabajos.Fijar(0x1d, 0);
				return;
			}

			TskAbort(u);
		}

		/// <summary>FUN_004745c6, el manejador de órdenes de grupo, con el paquete ya leído (comando, celda de 2 bytes, objeto y la selección
		/// sin los ids que no existen): 0x29/0x2a → la formación con toda la selección; si no, cada unidad de la selección en orden recibe la
		/// vslot del comando: 8/0xf/0x10 → 0x290(celda) · 0x28 → 0x298(celda) · 7/0xa → 0x2f8 · 0xc → 0x2a8 · 0x11 → 0x2c4 · 0x13 → 0x2fc ·
		/// 0x26 → 0x2c0 · 0xe/0x12/0x14/0x15/0x24/0x25/0x27 → OrdenSobre (con el objeto); los demás comandos no hacen nada.</summary>
		public void OrdenDeGrupo(int comando, int celda, object objeto, IReadOnlyList<object> seleccion)
		{
			objeto = EdificioDe(objeto) ?? objeto;   // el paquete lleva el id del objeto: el de un edificio del archivo es su Edificio, no su Quieto (OrdenesTests.ExplotarConElQuietoDeLaMinaComoElExe)
			if (comando is 0x29 or 0x2a)
			{
				OrdenFormacion(seleccion, celda, comando);
				return;
			}
			foreach (var u in seleccion)
				switch (comando)
				{
					case 8 or 0xf or 0x10: OrdenMover(u, celda); break;
					case 0x28: OrdenGirar(u, celda); break;
					case 7 or 0xa: OrdenAtacar(u, objeto); break;
					case 0xc: OrdenAbordar(u, objeto); break;
					case 0x11: OrdenExplotar(u, objeto); break;
					case 0x13: OrdenIrA(u, objeto); break;
					case 0x26: OrdenDescargar(u, objeto); break;
					case 0xe or 0x12 or 0x14 or 0x15 or 0x24 or 0x25 or 0x27: OrdenSobre(comando, u, objeto); break;
				}
		}

		/// <summary>Comandos 0x29 (girar en el sitio) y 0x2a (mover) a una selección = FUN_00422bb9. Líder (FUN_00422858 =
		/// Logica.Unidades.Formacion.Lider: sin las defensas, vslot 0x40; la mayor fuerza 0x10c, el marcado +0x31 &amp; 0x20 suma 1; el resto
		/// por la clave 0x258) y +0x31 |= 0x20; TskAbort del líder. Tierra y barcos (0x34 falso): 0x2a = el tramo (FUN_0045aff1) desde su celda
		/// +0x34; sin él, nada; destino = su último punto (FUN_0045c099) y rumbo del penúltimo (o de su celda) al último (FUN_0045c0b1); 0x29 =
		/// el rumbo de su celda a la celda y destino = su celda; tabla 0x4bab78 con su 0x2c (0–18), si no 0x4babdc. Posado (0x34): con base
		/// (enlace 4), rumbo de su centro (0xbc) a la celda, destino = la celda, tabla 0x4bac40. Luego FUN_004229eb.</summary>
		public void OrdenFormacion(IReadOnlyList<object> seleccion, int celda, int comando)
		{
			var unidades = new List<Unidad>();
			foreach (var o in seleccion)
			{
				if (Corriendo(o) is not { } u)
					return;
				unidades.Add(u);
			}

			var (lider, resto) = Logica.Unidades.Formacion.Lider(unidades, u => Unidad.Defensa(u.Tipo), Fuerza,
				u => ((int)u.Movil.Banderas & 0x2000) != 0, u => Datos.Unidades.Formacion[u.Tipo]);
			if (lider == null)
				return;
			lider.Movil.Banderas |= (Movil.Estado)0x2000;
			lider.Abortar();
			var propia = lider.Movil.Celda;
			if (!Unidad.Estacionado(lider.Tipo))
			{
				int destino, rumbo;
				if (comando == 0x2a)
				{
					var (ok, puntos) = lider.Movil.Tramo(propia, celda);
					if (!ok)
						return;
					destino = puntos[^1];   // FUN_0045c099
					rumbo = RumboCeldas(puntos.Count > 1 ? puntos[^2] : propia, destino);   // FUN_0045c0b1
				}
				else
					(destino, rumbo) = (propia, RumboCeldas(propia, celda));

				Formar(resto, lider, destino, lider.Tipo <= 18 ? Logica.Unidades.Formacion.Tierra : Logica.Unidades.Formacion.Barcos, rumbo);
			}
			else if (lider.Trabajos.Enlace<object>(4) is { } b)
				Formar(resto, lider, celda, Logica.Unidades.Formacion.Aire, RumboCeldas(b is Unidades.Edificio e ? e.Centro(Mundo) : CeldaDe(b), celda));
		}

		/// <summary>FUN_004229eb: rumbo &gt; 15 → el del líder (+0x4d); el líder recibe 0x284(destino, rumbo) y cada puesto de la tabla, girado
		/// (FUN_00405287) y repartido (FUN_004227e3) por Logica.Unidades.Formacion.Asignar, a su unidad.</summary>
		void Formar(List<Unidad> resto, Unidad lider, int destino, (byte Clave, sbyte Dx, sbyte Dy)[] tabla, int rumbo)
		{
			if (rumbo > 15)
				rumbo = lider.Movil.Rumbo;
			lider.OrdenFormacion(destino, rumbo);
			foreach (var (u, x, y) in Logica.Unidades.Formacion.Asignar(destino & 0xff, destino >> 8, (byte)rumbo, resto, tabla,
				         u => (u.Movil.Celda & 0xff, u.Movil.Celda >> 8), u => Datos.Unidades.Formacion[u.Tipo], Mundo.Ancho, Mundo.Alto))
				u.OrdenFormacion(x | y << 8, rumbo);
		}

		/// <summary>FUN_0041aaff: el rumbo (16; 0xff en la misma celda) de la celda <paramref name="a"/> a la <paramref name="b"/>, con vuelta
		/// toroidal.</summary>
		int RumboCeldas(int a, int b) => Logica.Unidades.Formacion.Rumbo(Logica.Unidades.Formacion.Delta(a & 0xff, b & 0xff, Mundo.Ancho),
			Logica.Unidades.Formacion.Delta(a >> 8, b >> 8, Mundo.Alto));

		/// <summary>vslot 0x2bc = FUN_00418e6b(fundición, mina): enlace 10 = fundición, enlace 8 = mina y empuja Work (0x29).</summary>
		static void Encaminar(Unidad u, object fundicion, object mina)
		{
			u.Trabajos.Enlazar(Camion.RolFundicion, fundicion);
			u.Trabajos.Enlazar(Camion.RolMina, mina);
			u.Trabajos.Empujar(Trabajos.Work);
		}

		/// <summary>La unidad de tierra que corre (o el cuerpo del camión); null, y cuenta en <see cref="FronteraOrdenes"/>, para lo demás
		/// (objetos del archivo que no corren, aviones en vuelo).</summary>
		Unidad Corriendo(object o)
		{
			var u = UnidadDe(o);
			if (u == null || !Unidades.Contains(u) && !Camiones.Exists(c => c.Cuerpo == u))
			{
				FronteraOrdenes++;
				return null;
			}

			return u;
		}
	}
}
