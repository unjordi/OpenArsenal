using System.Collections.Generic;
using System.Linq;
using OpenArsenal.Motor.Archivos;
using OpenArsenal.Motor.Unidades;
using Unidad = OpenArsenal.Motor.Unidades.Unidad;

namespace OpenArsenal.Motor
{
	// LA MUERTE DE UNA UNIDAD O UN EDIFICIO: la cola de bajas, lo que suelta, quita y deja al morir, y la destrucción de edificios.
	public sealed partial class Partida
	{
		// FUN_0043291c: cráter en la celda (pasto pleno, 0x5f o bosque templado) con el azar del exe; FUN_00432823 rehace su bit erosionable 0x400 y FUN_00432776 retesela la vecina
		void Craterizar(int x, int y)
		{
			terreno ??= new Logica.Terreno.TerrenoMutable(new MapaMundo(Mundo));
			terreno.Craterizar(x, y, Azar);
		}

		/// <summary>Muerte de una unidad de tierra (vslot 0x244 = FUN_0042c17d(1)): suelta su celda de ocupación y su reserva; FUN_00418cbb lanza
		/// los fragmentos (2 del arma 0x32 con espera 2 y 3 del 0x34 con espera 5, FUN_00444b99); explota con cráter (0x2c); luego
		/// FUN_00418b98(1): TskAbort, +0x30 |= 4 y a la cola de bajas (0x248 = FUN_00455ff5). Efectos diferidos: 0x78 (capa 3, espera 5) antes
		/// de los fragmentos y 0x23 con cráter / 0x24 sin él (5 veces, capa 1, espera 2); el proyectil propio de los tipos 0xe, 0x1b, 0x24 y 0x2b;
		/// puntuación y sonido son presentación.</summary>
		void Morir(Unidad u) => Morir(u, true);

		/// <summary>0x244(<paramref name="explota"/>): sin ella (FUN_0042c17d(0)) la unidad suelta su celda y su reserva y solo pasa por FUN_00418b98(0): se aborta,
		/// +0x30 |= 4, a la cola de bajas y su proyectil propio, sin efectos de explosión, aviso ni puntuación.</summary>
		void Morir(Unidad u, bool explota, bool soltarReserva = true)
		{
			var m = u.Movil;
			deCuerpo.TryGetValue(u, out var quieto);   // unidad del archivo: la celda la ocupa su Quieto
			Ocupacion.Quitar(m.Celda, quieto ?? (object)m);
			if (soltarReserva)
				Ocupacion.QuitarReserva(m.Siguiente);
			int w = Mundo.Ancho * 24, h = Mundo.Alto * 24;
			if (explota)
			{
				Efectos.Efecto.CrearDiferido(EfectosGlobales, 0x78, 1, (short)m.Px, (short)m.Py, 3, 0x40, 5, 0, w, h);
				foreach (var (n, arma, dato) in new[] { (2, 0x32, 2), (3, 0x34, 5) })
					foreach (var f in Logica.Unidades.Proyectil.Fragmentos(Datos.Armas.Proyectil(arma), n, m.Px, m.Py, dato, Azar, EfectoProyectil, Mundo.Ancho * 24,
						         Mundo.Alto * 24, Crt))
						Proyectiles.Insert(System.Math.Min(1, Proyectiles.Count), new Disparo { P = f, Arma = arma, Espera = f.Dato });
				SonarEn(0xb, m.Celda);   // 0x264 = FUN_00418cbb termina con el sonido 0xb en su celda
				var crater = Unidad.DeTierra(u.Tipo);   // 0x2c: explota con cráter (también el camión); los barcos no
				Efectos.Efecto.CrearDiferido(EfectosGlobales, (byte)(crater ? 0x23 : 0x24), 5, (short)m.Px, (short)m.Py, 1, 0x40, 2, 0, w, h);
				if (crater)
					Craterizar(m.Celda & 0xff, m.Celda >> 8);

			}

			u.Abortar();
			m.Banderas |= (Movil.Estado)4;
			object enCola = quieto ?? (object)u;
			if (!Cola.Contains(enCola))
				Cola.Add(enCola);
			// FUN_00418b98 con aviso: el de la muerte de su tipo (0x31a con la vslot 0x78), vida 3, en su celda, por FUN_00442f90
			if (explota)
				AvisarCerca(AvisoMuerte(u.Tipo, (uint)m.Banderas), u.Dueno, 3, m.Celda);
			ProyectilPropioAlCaer(u);
			PuntuarBaja(u.Tipo, u.Dueno, m.Px, m.Py);   // FUN_00418b98 → FUN_00462d1d(2, tipo), también sin aviso
		}

		/// <summary>FUN_00418b98: su proyectil propio, sin atacante, de su punto a su punto (FUN_004447fd), en el 2.º lugar de la lista: el Toxic (0xe)
		/// cargado (+0x32 &amp; 8) el arma 0x1c, el PT Boat (0x1b) siempre la 0x24, el 0x24 cargado la 0x14 y la V1 Ramp (0x2b) cargada la 0x1b.</summary>
		void ProyectilPropioAlCaer(Unidad u)
		{
			var m = u.Movil;
			int w = Mundo.Ancho * 24, h = Mundo.Alto * 24;
			var cargado = ((int)m.Banderas & 0x80000) != 0;
			var propia = u.Tipo switch { 0xe when cargado => 0x1c, 0x1b => 0x24, 0x24 when cargado => 0x14, 0x2b when cargado => 0x1b, _ => -1 };
			if (propia >= 0)
				Proyectiles.Insert(System.Math.Min(1, Proyectiles.Count), new Disparo
				{
					P = Logica.Unidades.Proyectil.Disparar(Datos.Armas.Proyectil(propia), m.Px, m.Py, m.Px, m.Py, Azar, EfectoProyectil, w, h), Arma = propia,
				});
		}

		// FUN_004560c6: la que entró a un edificio (sin la bandera 4): los objetos de las listas sueltan sus enlaces a ella salvo los de rol 7 y
		// 0x12 (FUN_00455f2c → FUN_00455eef por lista → 0x208 = FUN_00455b8a), sale UNA vez de cada lista (FUN_00456019) y vuelve a adentro tras el cursor que dejó su
		// búsqueda (FUN_004438e5): un lugar más atrás, o al final si no estaba. Cada muerta de la cola sale del juego (0x240 = FUN_00418b84): sus proyectiles quedan sin atacante (FUN_004457cd), todo
		// objeto de las listas suelta sus enlaces a ella (FUN_00455fb4 → FUN_00455eb6 por lista → 0x20c) y sale UNA vez de cada lista (FUN_00456019)
		static readonly int[] RolesQueSeQuedan = { 7, 0x12 };

		void ProcesarCola()
		{
			while (Cola.Count > 0)
			{
				var x = Cola[0];
				Cola.RemoveAt(0);
				if (x is Unidades.Edificio ed)
				{
					QuitarEdificio(ed);
					continue;
				}

				if (x is Avion { EntroEn: { } abordo } avp)   // posado en un portaaviones: sale de vuelo y su registro sigue como el que entra
				{
					foreach (var t in TrabajosDeTodos())
						t.Sustituir(avp, abordo.Movil);
					Vuelo.Remove(avp);
					Objetos[avp.Id] = abordo.Movil;
					x = abordo;
				}
				else if (x is Avion av)   // 0x240 = FUN_00418b84 del avión en vuelo: 0x25c (grupo), todos sueltan sus enlaces a él, sale de las listas
				{
					av.Banderas = (uint)SalirDelGrupo(av.Trabajos, av.Id, (int)av.Banderas, av) & 0xfbffefff;
					if (!(Objetos.TryGetValue(av.Id, out var oid) && oid != av))   // el que se posó: FUN_00426d68 ya puso al estacionado (mismo id) en su lugar
						SalirDeListasDeGrupo(av.Id);
					Sale(av.Id, av);   // FUN_0045609a → FUN_00473824
					foreach (var t in TrabajosDeTodos())
						t.SoltarA(av);
					SoltarEnArchivo(av.Id);
					OlvidarAvistado(av.Id);   // FUN_00455fb4 → 0x20c del campamento = FUN_00423043
					foreach (var d in Proyectiles)   // FUN_004457cd: sus proyectiles quedan sin atacante
						if (d.AtacanteAvion == av)
							d.AtacanteAvion = null;
					Vuelo.Remove(av);
					if (Objetos.TryGetValue(av.Id, out var oav) && oav == av)   // al posarse el estacionado ya tomó su id
						Objetos.Remove(av.Id);
					continue;
				}

				if (x is Quieto q)
				{
					cuerpos.TryGetValue(q, out var cq0);
					if (q.Tipo is 25 or 26 or 28)   // 0x240 del transporte, portaaviones y aerodeslizador = FUN_004664ad: primero FUN_0041907d sobre él
						while (Adentro.Find(a => a.Trabajos.Enlace<object>(7) is { } e && (e == q || (cq0 != null && (e == cq0 || e == cq0.Movil)))) is { } p)
						{
							p.Movil.Banderas = (Movil.Estado)((int)p.Movil.Banderas & ~0x80);
							p.Abortar();
							QuitarUnidad(p);
						}

					if (cuerpos.TryGetValue(q, out var cq))   // 0x25c = FUN_00418af9
						q.BanderasObjeto = SalirDelGrupo(cq.Trabajos, q.Id, q.BanderasObjeto, q, cq) & unchecked((int)0xfbffefff);
					SalirDeListasDeGrupo(q.Id);
					Sale(q.Id, q);   // FUN_0045609a → FUN_00473824
					foreach (var t in TrabajosDeTodos())   // 0x240 = FUN_00418b84 de una unidad del archivo que no corre en el Motor
						t.SoltarA(q);
					SoltarEnArchivo(q.Id);
					OlvidarAvistado(q.Id);
					Tierra.Remove(q);   // FUN_00456019: sale de tierra, vuelo y sumergidos
					Vuelo.Remove(q);
					Sumergidos.Remove(q);
					Objetos.Remove(q.Id);
					continue;
				}

				var u = (Unidad)x;
				if (((int)u.Movil.Banderas & 4) == 0)
				{
					foreach (var t in TrabajosDeTodos())
						t.SoltarASalvo(RolesQueSeQuedan, u.Movil, u);
					SoltarEnArchivo(u.Id, RolesQueSeQuedan);
					OlvidarAvistado(u.Id);
					SalirDeListasDeGrupo(u.Id);   // FUN_00455f2c → 0x208 del grupo = FUN_0042306d: sale de la lista +0x4c aunque conserve el 0x12
					Tierra.Remove(EnLista(u));
					var i = Adentro.IndexOf(u);
					if (i >= 0)
						Adentro.RemoveAt(i);
					Adentro.Insert(i >= 0 ? System.Math.Min(i + 1, Adentro.Count) : Adentro.Count, u);
					continue;
				}

				QuitarUnidad(u);
			}
		}

		/// <summary>El campamento (su 0x204/0x208 = FUN_00423043/FUN_0042306d, al recorrer la lista de edificios en FUN_00455fb4/FUN_00455f2c)
		/// borra de sus avistados al objeto que sale del juego o entra a un edificio.</summary>
		void OlvidarAvistado(uint id)
		{
			foreach (var l in Avistados.Values)
				l.Remove(id);
		}

		// lo mismo en las unidades del archivo que no corren y aún no tienen cuerpo: sus enlaces viven como ids en enlacesArchivo
		void SoltarEnArchivo(uint id, int[] salvo = null)
		{
			foreach (var (k, l) in enlacesArchivo)
				if (Objetos.TryGetValue(k, out var o) && o is Quieto q && !cuerpos.ContainsKey(q))
					l.RemoveAll(x => x.Id == id && (salvo == null || System.Array.IndexOf(salvo, (int)x.Rol) < 0));
		}

		// los Trabajos de los objetos de las listas (tierra, adentro y edificios), a los que FUN_00455fb4 / FUN_00455f2c piden soltar enlaces
		IEnumerable<Unidades.Trabajos> TrabajosDeTodos() =>
			Tierra.Concat(Adentro).Concat(Sumergidos.OfType<Movil>().Select(UnidadDe)).Concat(Vuelo).Distinct()
				.Select(o => o switch { Camion c => c.Trabajos, Unidad x => x.Trabajos, Avion v => v.Trabajos, _ => null })
				.Where(t => t != null).Concat(Edificios.Select(e => e.Trabajos))
				.Concat(cuerpos.Values.Select(c => c.Trabajos));   // las del archivo que no corren también están en las listas del exe

		// 0x240 de una unidad = FUN_00418b84: 0x25c (enlace 0x12 → grupo de la IA; +0x30 &= 0xfbffefff) y FUN_0045609a: sus
		// proyectiles quedan sin atacante (FUN_004457cd), todo objeto suelta sus enlaces a ella (FUN_00455fb4 → 0x20c) y sale UNA vez de cada
		// lista (FUN_00456019)
		// 0x25c = FUN_00418af9 → FUN_00426d0e: con grupo (enlace 0x12), sale de su lista +0x4c, el grupo suelta su enlace 0x11 si era ella,
		// ella suelta el 0x12 y apaga +0x31 & 0x20; devuelve las banderas +0x30
		// FUN_00455fb4 → 0x20c de cada edificio (el de un grupo, 14, = FUN_00423043) y FUN_00455f2c → 0x208 (FUN_0042306d): el grupo lo saca
		// de su lista +0x4c aunque no tenga el enlace 0x12 (el submarino que cambia de objeto) o lo conserve (el que entra a un edificio)
		void SalirDeListasDeGrupo(uint id)
		{
			foreach (var e in Edificios)
				if (e.Tipo == 14 && Grupos.TryGetValue(e.Id, out var l))
					l.Remove(id);
		}

		int SalirDelGrupo(Unidades.Trabajos t, uint id, int banderas, params object[] ella)
		{
			if (t.Enlace<Unidades.Edificio>(0x12) is not { Tipo: 14 } g)
				return banderas;
			if (Grupos.TryGetValue(g.Id, out var l))
				l.Remove(id);
			if (System.Array.IndexOf(ella, g.Trabajos.Enlace<object>(0x11)) >= 0)
				g.Trabajos.Desenlazar(0x11);
			t.Desenlazar(0x12);
			return banderas & ~0x2000;
		}

		internal void QuitarUnidad(Unidad u)
		{
			if (u.Tipo is 25 or 26 or 28)   // 0x240 del transporte, portaaviones y aerodeslizador = FUN_004664ad: primero FUN_0041907d sobre él
				while (Adentro.Find(a => a.Trabajos.Enlace<object>(7) is { } e && (e == u || e == u.Movil)) is { } p)
				{
					p.Movil.Banderas = (Movil.Estado)((int)p.Movil.Banderas & ~0x80);
					p.Abortar();
					QuitarUnidad(p);
				}

			Sale(u.Id, u);   // FUN_0045609a → FUN_00473824
			OlvidarAvistado(u.Id);
			SoltarEnArchivo(u.Id);
			u.Movil.Banderas = (Movil.Estado)SalirDelGrupo(u.Trabajos, u.Id, (int)u.Movil.Banderas, u.Movil, u);
			if (!(Objetos.TryGetValue(u.Id, out var ou) && ou is Avion))   // el estacionado que despegó: FUN_00426d68 ya puso al avión (mismo id) en su lugar
				SalirDeListasDeGrupo(u.Id);
			u.Movil.Banderas = (Movil.Estado)((int)u.Movil.Banderas & unchecked((int)0xfbffefff));
			foreach (var d in Proyectiles)
				if (d.Atacante == u)
					d.Atacante = null;
			foreach (var t in TrabajosDeTodos())
				t.SoltarA(u.Movil, u);
			Tierra.Remove(EnLista(u));
			camionDe.Remove(u);
			Adentro.Remove(u);
			Sumergidos.Remove(u.Movil);
			Unidades.Remove(u);
			if (Objetos.TryGetValue(u.Id, out var reg) && (reg == u.Movil || reg == (object)u))
				Objetos.Remove(u.Id);   // el Cart que releva a un carro (CargarLanzador) conserva su id
			if (Camiones.Find(c => c.Cuerpo == u) is { } camion)
			{
				Tierra.Remove(camion);
				Camiones.Remove(camion);
			}
		}

		/// <summary>Los ids de los objetos que dejan el juego o entran a un edificio en este tick (FUN_00473824, que llaman FUN_0045609a y
		/// FUN_0042e4ca y FUN_004076ad): la selección del jugador los quita (<c>GruposDeControl.Quitar</c>, presentación).</summary>
		public readonly List<uint> SalenDeLaSeleccion = new();

		/// <summary>Los mismos objetos que <see cref="SalenDeLaSeleccion"/> (los ids del archivo se repiten): Unidad, Avion, Quieto o Edificio.</summary>
		public readonly List<object> SalenObjetosDeLaSeleccion = new();

		void Sale(uint id, object o)
		{
			SalenDeLaSeleccion.Add(id);
			SalenObjetosDeLaSeleccion.Add(o);
		}

		// 0x240 de un edificio = FUN_0040c129 (tipos 0–12): FUN_0041907d — cada unidad de ADENTRO con enlace 7 a él (desde el primero) pierde
		// +0x30 & 0x80, TskAbort y sale del juego sin explotar (0x240) —; luego FUN_0045609a: todos sueltan sus enlaces a él y sale de las listas
		internal void QuitarEdificio(Unidades.Edificio e)
		{
			Sale(e.Id, e);   // FUN_0045609a → FUN_00473824
			if (e.Tipo == 13 && e.Dueno < 8)
				Avistados.Remove(e.Dueno);   // FUN_0040c129: DAT_004c9354[dueño] = 0
			OlvidarAvistado(e.Id);
			SalirDeListasDeGrupo(e.Id);
			while (Adentro.FirstOrDefault(u => u.Trabajos.Enlace<Unidades.Edificio>(7) == e) is { } u)
			{
				u.Movil.Banderas = (Movil.Estado)((int)u.Movil.Banderas & ~0x80);
				u.Abortar();
				QuitarUnidad(u);
			}

			foreach (var t in TrabajosDeTodos())
				t.SoltarA(e, e.Objeto);
			Edificios.Remove(e);
			EdificiosPorId.Remove(e.Id);
			if (e.Objeto != null)
				Objetos.Remove(e.Id);
			Casas.RemoveAll(c => c.Id == e.Id);
			casasPorId = null;
		}

		/// <summary>DESTRUCCIÓN de un edificio (vslot 0x244(1) = FUN_0040baae; casa FUN_00461359 = ella + quitar sus civiles). Dos efectos de
		/// demolición en el centro (0x27c / + 1, capas 1 y 3); por cada celda de la huella que ocupa, en fila mayor, una espera sacada al azar
		/// del exe de una bolsa de n² valores (0…n−1, cada uno n veces) · 6: humo (FUN_004464e7), fragmentos de las armas 0x32 y 0x33
		/// (FUN_00444b99) y cráter; luego 0x32c (FUN_0040ba61: huella construible otra vez, máscara sin 0x100, sin partes, celdas de ocupación
		/// libres, re-inundación del territorio) y a la cola con +0x30 |= 4; la mina además restaura la zona (FUN_0043d369). Sin explota (el
		/// edificio que ya no cabe tras la mina), solo lo segundo. FRONTERA: el búnker o la rotonda con su arma montada (su 0x244 y
		/// FUN_004165a6). Puntuación, aviso y minimapa son presentación.</summary>
		void Destruir(Unidades.Edificio e) => Destruir(e, true);

		void Destruir(Unidades.Edificio e, bool explota)
		{
			int n = e.Huella, w = Mundo.Ancho * 24, h = Mundo.Alto * 24;
			var celdaEsquina = Mundo.Envolver(e.X, e.Y);
			if (e.Tipo is 6 or 8 && Ocupacion.En(celdaEsquina.X | celdaEsquina.Y << 8) is { } arma && arma != e.Objeto)
			{
				if (arma is Quieto { EsUnidad: true } q)
					MuereArmaMontada(q, explota);   // FUN_004165d6: primero el arma (0x164 = FUN_004164ca, el ocupante de su esquina)
				else if (UnidadDe(arma) is { } ua && Unidad.Defensa(ua.Tipo))
					MuereArmaMontada(ua, explota);   // la producida, que corre en el Motor
				else
				{
					FronteraCombate++;
					return;
				}
			}

			if (explota)
			{
				Explotar(e);
				SonarEn(9, e.Centro(Mundo));   // el sonido 9 en su centro (0xbc), antes del aviso
				AvisarCerca(Datos.Avisos.Destruccion[e.Tipo], e.Dueno, 5, e.Centro(Mundo));   // al final de FUN_0040baae, en su centro (0xbc)
			}
			if (e.Tipo == 0 && Casas.Find(c => c.Id == e.Id) is { } casa)
			{
				if (casa.Productor.Civiles != 0)   // 0x330 = FUN_00461202: puntúa sus civiles (9), con explosión suena el 8 en su centro y +0x49 = 0
				{
					PuntuarObjeto(e.Dueno, e.Objeto?.Px ?? 0, e.Objeto?.Py ?? 0, 9, casa.Productor.Civiles);
					if (explota)
						SonarEn(8, e.Centro(Mundo));
				}

				casa.Productor.Civiles = 0;
			}
			PuntuarObjeto(e.Dueno, e.Objeto?.Px ?? 0, e.Objeto?.Py ?? 0, 4, e.Tipo);   // FUN_0040baae → FUN_00462d1d(4, tipo)
			Desmontar(e);
			e.Banderas |= 4;   // 0x248 = FUN_00455ff5
			if (!Cola.Contains(e))
				Cola.Add(e);
			if (e.Tipo == 12)
				RestaurarZonaMina(e.X, e.Y, n);   // FUN_0040e109: tras FUN_0040baae
		}

		// MUERTE de la defensa montada (39–43, 0x244 = FUN_00416a1e): con explota, 0x264 (FUN_00418cbb: efecto diferido 0x78, fragmentos de
		// las armas 0x32 y 0x34) y el efecto diferido 0x23; su base (enlace 4) recupera las celdas que ella ocupaba (0x334 → 0x330 =
		// FUN_00416403; en la rotonda antes 0x338, una parte que la destrucción borra); FUN_00418b98: a la cola con +0x30 |= 4.
		void MuereArmaMontada(object arma, bool explota)
		{
			int w = Mundo.Ancho * 24, h = Mundo.Alto * 24;
			var (ax, ay) = Px(arma);
			short px = (short)ax, py = (short)ay;
			var ua = arma as Unidad;
			if (explota)
			{
				Efectos.Efecto.CrearDiferido(EfectosGlobales, 0x78, 1, px, py, 3, 0x40, 5, 0, w, h);
				foreach (var (n, a, dato) in new[] { (2, 0x32, 2), (3, 0x34, 5) })
					foreach (var f in Logica.Unidades.Proyectil.Fragmentos(Datos.Armas.Proyectil(a), n, px, py, dato, Azar, EfectoProyectil, w, h, Crt))
						Proyectiles.Insert(System.Math.Min(1, Proyectiles.Count), new Disparo { P = f, Arma = a, Espera = f.Dato });
				SonarEn(0xb, arma is Quieto qs ? qs.Celda : ua.Movil.Celda);   // 0x264 = FUN_00418cbb
				Efectos.Efecto.CrearDiferido(EfectosGlobales, 0x23, 5, px, py, 1, 0x40, 2, 0, w, h);
				// FUN_00418b98 con aviso: el de la muerte de su tipo (0x31a con la vslot 0x78), vida 3, en su celda
				var (tm, dm, cm) = arma is Quieto qa ? (qa.Tipo, qa.Dueno, qa.Celda) : (ua.Tipo, ua.Dueno, ua.Movil.Celda);
				AvisarCerca(AvisoMuerte(tm, arma is Quieto qb ? (uint)qb.BanderasObjeto : (uint)ua.Movil.Banderas), dm, 3, cm);
			}

			Unidades.Edificio b = null;
			if (arma is Quieto q0 && enlacesArchivo.TryGetValue(q0.Id, out var l) && l.FindIndex(r => r.Rol == 4) is var k && k >= 0)
				EdificiosPorId.TryGetValue(l[k].Id, out b);
			else if (ua != null)
				b = ua.Trabajos.Enlace<object>(4) switch { Unidades.Edificio e => e, Quieto qe when EdificiosPorId.TryGetValue(qe.Id, out var eq) => eq, _ => null };
			if (b != null)
				BaseRecupera(b);   // 0x334: rotonda FUN_004167bc, búnker FUN_004165cc
			if (arma is Quieto q)
			{
				q.BanderasObjeto |= 4;
				if (!Cola.Contains(q))
					Cola.Add(q);
			}
			else if (ua != null)   // FUN_00418b98: abortar (0x1ac), +0x30 |= 4 y a la cola
			{
				ua.Abortar();
				ua.Movil.Banderas |= (Movil.Estado)4;
				if (!Cola.Contains(ua))
					Cola.Add(ua);
			}
			// FUN_00418b98: la V1 Ramp (0x2b) cargada (+0x32 & 8) lanza su proyectil propio, el arma 0x1b sin atacante de su punto a su punto
			var (tv, bv) = arma is Quieto qv ? (qv.Tipo, qv.BanderasObjeto) : (ua?.Tipo ?? -1, ua != null ? (int)ua.Movil.Banderas : 0);
			if (tv == 0x2b && (bv & 0x80000) != 0)
				Proyectiles.Insert(System.Math.Min(1, Proyectiles.Count), new Disparo
				{
					P = Logica.Unidades.Proyectil.Disparar(Datos.Armas.Proyectil(0x1b), px, py, px, py, Azar, EfectoProyectil, w, h), Arma = 0x1b,
				});
			if (arma is Quieto qp)
				PuntuarBaja(qp.Tipo, qp.Dueno, qp.Px, qp.Py);   // FUN_00418b98 → FUN_00462d1d(2, tipo)
			else if (ua != null)
				PuntuarBaja(ua.Tipo, ua.Dueno, ua.Movil.Px, ua.Movil.Py);
		}

		/// <summary>vslot 0x334 de la base: rotonda FUN_004167bc — con una unidad en su esquina, 0x338(su rumbo) —; las dos, 0x330(ella) =
		/// FUN_00416403.</summary>
		void BaseRecupera(Unidades.Edificio b)
		{
			var o = Ocupacion.En(b.X | b.Y << 8);
			if (b.Tipo == 8 && o != null && EsUnidad(o))
				ParteRotonda(b, o switch { Quieto q => q.Rumbo, Movil m => m.Rumbo, _ => 0 });
			Reasignar(b, OcupanteDe(b));
		}

		object OcupanteDe(Unidades.Edificio b) => (object)b.Objeto ?? b;

		/// <summary>vslot 0x330 de la rotonda y el búnker = FUN_00416403(valor): las celdas de su huella (desde la esquina) ocupadas por quien
		/// ocupa la esquina pasan a <paramref name="valor"/>.</summary>
		void Reasignar(Unidades.Edificio b, object valor)
		{
			var esquina = Ocupacion.En(b.X | b.Y << 8);
			for (var dy = 0; dy < b.Huella; dy++)
				for (var dx = 0; dx < b.Huella; dx++)
				{
					var (cx, cy) = Mundo.Envolver(b.X + dx, b.Y + dy);
					if (Ocupacion.En(cx | cy << 8) == esquina)
						Ocupacion.Poner(cx | cy << 8, valor);
				}
		}
	}
}
