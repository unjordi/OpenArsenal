using System.Collections.Generic;
using System.Linq;
using OpenArsenal.Motor.Archivos;
using OpenArsenal.Motor.Unidades;
using Unidad = OpenArsenal.Motor.Unidades.Unidad;

namespace OpenArsenal.Motor
{
	// PARTIDA: el mundo de un escenario o partida guardada con sus objetos vivos y el bucle de objetos (FUN_0041c084), en el orden del
	// archivo. Hoy: los camiones (tipo 1) y los edificios a los que enlazan.
	public sealed partial class Partida : IPartidaFabrica, IPartidaInvestigacion, IPartidaAvisos, IPartidaBunker
	{
		public readonly Mundo Mundo;
		public readonly Ocupacion Ocupacion = new();
		public readonly List<Camion> Camiones = new();
		public readonly Dictionary<uint, IOcupante> Objetos = new();     // por id de objeto (+0x2c)
		public readonly int[] Finanzas = new int[8], Metal = new int[8], Combustible = new int[8];   // registros +0x2c/+0x30/+0x34
		public readonly int[] TopeFinanzas = new int[8], TopeMetal = new int[8], TopeCombustible = new int[8];   // 0x4c8784/8798/87ac (0 = 999999)
		public int ContadorRecuento = 0x19;                   // DAT_004b8090
		public bool DespachoEnRecuento;                       // el recuento corre la 0x1a8 de los campamentos (FUN_00426757) en su lugar de la lista
		public int ContadorCierre = 0x14;                     // DAT_004c83b0 (0x14 al iniciar, FUN_004084ca)
		public readonly Logica.Economia.LibroRecursos[] Libros = Enumerable.Range(0, 8).Select(_ => new Logica.Economia.LibroRecursos()).ToArray();
		public int Humano = -1;                               // campamento sin CPU
		public readonly int[] Roles;                                     // roles de enlace conservados (null = todos)
		public readonly uint[] Corren;                                   // unidades de tierra del archivo que corren (además de los submarinos)
		public int Ticks;
		public readonly List<Efectos.Efecto> EfectosGlobales = new();    // DAT_004cadc0 (FUN_004463c5: solo los persistentes del archivo)
		readonly byte[] diplomacia;

		public readonly List<Unidad> Unidades = new();                   // las que el archivo trae adentro y las creadas en la partida, en ese orden
		public readonly List<Unidad> Adentro = new();                    // la lista de ADENTRO (DAT_004c8e48), en su orden
		public readonly uint PrimerIdCreado;                             // id de la primera unidad creada en la partida (DAT_004c281c al cargar)
		/// <summary>Lista de TIERRA (DAT_004c8d08) en su orden: las unidades de la lista 0 del archivo (Camion o su ocupante quieto) y las
		/// creadas. El bucle de objetos la recorre en este orden. Como en el exe, la creada sigue en ella al entrar a su edificio y al salir
		/// (FUN_0042dc77) se agrega otra vez: queda DOS veces y corre dos ticks por cuadro.</summary>
		public readonly List<object> Tierra = new();
		/// <summary>Lista de VUELO (DAT_004c7e80) en su orden: las unidades de la lista 1 del archivo (aviones en vuelo, Quietos).</summary>
		public readonly List<object> Vuelo = new();
		/// <summary>Lista de los SUMERGIDOS (DAT_004d4af8) en su orden: la lista 2 del archivo (Quietos).</summary>
		public readonly List<object> Sumergidos = new();
		public readonly Logica.AzarExe Azar = new(0);                    // NOTA DEL REMAKE: al cargar se siembra con 0 (docs/diseno-juego.md §AZAR AL CARGAR)
		public readonly Logica.Unidades.Nombres Nombres;                 // bases de nombres (null = sin nombres)
		public uint SiguienteId;                                         // DAT_004c281c
		readonly byte[] baseNombres = new byte[8], comandante = new byte[8];   // registro +5 y +4 de cada jugador
		/// <summary>El nombre propio de una unidad o avión (+0x28) en la lista de nombres de la nacionalidad de su dueño (registro +5): vslot 0xd0; null sin nombres.</summary>
		public string NombrePropio(int dueno, int indice) => Nombres?.Nombre(baseNombres[dueno & 7], indice);
		readonly bool[] cpu = new bool[8];                                    // registro +1
		readonly ulong[] investigado, investigable;
		readonly byte[] altruismo = new byte[8];                              // registro +0x3e
		// FUN_00410e70 (al empezar la partida) pone en 0 los registros de jugador (0x4c84b8), de campamento (0x4c83b8) y de poder (0x4c8758)
		// antes de que el archivo los llene: aquí nacen en 0 (el nivel inicial 0 de Logica.Puntuacion.Dificultad.Inicial).
		// registro de poder de cada campamento (DAT_004c8758 + d·0x68): +0 nivel de dificultad (FUN_0041108d), +4 puesto por poder (FUN_00410ff6),
		// +8 poder (Σ vslot 0x10c de sus unidades), +0xc unidades, +0x10 edificios (tipos 0–10)
		public readonly int[] Nivel = new int[8], Puesto = new int[8], Poder = new int[8], CuentaUnidades = new int[8], CuentaEdificios = new int[8];
		public readonly ushort[] Agravios = new ushort[64];   // DAT_004c8ae8 [a·8 + b]: celdas de la huella de b en territorio de a (FUN_00411ab1)
		public readonly byte[] Contacto = new byte[64];       // registro +0x40 + b del campamento a (0x4c84f8)
		public int ContadorVictoria = 5;                      // DAT_004c83b1
		public bool Fin;                                      // 0x4c835a & 0x20: la partida acaba (victoria o derrota del local)
		public bool Terminada;                                // llegó a FUN_0044dfba (fin de partida; lo resuelve la presentación)
		readonly bool[] presente = new bool[8];               // registro +0
		readonly byte[] rangoJefe = new byte[8];               // registro +0x49
		readonly string[] nombreJefe = new string[8], ciudadJefe = new string[8];   // registro +0x15 y la ciudad del campamento
		readonly byte[] color = new byte[8];                  // registro +2

		/// <summary>Aviso del exe (FUN_00442d1c(id, dueño, vida, lugar, retardo)): cada llamada del tick, en orden (también las de otros dueños).</summary>
		public readonly List<(int Id, int Dueno, int Vida, int Lugar, int Retardo)> AvisosDelTick = new();

		/// <summary>La lista de avisos del jugador local (DAT_004ca3c0): id +0x72, vida +0x74, retardo +0x76, mostrado +0x78, lugar +0x80.</summary>
		public sealed class Aviso
		{
			public int Id, Vida, Retardo, Lugar;
			public bool Mostrado;
			/// <summary>El texto (+0x40) y el color (+0x7c) de un mensaje de texto (<see cref="AvisarTexto"/>); en los avisos por id, nulo y 0.</summary>
			public string Texto;
			public uint Color;
		}

		public readonly List<Aviso> ColaAvisos = new();
		public int ContadorAvisos;                            // DAT_004ca47c [INFER: 0 al cargar]
		readonly Dictionary<uint, Archivos.Unidad> archivoUnidades = new();
		/// <summary>Lo investigado por campamento (DAT_004d4178 + dueño·16), bits; lo guarda la partida guardada.</summary>
		internal ulong[] InvestigadoBits => investigado;

		/// <param name="roles">roles de enlace que se conservan (null = todos)</param>
		/// <param name="nombres">bases de nombres de las unidades (Archivos.BasesNombres)</param>
		/// <summary>La partida como la juega el juego, con todo encendido: corren todas las unidades de tierra del archivo y el recuento lleva la IA de los
		/// campamentos, sus grupos y el radar (FUN_00426757, FUN_004289bf, FUN_0040e3d7). Medida igual al exe 3000 ticks (TODO=1 de diferencial/prueba_partida_todos.py).</summary>
		public static Partida Completa(Escenario esc, ICollection<int> roles, Logica.Unidades.Nombres nombres)
		{
			var p = new Partida(esc, roles, nombres, esc.Unidades.Where(u => u.Lista == 0 && u.Tipo != 1).Select(u => u.Id).ToList());
			p.DespachoEnRecuento = p.GruposEnRecuento = p.RadarEnRecuento = true;
			return p;
		}

		/// <summary>El grupo de control (+0x50 del objeto, 0–9; 0xff = ninguno) de cada objeto por su id: lo trae el archivo (+0x4c…+0x51 de cada unidad) y
		/// lo escribe el guardado; la presentación lo cambia con las teclas de grupo.</summary>
		public readonly Dictionary<uint, byte> GrupoDeControl = new();

		public Partida(Escenario esc, ICollection<int> roles = null, Logica.Unidades.Nombres nombres = null, ICollection<uint> corren = null, bool misilesDelArchivo = true)
		{
			foreach (var u in esc.Unidades)
				if (u.B4c is { Length: > 4 } b && b[4] != 0xff)
					GrupoDeControl[u.Id] = b[4];
			// lo que el cargador del exe (FUN_00433008) deja distinto de lo leído; los nombres fuera de lista se sortean con el azar que
			// el exe trae de antes (la partida lo siembra después, FUN_0044f3be). NOTA DEL REMAKE: ese azar previo es el sembrado con 0
			// las bolsas parten completas aunque las bases vengan de una partida anterior: los nombres fuera de lista que sortea la normalización
			// salen de la misma bolsa que en una carga limpia
			nombres?.RestaurarBolsas(Enumerable.Range(0, nombres.Cantidad).ToDictionary(i => i, i => Enumerable.Range(1, System.Math.Max(0, nombres.Total(i) - 1)).ToArray()));
			esc.Normalizar(nombres, new Logica.AzarExe());
			try
			{
				origenBytes = Infra.GuardarPartida.Escribir(esc, true);   // para guardar la partida en curso (GuardarEnCurso)
			}
			catch (System.NullReferenceException)
			{
				origenBytes = null;   // un escenario armado a mano sin todos sus campos no se puede guardar
			}

			Mundo = new Mundo(esc);
			(Ocupacion.Ancho, Ocupacion.Alto) = (Mundo.Ancho, Mundo.Alto);
			Mundo.Ver = Ver;
			Mundo.SonidoEn = SonarEn;
			Roles = roles?.ToArray();
			Corren = corren?.ToArray();
			Nombres = nombres;
			SiguienteId = PrimerIdCreado = esc.SiguienteId;
			investigado = esc.Investigado;
			investigable = esc.Investigable;
			foreach (var j in esc.Jugadores)
				if (j.Indice is >= 0 and < 8)
				{
					(Finanzas[j.Indice], Metal[j.Indice], Combustible[j.Indice]) = ((int)j.Finanzas, (int)j.Metal, (int)j.Combustible);
					(baseNombres[j.Indice], comandante[j.Indice], cpu[j.Indice]) = (j.BaseNombres, j.Comandante, j.Cpu != 0);
					umbralReparacion[j.Indice] = j.B3c[3];   // registro +0x3f
					altruismo[j.Indice] = j.B3c[2];          // registro +0x3e
					Registro504[j.Indice] = j.Banderas;      // registro +0x4c (0x4c8504)
					presente[j.Indice] = j.Presente != 0;
					rangoJefe[j.Indice] = j.B48?[1] ?? 0;      // registro +0x49 (0x4c8501): rango del jefe
					color[j.Indice] = j.Color;
					(nombreJefe[j.Indice], ciudadJefe[j.Indice]) = (j.Nombre ?? "", j.Ciudad ?? "");
					if (j.B40 != null)
						System.Array.Copy(j.B40, 0, Contacto, j.Indice * 8, 8);
					nacion[j.Indice] = j.Nacion;             // registro +3 (DAT_004c84bb)
					(ciudadPos[j.Indice], ciudadPos2[j.Indice]) = (j.CiudadPos, j.CiudadPos2);   // 0x4c83d4 / 0x4c83d6 + j·0x20
					rutasNavales[j.Indice] = j.Lista2.Select(r => ((int)r.A, (int)r.B)).ToList();     // 0x4c83d0 + j·0x20 (FUN_00410933)
					planes[j.Indice] = j.Plan.ToList();                                                // 0x4c83cc + j·0x20 (FUN_004108b4), en orden de alta
					if (j.Presente != 0 && j.Cpu == 0 && Humano < 0)
						Humano = j.Indice;
				}
			foreach (var a in esc.Arboles)   // FUN_00472b4a: en el orden del archivo (FUN_004438e5 avanza el cursor), base +0x14 rehecha (FUN_004723c3)
			{
				var fila = a.Especie * 4 + a.Etapa;
				Plantas.Add(new Unidades.Planta
				{
					X = a.Celda & 0xff, Y = a.Celda >> 8, Px = (short)a.Px, Py = (short)a.Py, Especie = a.Especie, Etapa = a.Etapa, Cuadro = a.Cuadro,
					B1f = a.B1f, Vaiven = a.Vaiven, Espera = a.Espera, Raiz = a.Raiz,
					Base14 = fila < Logica.Terreno.Planta.Cuadros.Length ? Logica.Terreno.Planta.Cuadros[fila].Min : a.Sprite,
				});
			}
			diplomacia = esc.Diplomacia ?? new byte[64];
			Diplo = new DiplomaciaCpu(this, esc);
			foreach (var b in esc.Efectos)
				if (Efectos.Efecto.Persistente(b[16], b[18]))
					EfectosGlobales.Add(Efectos.Efecto.Leer(b));
			var edificios = EdificiosPorId;
			foreach (var b in esc.Edificios)
			{
				var q = new Quieto { Id = b.Id, EsUnidad = false, Dueno = b.Dueno, BanderasObjeto = (int)b.Banderas, Tipo = b.Tipo, Px = b.Px, Py = b.Py };
				var nuevo = Objetos.TryAdd(b.Id, q);
				var ed = new Unidades.Edificio(b.Tipo, b.X, b.Y)
				{
					Id = b.Id, Dueno = b.Dueno, DuenoOriginal = b.DuenoOriginal, Variante = b.Tipo is 3 or 5 or 10 ? b.Extra ?? 0 : 0,
					Encargo = b.B48, Cantidad = b.B49, Cupo = b.Cupo, Palabra20 = b.Palabra20, Palabra22 = b.Palabra22, Objeto = nuevo ? q : null, Vida = b.Vida,
				};
				if (!nuevo)
					ed.Banderas = b.Banderas;
				if (edificios.TryAdd(b.Id, ed))
				{
					if (b.Tipo == 13 && b.Dueno < 8)
						Avistados[b.Dueno] = new List<uint>(b.Miembros);   // FUN_004231e2: el campamento de su dueño (DAT_004c9354, vaciado al empezar por FUN_00422f93; lo registra también su alta 0x280 = FUN_0042323d) y su lista +0x4c
					if (b.Tipo == 14)
					{
						Grupos[b.Id] = new List<uint>(b.Miembros);   // el grupo de la IA y su lista +0x4c (la 0x218 del grupo = FUN_00423182 cambia cada id por su objeto: el Motor guarda los ids y los busca al usarlos)
						ed.Puntos = (ushort[])b.Reunion.Clone();
						ed.Fuerza86 = b.Fuerza86;
						ed.Ruta.AddRange(b.Ruta);
					}
					Edificios.Add(ed);
					ed.CrearPartes();   // FUN_0040e87f: vslot 0x298 de cada edificio cargado
				}

				if (nuevo && b.Tipo == 0)
				{
					var espera = b.Variables.FirstOrDefault(v => v.Clave == 0x14).Valor;
					Casas.Add(new Casa(b.Id, q, new Logica.Economia.Productor(0, 10, b.B49, esperaInicial: (short)espera, esCasa: true)));
				}
			}

			// FUN_0040a9d0 (al final de la carga, FUN_00433008): cada edificio territorial (0x64: tipos 0–10), en el orden de la lista
			// DAT_004c83a0, reclama su huella (0x2ac = FUN_0040a712) y el reparto se extiende 6 anillos (FUN_0040a8be, DAT_004b8092)
			// (cada paso del reparto = FUN_004318eb; una celda entra si FUN_0040a82e: libre o del mismo dueño y de tierra)
			Territorio = new Logica.Terreno.Territorio(Mundo.Ancho, Mundo.Alto);
			Territorio.Reinundar(Edificios.Where(e => e.Tipo <= 10).Select(e => (e.Dueno, e.X, e.Y, e.Huella)), 6,
				(x, y) => Logica.Terreno.TerrenoMutable.Banda(Mundo.Celda(x, y) & 0xff));

			// las que el archivo trae ADENTRO de algo (lista 3, DAT_004c8e48): unidades con su estado, en ese orden
			foreach (var a in esc.Unidades.Where(x => x.Lista == 3))
			{
				var u = Unidad.Restaurar(Mundo, Ocupacion, a);
				Cablear(u);
				var dueno = a.Dueno;
				u.Movil.EnGuerra = otro => EnGuerra(dueno, otro.Dueno);
				Unidades.Add(u);
				Adentro.Add(u);
				Objetos.TryAdd(a.Id, u.Movil);
			}

			// los SUBMARINOS del archivo (21 en tierra, 44 sumergidos) corren: unidades con su estado; y las de tierra cuyo id está en
			// `corren` (p. ej. los tanqueros del archivo, perilla TANQUEROS de la sonda)
			var subsArchivo = new Dictionary<uint, Unidad>();
			foreach (var a in esc.Unidades.Where(x => x.Tipo == 21 && x.Lista == 0 || x.Tipo == 44 && x.Lista == 2 || x.Lista == 0 && x.Tipo != 1 && corren != null && corren.Contains(x.Id)))
			{
				var u = Unidad.Restaurar(Mundo, Ocupacion, a);
				Cablear(u);
				var dueno = a.Dueno;
				u.Movil.EnGuerra = otro => EnGuerra(dueno, otro.Dueno);
				if (a.Tipo == 44)
					u.Movil.SumergidoEn = SumergidoConMeta;
				Unidades.Add(u);
				Objetos.TryAdd(a.Id, u.Movil);
				subsArchivo[a.Id] = u;
			}

			foreach (var u in esc.Unidades.Where(x => x.Tipo != 1 && x.Lista != 3))
				Objetos.TryAdd(u.Id, new Quieto
				{
					Id = u.Id, EsUnidad = true, Empujable = u.Tipo < 39 || u.Tipo == 44, Dueno = u.Dueno, BanderasObjeto = (int)u.Banderas,
					Tipo = u.Tipo, Px = u.Px, Py = u.Py, Celda = u.X | u.Y << 8, Rumbo = u.B4c[1], Velocidad = u.Vuelo?[0x13] ?? 0, Campo68 = u.B68,
					Siguiente = u.Vehiculo != null ? u.Vehiculo[0] : u.X | u.Y << 8, Base5c = u.Vehiculo != null ? u.Vehiculo[0] : 0, Combustible = u.Combustible,   // +0x5c = 0: las unidades del archivo que no corren: el exe las deja con +0x5c = 0 (medido en la reubicación de la activación)
				});
			foreach (var u in esc.Unidades.Where(x => x.Tipo == 1))
			{
				if (roles != null)
					u.Enlaces.RemoveAll(x => !roles.Contains(x.Rol));
				var c = Camion.Restaurar(Mundo, Ocupacion, u, id => edificios.TryGetValue(id, out var b) ? b : null);
				c.Id = c.Movil.IdObjeto = u.Id;
				var dueno = u.Dueno;
				c.Movil.Dueno = dueno;
				c.Movil.EnGuerra = otro => EnGuerra(dueno, otro.Dueno);
				c.Abonar = (_, k) =>
				{
					// FUN_00472e22, cuadro 3 de la descarga: humo 0x40 en la fundición (esquina + (2, 2) celdas, capa 1) y luego el abono
					var f = c.Fundicion;
					Efectos.Efecto.Crear(EfectosGlobales, 0x40, 1, (short)((f.X + 2) * 24), (short)((f.Y + 2) * 24), 1, 0x40, (byte)dueno, Mundo.Ancho * 24,
						Mundo.Alto * 24);
					Abonar(dueno, Logica.Economia.Recurso.Metal, k);
				};
				c.Repostar = () => Repostar(c, dueno);
				Cablear(c.Cuerpo);
				c.Servicio = c.Cuerpo.IrAServicio;   // 0x454 = FUN_0042e787, como las demás unidades
				c.Embarcar = g => g is Unidades.Edificio grupo && c.Cuerpo.SeguirGrupo(grupo);   // 0x468 del Truck = FUN_0042f30e (el enlace 0x12 es un grupo)
				Camiones.Add(c);
				Objetos.TryAdd(u.Id, c.Movil);
			}

			// unidades del archivo que no corren en el Motor (Quieto) con el golpe 0x178 = FUN_00419724 y la muerte de tierra (0x244 =
			// FUN_0042c17d: 0, 2–38 salvo el camión) o la de vuelo (FUN_00407b4d: 45–54), medidas en las vtables: su registro, para darles
			// cuerpo al golpearlas; las defensas montadas 39–43 (golpe FUN_00416a84, muerte FUN_00416a1e) y el sumergido 44 (muerte FUN_00470a39).
			foreach (var x in esc.Unidades.Where(x => x.Lista != 3 && x.Tipo is >= 0 and <= 54 && x.Tipo != 1))
				if (Objetos.TryGetValue(x.Id, out var o) && o is Quieto { EsUnidad: true })
					archivoQuietos[x.Id] = x;

			foreach (var x in esc.Unidades)   // el registro del archivo de cada unidad (la fuerza 0x10c de las que no tienen cuerpo)
				archivoUnidades.TryAdd(x.Id, x);

			foreach (var u in esc.Unidades.Where(x => x.Lista == 0))
				Tierra.Add(u.Tipo == 1 ? Camiones.Find(c => c.Id == u.Id) : subsArchivo.TryGetValue(u.Id, out var sa) ? sa : Objetos[u.Id]);
			foreach (var u in esc.Unidades.Where(x => x.Lista == 1))
				Vuelo.Add(Objetos[u.Id]);
			foreach (var u in esc.Unidades.Where(x => x.Lista == 2))
				Sumergidos.Add(Objetos[u.Id]);

			foreach (var a in esc.Unidades.Where(x => x.Lista == 3 || subsArchivo.ContainsKey(x.Id)))
				if (Objetos[a.Id] is Movil m && Unidades.Find(x => x.Movil == m) is { } u)
					u.Trabajos.ImportarDelArchivo(a.Trabajos.Select(t => (int)t), a.Variables.Select(v => ((int)v.Clave, (int)v.Valor)),
						a.Enlaces.Select(e => ((int)e.Rol, PorId(e.Id))));

			// pila, variables y enlaces de los edificios (los enlaces, a sus objetos); los del archivo de cada objeto, para consultarlos
			foreach (var b in esc.Edificios)
				if (edificios.TryGetValue(b.Id, out var ed) && ed.Tipo == b.Tipo)
					ed.Trabajos.ImportarDelArchivo(b.Trabajos.Select(t => (int)t), b.Variables.Select(v => ((int)v.Clave, (int)v.Valor)),
						b.Enlaces.Select(e => ((int)e.Rol, PorId(e.Id))));
			foreach (var o in esc.Unidades.Cast<Objeto>().Concat(esc.Edificios))
				enlacesArchivo.TryAdd(o.Id, o.Enlaces.Select(e => (e.Rol, e.Id)).ToList());

			// nombres al cargar (FUN_0044f0e2): bolsas rearmadas y, por las 4 listas de unidades en su orden, cada nombre válido sale de la
			// bolsa de la base de su dueño (FUN_0044f05a); fuera de rango sortea uno nuevo
			RearmarBolsasNombres();
			if (Nombres != null)
				foreach (var u in esc.Unidades.OrderBy(x => x.Lista))
					if (u.Dueno < 8)
						Nombres.AlCargar(baseNombres[u.Dueno], u.Nombre, Unidad.SinNombre(u.Tipo), Azar);

			// rejilla de ids del archivo (FUN_00459297): 0xffffffff = reservada; un id sin objeto se deja vacío
			Ocupacion.Limpiar();
			if (esc.IdsObjeto != null)
				for (var i = 0; i < esc.IdsObjeto.Length; i++)
				{
					var id = esc.IdsObjeto[i];
					var celda = (i % Mundo.Ancho) | (i / Mundo.Ancho) << 8;
					if (id == 0xffffffff)
						Ocupacion.Reservar(celda);
					else if (id != 0 && Objetos.TryGetValue(id, out var o))
						Ocupacion.Poner(celda, o);
				}

			if (misilesDelArchivo)
				CargarMisiles(esc);
		}

		readonly Dictionary<uint, List<(ushort Rol, uint Id)>> enlacesArchivo = new();

		readonly Dictionary<uint, Archivos.Unidad> archivoQuietos = new();
		readonly Dictionary<Quieto, Unidad> cuerpos = new();
		readonly Dictionary<Unidad, Quieto> deCuerpo = new();

		/// <summary>El CUERPO de una unidad del archivo que no corre en el Motor (Quieto de tierra): su registro restaurado (vida, XP, dueño,
		/// enlaces, posición) sin ocupar celda (la ocupa el Quieto), para el golpe y la muerte; null si su clase no tiene la muerte de tierra.</summary>
		internal Unidad CuerpoDe(Quieto q)
		{
			if (cuerpos.TryGetValue(q, out var c))
				return c;
			if (!archivoQuietos.TryGetValue(q.Id, out var a))
				return null;
			c = Unidad.Restaurar(Mundo, Ocupacion, a);
			c.Dueno = c.Movil.Dueno = q.Dueno;   // el dueño de ahora (el intercambio de jugadores y la casa convertida lo cambian), no el del archivo
			c.Trabajos.ImportarDelArchivo(a.Trabajos.Select(t => (int)t), a.Variables.Select(v => ((int)v.Clave, (int)v.Valor)),
				(enlacesArchivo.TryGetValue(q.Id, out var la) ? la : a.Enlaces).Select(e => ((int)e.Rol, PorId(e.Id))));
			cuerpos[q] = c;
			c.Reportar = ReporteAtaque;   // los cuerpos no pasan por Cablear
			c.EsCpu = () => c.Dueno < 8 && cpu[c.Dueno];   // vslot 0xe8 (registro +1), también en los cuerpos
			deCuerpo[c] = q;
			return c;
		}

		/// <summary>El cuerpo (vida, XP, banderas) de una unidad del archivo que no corre en el Motor, o null.</summary>
		public Unidad Cuerpo(uint id) => Objetos.TryGetValue(id, out var o) ? o is Quieto q ? CuerpoDe(q) : UnidadDe(o) : null;   // la unidad del archivo que corre (submarino) es su propio cuerpo

		internal IEnumerable<(Quieto Q, Unidad Cuerpo)> Cuerpos() => cuerpos.Select(x => (x.Key, x.Value));

		/// <summary>Vida (+0x26) de una unidad del archivo que no corre en el Motor: la de su cuerpo si ya la golpearon; si no, la del archivo.</summary>
		public int VidaDelArchivo(uint id) => Objetos.TryGetValue(id, out var o) && o is Quieto q && cuerpos.TryGetValue(q, out var c) ? c.Vida
			: archivoQuietos.TryGetValue(id, out var a) ? a.Vida : -1;

		/// <summary>Los aviones de la lista de vuelo en su orden: id, vida, +0x30, +0x6f, px, py, +0x4e, +0x52, etapa +0x6c, altura +0x73 y
		/// sprite +0x14 (los que corren en el Motor, los suyos; con cuerpo si ya los golpearon; si no, los del archivo).</summary>
		public IEnumerable<(uint Id, int Vida, int Banderas, int Velocidad, int Px, int Py, int Espera, int Combustible, int Etapa, int Altura,
			int Sprite)> EstadoVuelo() => Vuelo.Where(o => o is Quieto or Avion).Select(o =>
			o is Avion av
				? (av.Id, av.Vida, (int)av.Banderas, (int)av.Velocidad, (int)av.Px, (int)av.Py, (int)av.Giro, (int)av.Combustible, (int)av.Etapa,
					(int)av.Altura73, av.Sprite)
				: o is Quieto q && cuerpos.TryGetValue(q, out var c)
					? (q.Id, c.Vida, q.BanderasObjeto, q.Velocidad, q.Px, q.Py, c.Movil.EsperaGiro, c.Movil.Combustible, (int)c.Vuelo[0x10],
						(int)c.Vuelo[0x17], c.Sprite)
					: archivoQuietos.TryGetValue(((Quieto)o).Id, out var a)
						? (((Quieto)o).Id, a.Vida, ((Quieto)o).BanderasObjeto, ((Quieto)o).Velocidad, ((Quieto)o).Px, ((Quieto)o).Py, a.B4c[2], a.Combustible,
							a.Vuelo[0x10], a.Vuelo[0x17], a.Sprite)
						: (((Quieto)o).Id, 0, ((Quieto)o).BanderasObjeto, ((Quieto)o).Velocidad, ((Quieto)o).Px, ((Quieto)o).Py, 0, 0, 0, 0, 0));
		public readonly uint[] Registro504 = new uint[8];   // 0x4c8504 + d·0x54 (hoy solo el bit 0x4000 que marca la producción)
		public byte[] Diplomacia => diplomacia;

		// los camiones CREADOS en la partida (el Truck producido): su cuerpo va a Unidades y a la lista de adentro, el Camion a la de tierra
		readonly Dictionary<Unidad, Camion> camionDe = new();
		internal object EnLista(Unidad u) => camionDe.TryGetValue(u, out var c) ? c : u;

		/// <summary>Un camión creado (no del archivo) sobre ese móvil, cableado como los del archivo con su dueño del momento.</summary>
		internal Camion NuevoCamion(Movil m)
		{
			var c = new Camion(Mundo, m) { BaseSprite = Datos.Unidades.Sprite[1] };
			camionDe[c.Cuerpo] = c;
			c.Movil.EnGuerra = otro => EnGuerra(c.Cuerpo.Dueno, otro.Dueno);
			c.Abonar = (_, k) =>
			{
				var f = c.Fundicion;
				Efectos.Efecto.Crear(EfectosGlobales, 0x40, 1, (short)((f.X + 2) * 24), (short)((f.Y + 2) * 24), 1, 0x40, (byte)c.Cuerpo.Dueno, Mundo.Ancho * 24,
					Mundo.Alto * 24);
				Abonar(c.Cuerpo.Dueno, Logica.Economia.Recurso.Metal, k);
			};
			c.Repostar = () => Repostar(c, c.Cuerpo.Dueno);
			Cablear(c.Cuerpo);
			c.Servicio = c.Cuerpo.IrAServicio;
			c.Embarcar = g => g is Unidades.Edificio grupo && c.Cuerpo.SeguirGrupo(grupo);
			return c;
		}
		readonly List<(byte Tipo, byte Variante, ushort Pos)>[] planes = new List<(byte, byte, ushort)>[8];   // plan de construcción de cada jugador

		bool IPartidaBunker.UnidadEn(int x, int y)
		{
			var (ex, ey) = Mundo.Envolver(x, y);
			return Ocupacion.En(ex | ey << 8) is Movil or Quieto { EsUnidad: true };
		}

		bool IPartidaBunker.EsCpu(int dueno) => dueno < 8 && cpu[dueno];
		int IPartidaBunker.PlanDefensa(int dueno, int tipo, int celda) =>
			dueno < 8 && planes[dueno]?.FirstOrDefault(x => x.Tipo == tipo && x.Pos == celda) is { Tipo: var t } p && t == tipo ? p.Variante : 0xff;
		uint IPartidaBunker.Stock(int dueno, Logica.Economia.Recurso r) => (uint)Reg(r)[dueno & 7];
		public readonly DiplomaciaCpu Diplo;                  // cola, historial y respuestas de la CPU (FUN_004161c4 en el recuento)
		internal bool Presente(int d) => presente[d];          // registro +0
		internal bool EsCpu(int d) => d < 8 && cpu[d];         // registro +1
		internal void DestruirPorDiplomacia(Unidades.Edificio e) => Destruir(e);   // 0x244(1) desde FUN_00414e1f

		int[] Reg(Logica.Economia.Recurso r) => r switch
		{
			Logica.Economia.Recurso.Finanzas => Finanzas,
			Logica.Economia.Recurso.Metal => Metal,
			_ => Combustible,
		};

		// vslot 0x120 = FUN_00454909: anota el gasto; ¿alcanza? (si no, 0x11c avisa)
		bool IPartidaFabrica.Verificar(int dueno, Logica.Economia.Recurso r, int cantidad)
		{
			if (Libros[dueno & 7].Verificar(r, cantidad, Reg(r)[dueno & 7]))
				return true;
			Falta(dueno, r);
			return false;
		}

		// vslot 0x11c = FUN_00454890, sin alcance: aviso 0xfe (finanzas) / 0xfb (metal) / 0xfc (combustible), vida 0x28
		void Falta(int dueno, Logica.Economia.Recurso r) =>
			Avisar(r == Logica.Economia.Recurso.Finanzas ? 0xfe : r == Logica.Economia.Recurso.Metal ? 0xfb : 0xfc, dueno, 0x28, 0xffff, 0);

		// vslot 0x128 = FUN_00454964: resta, sin bajar de 0
		void IPartidaFabrica.Cobrar(int dueno, Logica.Economia.Recurso r, int cantidad)
		{
			var v = Reg(r);
			var n = cantidad & 0xffff;
			v[dueno & 7] = (uint)v[dueno & 7] < (uint)n ? 0 : v[dueno & 7] - n;
		}

		void IPartidaFabrica.Abonar(int dueno, Logica.Economia.Recurso r, int cantidad) => Abonar(dueno, r, cantidad);
		void IPartidaFabrica.MarcarRegistro504(int dueno, uint bits) => Registro504[dueno & 7] |= bits;
		void IPartidaFabrica.MarcarAgresion(int agresor, int victima)
		{
			if (agresor < 8 && victima < 8)
				diplomacia[agresor * 8 + victima] |= 4;
		}

		object IPartidaFabrica.Objeto(uint id) => PorId(id);

		bool IPartidaFabrica.Enlace(object o, int rol, out object destino)
		{
			destino = null;
			switch (o)
			{
				case Unidades.Edificio e:
					destino = e.Trabajos.Enlace<object>(rol);
					return destino != null;
				case Movil m when Camiones.Find(c => c.Movil == m) is { } c:
					destino = c.Trabajos.Enlace<object>(rol);
					return destino != null;
				case Movil m when UnidadDe(m) is { } un:   // una unidad que corre (creada o submarino del archivo)
					destino = un.Trabajos.Enlace<object>(rol);
					return destino != null;
				case Quieto q when cuerpos.TryGetValue(q, out var cq):   // del archivo ya golpeada: sus enlaces viven en su cuerpo
					destino = cq.Trabajos.Enlace<object>(rol);
					return destino != null;
				case Quieto q when !q.EsUnidad && EdificiosPorId.TryGetValue(q.Id, out var eq):   // el edificio de la rejilla: sus enlaces vivos (los del archivo ya se importaron)
					destino = eq.Trabajos.Enlace<object>(rol);
					return destino != null;
				case Quieto q when enlacesArchivo.TryGetValue(q.Id, out var l) && l.Exists(x => x.Rol == rol):
					destino = PorId(l.Find(x => x.Rol == rol).Id);
					return true;
			}

			return false;
		}

		int IPartidaFabrica.DuenoDe(object o) => o switch
		{
			Unidades.Edificio e => e.Dueno,
			IOcupante q => q.Dueno,
			Unidad u => u.Dueno,   // el exe lee el +0x1c de cualquier objeto: el blanco del enlace 0 de una defensa puede ser una Unidad
			_ => 0xff,
		};

		/// <summary>El objeto con ese id: un edificio, un ocupante, o el id mismo si no hay ninguno.</summary>
		public object PorId(uint id) => EdificiosPorId.TryGetValue(id, out var e) ? e : Objetos.TryGetValue(id, out var o) ? o : id;

		/// <summary>Abono (vslot 0x124 = FUN_00454987): anota el ingreso, suma y recorta al tope del recurso (0 = 999999).</summary>
		void Abonar(int dueno, Logica.Economia.Recurso r, int cantidad)
		{
			var d = dueno & 7;
			Libros[d].Ingresar(r, cantidad);
			var (valor, tope) = r switch
			{
				Logica.Economia.Recurso.Finanzas => (Finanzas, TopeFinanzas),
				Logica.Economia.Recurso.Metal => (Metal, TopeMetal),
				_ => (Combustible, TopeCombustible),
			};
			valor[d] += cantidad & 0xffff;
			var t = tope[d] == 0 ? 999999 : tope[d];
			if (t < valor[d])
				valor[d] = t;
		}

		Mundo IPartidaFabrica.Mundo => Mundo;

		bool IPartidaInvestigacion.Investigable(int dueno, int tecnologia) =>
			dueno < 8 && tecnologia < 64 && (investigable[dueno] >> tecnologia & 1) != 0;
		ulong IPartidaInvestigacion.InvestigadoDe(int dueno) => dueno < 8 ? investigado[dueno] : 0;
		void IPartidaInvestigacion.AltaInvestigado(int dueno, int tecnologia)
		{
			if (dueno < 8 && tecnologia < 64)
				investigado[dueno] |= 1UL << tecnologia;
		}
		bool IPartidaInvestigacion.Cpu(int dueno) => dueno < 8 && cpu[dueno];
		/// <summary>La vslot 0x198 del objeto enfocado (la pone la presentación, que es quien tiene el enfoque).</summary>
		public System.Action RearmarRecuadro = () => { };
		/// <summary>La vslot 0x198 de un objeto (Unidad, Edificio, Avion u ocupante): rearma su recuadro, que el menú solo abre si es del local y el
		/// enfocado. La pone la presentación.</summary>
		public System.Action<object> RearmarObjeto = _ => { };
		void IPartidaFabrica.Rearmar(object o) => RearmarObjeto(o);
		void IPartidaInvestigacion.RearmarEnfocada(int dueno)
		{
			if (dueno == Local)
				RearmarRecuadro();
		}
		uint IPartidaInvestigacion.Finanzas(int dueno) => (uint)Finanzas[dueno & 7];
		int IPartidaInvestigacion.Altruismo(int dueno) => altruismo[dueno & 7];
		uint IPartidaInvestigacion.Registro504(int dueno) => Registro504[dueno & 7];
		IReadOnlyList<Unidades.Edificio> IPartidaInvestigacion.EdificiosEnOrden => Edificios;
		Logica.IAzar IPartidaInvestigacion.Azar => Azar;

		/// <summary>FUN_00454a97: la tecnología del tipo (+0x2f de la tabla; 0xff = ninguna) está investigada por el dueño.</summary>
		public bool PuedeFabricarTipo(int dueno, int tipo) => Datos.Unidades.Tecnologia[tipo] == 0xff || ((IPartidaFabrica)this).Investigado(dueno, Datos.Unidades.Tecnologia[tipo]);

		/// <summary>vslot 0x230 = FUN_00455c98 (<see cref="IPartidaFabrica.FijarPasos"/>): 0 en el editor; la mitad con la opción de partida 0x4c835b &amp; 1 para el jugador local.</summary>
		public void FijarPasos(Unidades.Trabajos t, int dueno, int pasos)
		{
			t.Fijar(10, pasos);
			t.Fijar(9, ModoEditor ? 0 : OpcionNivelLocal && dueno == JugadorLocalEfectivo ? (ushort)pasos >> 1 : pasos);
		}

		void IPartidaFabrica.FijarPasos(Unidades.Trabajos t, int dueno, int pasos) => FijarPasos(t, dueno, pasos);

		bool IPartidaFabrica.Investigado(int dueno, int tecnologia) =>
			dueno < 8 && tecnologia < 64 && (investigado[dueno] >> tecnologia & 1) != 0;

		// medido igual al exe (docs/diferenciales.tsv): FUN_00418261 (constructor de la clase por la fábrica); FUN_00418273 (constructor de la clase por la fábrica); FUN_00418285 (constructor de la clase por la fábrica); FUN_00418297 (constructor de la clase por la fábrica); FUN_004182a9 (constructor de la clase por la fábrica); FUN_004182d7 (constructor de la clase por la fábrica); FUN_00419867 (constructor de la clase por la fábrica); FUN_00419c12 (constructor de la clase por la fábrica); FUN_0041a801 (constructor de la clase por la fábrica); FUN_0041a96c (constructor de la clase por la fábrica); FUN_0041a9bc (constructor de la clase por la fábrica); FUN_0041ac1a (constructor de la clase por la fábrica); FUN_004678e6 (constructor de la clase por la fábrica)
		Unidad IPartidaFabrica.CrearUnidad(int tipo, int dueno, int duenoOriginal, int celda, int rumbo)
		{
			if (Unidad.Defensa(tipo))   // su 0x268 es FUN_0041696d: el alta de la defensa sobre el edificio de su celda
				return CrearArmaMontada(tipo, dueno, duenoOriginal, celda, rumbo);
			// 0x268 = FUN_0042c37a: celda (+0x34, +0x5c, +0x48, +0x5e), centro de la celda en px, vida +0x26, combustible +0x52 y sprite +0x14
			// de la tabla, rumbo +0x4c/+0x4d, torreta 0x320, y a la rejilla solo si la celda está libre
			var m = new Movil(Mundo, Ocupacion, tipo, celda & 0xff, celda >> 8, rumbo, Datos.Unidades.CostoCombustible[tipo], Ocupacion.Libre(celda))
			{
				Dueno = dueno,
			};
			m.EnGuerra = otro => EnGuerra(dueno, otro.Dueno);
			// la fábrica FUN_00417936 construye la clase: base de unidad FUN_0041831d (+0x48…+0x58 en 0, tipo +0x50 = 0xff) y la de cada clase
			// (FUN_00405373 vuelo, 00418261, 00418273, 00418285, 00418297, 004182a9, 004182d7, 00419867, 00419c12, 0041a801, 0041a96c,
			// 0041a995, 0041a9bc, 0041ac1a, 004678e6, 00418211, 004181ff, 0041a9dc: su vtable, la capa de dibujo +9 y +0x6c… en 0; los posados
			// 29–38 por Aircraft FUN_0041a0fe y sus clases FUN_0041822b, 0041823d, 0041824f…: +0x70 = 0x28, Unidad.TorretaInicial); lo demás
			// lo pone 0x268
			Ver(celda & 0xff, celda >> 8, tipo, dueno, true);   // la 0x190(1) al final de FUN_0042c37a
			if (Unidad.NaceVacio(tipo))   // el constructor del transporte, el portaaviones y el aerodeslizador: +0x30 = 0x40 (vacío), medido con FUN_0041adfe
				m.Banderas |= (Movil.Estado)0x40;
			var camion = tipo == 1 ? NuevoCamion(m) : null;   // el Truck producido corre como camión (su despacho FUN_00473011)
			var u = camion?.Cuerpo ?? new Unidad(tipo, m);
			(u.Dueno, u.DuenoOriginal, u.Vida, u.Sprite) = (dueno, duenoOriginal, Datos.Unidades.VidaMax[tipo], Datos.Unidades.Sprite[tipo]);
			u.FijarTorreta(rumbo);
			if (camion == null)
				Cablear(u);
			m.IdObjeto = u.Id = SiguienteId++;                                                    // 0xc8 = FUN_0045471e
			if (camion != null)
				camion.Id = u.Id;
			if (!Unidad.SinNombre(tipo) && Nombres != null && dueno < 8)                          // 0xcc = FUN_00454ace
				u.Nombre = Nombres.Sacar(baseNombres[dueno], Azar);                                  // FUN_0044331a (con FUN_00411515): al azar de la bolsa (vacía → rearmada)
			if (dueno < 8)                                                                        // 0xd4 = FUN_00419b1f
				u.Xp.AplicarComandante(comandante[dueno], Datos.Unidades.Dominio[tipo], Unidad.Armada(tipo));
			Registro504[dueno & 7] |= 0x20;                                                       // 0x12c(0x20) = FUN_00454a24
			Unidades.Add(u);
			Tierra.Insert(System.Math.Min(1, Tierra.Count), EnLista(u));   // FUN_004438e5 con el cursor en el primero: entra segunda
			Objetos[u.Id] = m;
			return u;
		}

		void IPartidaFabrica.MeterAdentro(Unidad u)
		{
			Adentro.Insert(System.Math.Min(1, Adentro.Count), u);   // FUN_004438e5 con el cursor en el primero: entra segunda
			if (!Cola.Contains(u))
				Cola.Add(u);   // y a la cola DAT_004d3568 sin la bandera 4: FUN_004560c6 la saca de las otras listas
		}

		Unidad IPartidaFabrica.AdentroDe(Unidades.Edificio e) => Adentro.Find(u => u.Trabajos.Enlace<Unidades.Edificio>(7) == e);

		void IPartidaFabrica.Sacar(Unidad u, Unidades.Edificio e, int destino, int rumbo)
		{
			var m = u.Movil;
			if (Adentro.Remove(u))
			{
				// FUN_0042dc77: +0x30 &= 0xfe7f; repone el combustible hasta el de la tabla cobrándolo (vslot 0x11c: si falta, solo sube a 100)
				m.Banderas &= ~(Movil.Estado)0x180;
				var falta = (ushort)(Datos.Unidades.CostoCombustible[u.Tipo] - m.Combustible);
				if ((uint)Combustible[u.Dueno & 7] >= falta)
				{
					m.Combustible = (ushort)(m.Combustible + falta);
					((IPartidaFabrica)this).Cobrar(u.Dueno, Logica.Economia.Recurso.Combustible, falta);
				}
				else
				{
					Falta(u.Dueno, Logica.Economia.Recurso.Combustible);
					if (m.Combustible < 100)
						m.Combustible = 100;
				}
				Tierra.Insert(System.Math.Min(1, Tierra.Count), EnLista(u));
			}

			u.Trabajos.Enlazar(7, e);
			var w = new Logica.Unidades.EstadoObjeto { Actual = e.Palabra20, Anterior = e.Palabra22 };
			w.Poner(0x40);
			(e.Palabra20, e.Palabra22) = (w.Actual, w.Anterior);
			m.SalirHacia(e, destino, rumbo);
			u.FijarTorreta(rumbo);
			ArmarFinSalida(u);
		}

		/// <summary>Al terminar de salir (FUN_0042db96): quita el enlace 7, +9 = 2 (ya lo es), 0x190(1) (explora si es aliado del local) y 0x3e4 = FUN_0042f2a8:
		/// la CPU (vslot 0xe8 = registro +1) no hace nada; el humano, con el grupo del edificio (0x1a4 = FUN_0040f354 → FUN_004258fa) con
		/// ruta y si está en su punto 4 (+0x80), empuja 0x49 (ir al punto de reunión, <see cref="Unidad"/>).</summary>
		internal void ArmarFinSalida(Unidad u)
		{
			u.Movil.AlTerminarSalida = () =>
			{
				u.Trabajos.Desenlazar(7);
				Ver(u.Movil.Celda & 0xff, u.Movil.Celda >> 8, u.Tipo, u.Dueno, true);   // 0x190(1)
				IrAReunion(u);
			};
		}

		// 0x3e4 = FUN_0042f2a8: la CPU (0xe8) nada; el humano, con el grupo del edificio del enlace 4 (0x1a4 = FUN_0040f354) con ruta y si
		// está en su punto 4 (+0x80), empuja 0x49
		void IrAReunion(Unidad u)
		{
			if (cpu[u.Dueno & 7] || u.Trabajos.Enlace<object>(4) is not Unidades.Edificio b)
				return;
			var g = GrupoDe(b.Dueno, b);
			if (g != null && g.Ruta.Count != 0 && u.Movil.Celda == g.Puntos[4])
				u.Trabajos.Empujar(0x49);
		}

		/// <summary>FUN_004258fa sobre la lista DAT_004d6628 (los grupos de la IA de dueño humano, en el orden del archivo): el del dueño
		/// cuya celda es la del edificio.</summary>
		internal Unidades.Edificio GrupoDe(int dueno, Unidades.Edificio b) =>
			Edificios.FirstOrDefault(g => g.Tipo == 14 && g.Dueno < 8 && !cpu[g.Dueno] && g.X == b.X && g.Y == b.Y && g.Dueno == dueno);

		/// <summary>FUN_00411a22: bit 1 de la matriz de diplomacia [a][b].</summary>
		public bool EnGuerra(int a, int b) => a < 8 && b < 8 && (diplomacia[a * 8 + b] >> 1 & 1) != 0;

		public readonly Dictionary<uint, Unidades.Edificio> EdificiosPorId = new();

		/// <summary>Territorio (rejilla DAT_004ca1c8 y contadores DAT_004c876c + 0x68·dueño).</summary>
		public Logica.Terreno.Territorio Territorio { get; private set; }
		public readonly List<Unidades.Edificio> Edificios = new();    // lista DAT_004c83a0, en el orden del archivo

		/// <summary>Lo que quien maneja la partida corre al empezar el tick, tras vaciar <see cref="AvisosDelTick"/> (p. ej. las fases de la IA
		/// de la sonda, cuyos avisos cuentan en este tick).</summary>
		public System.Action AlEmpezarTick;

		/// <summary>Lo que corre al empezar el tick, antes de vaciar <see cref="SonidosDelTick"/>: lo que una orden pidió sonar entre dos ticks (la
		/// demolición de un edificio desde su menú) llega al mezclador en vez de perderse con la lista.</summary>
		public System.Action AntesDeLimpiarSonidos;

		public void Tick()
		{
			AntesDeLimpiarSonidos?.Invoke();
			AvisosDelTick.Clear();
			TextosPuntos.Clear();
			SonidosDelTick.Clear();
			SalenDeLaSeleccion.Clear();
			SalenObjetosDeLaSeleccion.Clear();
			VerterPendiente();
			RecibirVeteranos();         // comando 0x19 (FUN_0044d6e9)
			RecibirGuias();             // comando 10 (FUN_0044ded1)
			Diplo.RecibirSalientes();   // la bomba de la sesión local (FUN_0044ebd3 → FUN_0044e3e8: comando 0xb, FUN_00416029)
			AlEmpezarTick?.Invoke();
			ProcesarCola();
			if (EnfriamientoVoz > 1)   // FUN_0041c084: el enfriamiento de las voces
				EnfriamientoVoz -= 2;
			foreach (var o in Tierra.ToArray())
				switch (o)
				{
					case Camion c:
						c.Tick();
						break;
					case Unidad u:
						u.Tick();
						break;
				}
			TickVuelo();
			TickSumergidos();
			foreach (var e in Edificios.ToList())   // FUN_0041c084, al final: las partes de cada edificio, también las del construido en este tick (DAT_004c83ac ya lo cuenta)
				Efectos.Efecto.TickLista(e.Partes, Mundo.Ancho * 24, Mundo.Alto * 24);
			ProcesarCola();
			Recuento();
			TickProyectiles();
			ProcesarCola();
			if (ConPlantas)
				TickPlantas();   // FUN_004727f1
			Efectos.Efecto.TickLista(EfectosGlobales, Mundo.Ancho * 24, Mundo.Alto * 24);  // bucle principal, tras el recuento
			TickAvisos();
			Ticks++;
		}

		/// <summary>Cola DAT_004d3568: las muertas (+0x30 &amp; 4) y las que entraron a un edificio, por procesar en FUN_004560c6.</summary>
		public readonly List<object> Cola = new();

		Logica.Terreno.TerrenoMutable terreno;

		// la rejilla del Mundo vista por Logica.TerrenoMutable: toroidal (FUN_00430ce6 envuelve) y con la erosión en su bit 0x400
		sealed class MapaMundo : Logica.Terreno.IMapaTerreno, Logica.Terreno.IErosionEnRejilla
		{
			readonly Mundo m;
			public MapaMundo(Mundo m) => this.m = m;
			public int Ancho => m.Ancho;
			public int Alto => m.Alto;
			public bool Dentro(int x, int y) => true;
			public int Tile(int x, int y) => m.Celda(x, y) & 0xff;
			public void Poner(int x, int y, int codigo) => m.PonerCelda(x, y, (m.Celda(x, y) & 0xff00) | codigo);   // FUN_00430dd9
			public bool Erodible(int x, int y) => (m.Celda(x, y) & 0x400) != 0;
			public void PonerErodible(int x, int y, bool si) => m.PonerCelda(x, y, si ? m.Celda(x, y) | 0x400 : m.Celda(x, y) & ~0x400);
		}

		Dictionary<uint, Casa> casas => casasPorId ??= Casas.ToDictionary(c => c.Id);
		Dictionary<uint, Casa> casasPorId;

		public sealed record Casa(uint Id, Quieto Objeto, Logica.Economia.Productor Productor);
		public readonly List<Casa> Casas = new();
	}
}
