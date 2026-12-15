using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Motor.Unidades;


namespace OpenArsenal.Motor.Archivos
{
	/// <summary>Partida guardada PROPIA (JSON abierto, "openarsenal-partida" v1): referencia al escenario o partida original (terreno,
	/// edificios y objetos quietos salen de él) + el estado que cambia: tick, recursos y topes, cada camión (movimiento, base de sprite, pila de la
	/// cima al fondo, variables, enlaces por id), banderas de los objetos quietos y la rejilla de ocupación (id u -1 = reserva).</summary>
	public sealed class PartidaGuardada
	{
		public string Formato { get; set; } = "openarsenal-partida";
		public int Version { get; set; } = 1;
		public string Original { get; set; }
		public int[] Roles { get; set; }
		public int Tick { get; set; }
		public int[] Metal { get; set; }
		public int[] Finanzas { get; set; }
		public int[] Combustible { get; set; }
		public int[][] Topes { get; set; }                   // [finanzas, metal, combustible] por campamento
		public int ContadorRecuento { get; set; }
		public int ContadorCierre { get; set; }
		public int[][] Libros { get; set; }
		public long[][] Casas { get; set; }                  // [id, espera (var 0x14), civiles (+0x49)]                  // por campamento: ingreso ×3, gasto ×3, tendencia ×3 (finanzas, metal, combustible)
		public List<CamionGuardado> Camiones { get; set; } = new();
		public List<long[]> Quietos { get; set; } = new();       // [id, banderas, +0x68]
		public List<long[]> Ocupacion { get; set; } = new();     // [celda, id | -1], por celda
		public List<string> Efectos { get; set; } = new();       // lista global, en orden: los 22 B del efecto (FUN_00446308) en hexadecimal
		public List<int[]> Plantas { get; set; } = new();        // lista DAT_004d6610, en orden: [x, y, px, py, base +0x14, especie, etapa, cuadro, +0x1f, vaivén, espera]
		public List<string> Partes { get; set; } = new();        // por edificio con partes: "id:hex,hex…" (lista +0x44, en orden)
		public List<EdificioGuardado> Edificios { get; set; } = new();   // palabras y estado de producción de cada edificio
		public List<UnidadGuardada> Unidades { get; set; } = new();      // las creadas en la partida, en orden de creación
		public uint[] Corren { get; set; }                               // unidades de tierra del archivo que corren (Partida.Corren)
		public uint SiguienteId { get; set; }                            // DAT_004c281c
		public int[] Azar { get; set; }                                  // estado del generador del exe (AzarExe)
		public Dictionary<int, int[]> Bolsas { get; set; }               // bolsas de nombres vigentes por base
		public Dictionary<int, uint[]> Avistados { get; set; }          // lista +0x4c del campamento de cada dueño (ids)
		public List<long[]> Terreno { get; set; } = new();               // [índice, palabra]: las celdas que cambiaron respecto del original
		public int[] Territorio { get; set; }                            // la palabra de cada celda (DAT_004ca1c8), fila mayor
		public int[][] Cuentas { get; set; }                             // [dueño, celdas de territorio] (DAT_004c876c)
		public List<long[]> Proyectiles { get; set; } = new();           // [arma, espera, id del atacante (0 = ninguno), estado…], en orden
		public List<long[]> ProyectilesExtra { get; set; } = new();      // por proyectil: [id del avión atacante, id del edificio regado, id del atacante del archivo, +0x1d, +0x22, raíz (8 B; -1 = nula)]
		public uint Crt { get; set; }                                    // semilla de rand() del CRT (DAT_004c6764)
		public int FronteraCombate { get; set; }
		public int[] Diplomacia { get; set; }                            // matriz 8×8 (0x4c8aa8)
		public List<int[]> HistorialDiplomacia { get; set; }            // DAT_004c8b68, del más reciente: [tipo, de, a, parámetro, veces, id, minuto]
		public List<int[]> ColaDiplomacia { get; set; }                 // DAT_004c8a98 en orden: [tipo, de, a, parámetro, id, retardo]
		public List<int[]> SalientesDiplomacia { get; set; }            // comandos 0xb sin recibir: [tipo, de, a, parámetro, id]
		public int[] RondaDiplomacia { get; set; }                      // registro +0x48 de cada campamento
		public Dictionary<uint, uint[]> Grupos { get; set; }            // lista +0x4c de cada grupo de la IA (ids)
		public List<int[]> Cuerpos { get; set; } = new();                // unidades del archivo golpeadas: [id, vida, nivel/XP def, nivel/XP of]
		public ulong[] Investigado { get; set; }                         // DAT_004d4178 + dueño·16, bits
		public ulong[] Investigable { get; set; }                        // DAT_004d40f8 + dueño·16, bits (los dos los guarda FUN_004610cf)
		public uint[] Registro504 { get; set; }                          // registro +0x4c de cada campamento (0x4c8504)
		public int[][] Poderes { get; set; }                             // por campamento: nivel, puesto, poder, unidades, edificios (DAT_004c8758)
		public int[] Agravios { get; set; }                              // DAT_004c8ae8 [a·8 + b]
		public int[] Contacto { get; set; }                              // registro +0x40 + b del campamento a
		public int[] Victoria { get; set; }                              // cuenta DAT_004c83b1, Fin, Terminada

		public sealed class UnidadGuardada
		{
			public int Tipo { get; set; }
			public uint Id { get; set; }
			public int[] Duenos { get; set; }            // +0x1c, +0x1d
			public int[] Tierra { get; set; }            // su posición en la lista de tierra (vacío si está adentro)
			public int Adentro { get; set; } = -1;       // su posición entre las creadas de la lista de adentro (−1 = no está)
			public int[] Movil { get; set; }
			public int[] Puntos { get; set; }
			public int[] Datos { get; set; }             // vida, sprite, nombre, torreta, frontera, recarga +0x54, espera de la torreta +0x71, cuenta del barrido +0x4f, congelada
			public int[] Xp { get; set; }                // nivel y XP defensiva, nivel y XP ofensiva
			public int[] Pila { get; set; }
			public int[][] Variables { get; set; }
			public long[][] Enlaces { get; set; }        // [rol, id]
			public int[] Sumergidos { get; set; }        // su posición en la lista de sumergidos (el submarino 44)
		}

		public sealed class EdificioGuardado
		{
			public uint Id { get; set; }
			public int Encargo { get; set; }
			public int Cantidad { get; set; }
			public int[] Palabras { get; set; }          // +0x20, +0x22
			public int Frontera { get; set; }
			public int Vida { get; set; }                // +0x26
			public uint Banderas { get; set; }           // +0x30
			public int[] Pila { get; set; }              // de la cima al fondo
			public int[][] Variables { get; set; }
			public long[][] Enlaces { get; set; }        // [rol, id]
			public int? Dueno { get; set; }              // +0x1c (la casa convertida lo cambia; sin él, el del original)
		}

		/// <summary>Un avión en vuelo creado en la partida (el que despega de un estacionado o el derribado del archivo que corre): todo su registro.</summary>
		public sealed class AvionGuardado
		{
			public int Tipo { get; set; }
			public uint Id { get; set; }
			public int[] Duenos { get; set; }              // dueño, dueño original
			public int[] Datos { get; set; }               // px, py, sprite, vida, nombre, celda
			public uint Banderas { get; set; }
			public int[] Palabras { get; set; }            // +0x20, +0x22
			public int Meta { get; set; }
			public int[] Pasos { get; set; }               // +0x4a, +0x4b
			public int[] B { get; set; }                   // +0x4c…+0x50
			public int[] Xp { get; set; }                  // nivel y XP defensivos, ofensivos
			public int[] Comb { get; set; }                // combustible, +0x54, +0x58
			public int[] Vuelo { get; set; }               // +0x5c…+0x6b
			public int[] B2 { get; set; }                  // +0x6c…+0x73
			public int Restante { get; set; }              // +0x74
			public bool DeCaida { get; set; }
			public int Pos { get; set; }                   // su lugar en la lista de vuelo
			public int[] Pila { get; set; }
			public int[][] Variables { get; set; }
			public long[][] Enlaces { get; set; }          // [rol, id]
		}

		public List<AvionGuardado> Aviones { get; set; } = new();

		public sealed class CamionGuardado
		{
			public uint Id { get; set; }
			public int[] Cuerpo { get; set; }            // vida, nivel y XP defensiva, nivel y XP ofensiva
			public int BaseSprite { get; set; }
			public int[] Movil { get; set; }
			public int[] Puntos { get; set; }
			public int[] Pila { get; set; }
			public int[][] Variables { get; set; }
			public long[][] Enlaces { get; set; }              // [rol, id]
		}

		static readonly JsonSerializerOptions Opciones = new() { WriteIndented = false, PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

		// un enlace a la UNIDAD (no a su Movil) lleva 1 << 32
		static long IdDe(object o) => o switch
		{
			Unidades.Unidad u => u.Id | 1L << 32,
			Movil m => m.IdObjeto,
			Quieto q => q.Id,
			Unidades.Avion a => a.Id,
			Unidades.Edificio e => e.Id,
			uint id => id,
			_ => throw new InvalidDataException($"objeto sin id en la partida: {o}"),
		};

		public static PartidaGuardada Desde(Partida p, string original)
		{
			var g = new PartidaGuardada { Original = original, Roles = p.Roles, Corren = p.Corren, Tick = p.Ticks, Metal = p.Metal.ToArray(),
				Finanzas = p.Finanzas.ToArray(), Combustible = p.Combustible.ToArray(), Topes = new[] { p.TopeFinanzas.ToArray(), p.TopeMetal.ToArray(), p.TopeCombustible.ToArray() },
				ContadorRecuento = p.ContadorRecuento, ContadorCierre = p.ContadorCierre,
				Investigado = p.InvestigadoBits.ToArray(), Investigable = p.InvestigableBits.ToArray(), Registro504 = p.Registro504.ToArray(),
				Poderes = Enumerable.Range(0, 8).Select(d => new[] { p.Nivel[d], p.Puesto[d], p.Poder[d], p.CuentaUnidades[d], p.CuentaEdificios[d] }).ToArray(),
				Agravios = p.Agravios.Select(x => (int)x).ToArray(), Contacto = p.Contacto.Select(x => (int)x).ToArray(),
				Victoria = new[] { p.ContadorVictoria, p.Fin ? 1 : 0, p.Terminada ? 1 : 0 },
				Casas = p.Casas.Select(c => new long[] { c.Id, c.Productor.Espera, c.Productor.Civiles }).ToArray(),
				Libros = p.Libros.Select(l => Enumerable.Range(0, 3).Select(r => l.Ingreso((Logica.Economia.Recurso)r))
					.Concat(Enumerable.Range(0, 3).Select(r => l.Gasto((Logica.Economia.Recurso)r)))
					.Concat(Enumerable.Range(0, 3).Select(r => l.Tendencia((Logica.Economia.Recurso)r))).ToArray()).ToArray() };
			foreach (var c in p.Camiones)
				g.Camiones.Add(new CamionGuardado
				{
					Id = c.Id, BaseSprite = c.BaseSprite, Movil = c.Movil.Exportar(), Puntos = c.Movil.Puntos.ToArray(),
					Cuerpo = new[] { c.Cuerpo.Vida, c.Cuerpo.Xp.NivelDef, c.Cuerpo.Xp.XpDef, c.Cuerpo.Xp.NivelOf, c.Cuerpo.Xp.XpOf },
					Pila = c.Trabajos.Pila().ToArray(),
					Variables = c.Trabajos.Variables().Select(v => new[] { v.Clave, v.Valor }).ToArray(),
					Enlaces = c.Trabajos.Enlaces().Select(e => new long[] { e.Rol, IdDe(e.Objeto) }).ToArray(),
				});
			foreach (var q in p.Objetos.Values.OfType<Quieto>().OrderBy(q => q.Id))
				g.Quietos.Add(new long[] { q.Id, q.BanderasObjeto, q.Campo68 });
			foreach (var (celda, o) in p.Ocupacion.Todas().OrderBy(t => t.Celda))
				g.Ocupacion.Add(new long[] { celda, o == null ? -1 : IdDe(o) });
			g.Efectos.AddRange(p.EfectosGlobales.Select(e => Convert.ToHexString(e.Escribir())));
			g.Plantas.AddRange(p.Plantas.Select(q => new[] { q.X, q.Y, q.Px, q.Py, q.Base14, q.Especie, q.Etapa, q.Cuadro, q.B1f, q.Vaiven, q.Espera }));
			foreach (var e in p.Edificios)
				g.Edificios.Add(new EdificioGuardado
				{
					Id = e.Id, Encargo = e.Encargo, Cantidad = e.Cantidad, Palabras = new int[] { e.Palabra20, e.Palabra22 }, Frontera = e.Frontera,
					Vida = e.Vida, Banderas = e.Banderas, Dueno = e.Dueno,
					Pila = e.Trabajos.Pila().ToArray(), Variables = e.Trabajos.Variables().Select(v => new[] { v.Clave, v.Valor }).ToArray(),
					Enlaces = e.Trabajos.Enlaces().Select(x => new long[] { x.Rol, IdDe(x.Objeto) }).ToArray(),
				});
			foreach (var u in p.Unidades)
				g.Unidades.Add(new UnidadGuardada
				{
					Tipo = u.Tipo, Id = u.Id, Duenos = new[] { u.Dueno, u.DuenoOriginal }, Adentro = p.Adentro.IndexOf(u),
					Tierra = Enumerable.Range(0, p.Tierra.Count).Where(i => p.Tierra[i] == p.EnLista(u)).ToArray(), Movil = u.Movil.Exportar(),
					Puntos = u.Movil.Puntos.ToArray(), Datos = new[] { u.Vida, p.EnLista(u) is Camion cs ? cs.BaseSprite : u.Sprite, u.Nombre, u.Torreta, u.Frontera, u.Recarga, u.EsperaTorreta, u.CuentaBarrido, u.Congelada ? 1 : 0, u.Lanzador, u.EsperaLanzador, u.RecargaMisil, u.EsperaMisil, u.RecargaCarga, u.RecargaTorpedo },
					Xp = new[] { u.Xp.NivelDef, u.Xp.XpDef, u.Xp.NivelOf, u.Xp.XpOf }, Pila = u.Trabajos.Pila().ToArray(),
					Variables = u.Trabajos.Variables().Select(v => new[] { v.Clave, v.Valor }).ToArray(),
					Enlaces = u.Trabajos.Enlaces().Select(e => new long[] { e.Rol, IdDe(e.Objeto) }).ToArray(),
					Sumergidos = Enumerable.Range(0, p.Sumergidos.Count).Where(i => p.Sumergidos[i] == u.Movil).ToArray(),
				});
			for (var i = 0; i < p.Vuelo.Count; i++)
				if (p.Vuelo[i] is Unidades.Avion a)
					g.Aviones.Add(new AvionGuardado
					{
						Tipo = a.Tipo, Id = a.Id, Duenos = new[] { a.Dueno, a.DuenoOriginal }, Datos = new[] { a.Px, a.Py, a.Sprite, a.Vida, a.Nombre, a.Celda },
						Banderas = a.Banderas, Palabras = new[] { (int)a.Palabras.Actual, (int)a.Palabras.Anterior }, Meta = a.Meta, Pasos = new[] { (int)a.PasoX, (int)a.PasoY },
						B = new int[] { a.B4c, a.Rumbo, a.Giro, a.B4f, a.B50 }, Xp = new[] { a.Xp.NivelDef, a.Xp.XpDef, a.Xp.NivelOf, a.Xp.XpOf },
						Comb = new int[] { a.Combustible, a.Espera54, a.U58 },
						Vuelo = new int[] { a.Dx, a.Dy, a.P60, a.P62, a.Centro64, a.Centro66, a.Punto68, a.Punto6a },
						B2 = new int[] { a.Etapa, a.RumboMeta, a.B6e, a.Velocidad, a.Carga, a.Modo, a.Altura72, a.Altura73 },
						Restante = a.Restante, DeCaida = a.DeCaida, Pos = i, Pila = a.Trabajos.Pila().ToArray(),
						Variables = a.Trabajos.Variables().Select(v => new[] { v.Clave, v.Valor }).ToArray(),
						Enlaces = a.Trabajos.Enlaces().Select(e => new long[] { e.Rol, IdDe(e.Objeto) }).ToArray(),
					});
			(g.SiguienteId, g.Azar, g.Bolsas) = (p.SiguienteId, p.Azar.Estado(), p.Nombres?.Bolsas());
			g.Avistados = p.Avistados.ToDictionary(x => x.Key, x => x.Value.ToArray());
			g.Grupos = p.Grupos.ToDictionary(x => x.Key, x => x.Value.ToArray());
			g.Terreno.AddRange(p.Mundo.Cambios().Select(c => new long[] { c.Indice, c.Palabra }));
			var (capas, cuentas) = p.Territorio.Exportar();
			(g.Territorio, g.Cuentas) = (capas, cuentas.Select(c => new[] { c.Dueno, c.Cuenta }).ToArray());
			g.Proyectiles.AddRange(p.Proyectiles.Select(d => new long[] { d.Arma, d.Espera, d.Atacante?.Id ?? 0 }
				.Concat(d.P.Exportar().Select(v => (long)v)).ToArray()));
			g.ProyectilesExtra.AddRange(p.Proyectiles.Select(d => new long[]
				{ d.AtacanteAvion?.Id ?? 0, d.Regado?.Id ?? 0, d.IdAtacante, d.B1d, d.B22, d.Raiz == null ? -1 : System.BitConverter.ToInt64(d.Raiz, 0) }));
			g.Cuerpos.AddRange(p.Cuerpos().Where(c => p.Objetos.TryGetValue(c.Q.Id, out var vivo) && ReferenceEquals(vivo, c.Q)).OrderBy(c => c.Q.Id).Select(c => new[] { (int)c.Q.Id, c.Cuerpo.Vida, c.Cuerpo.Xp.NivelDef, c.Cuerpo.Xp.XpDef,
				c.Cuerpo.Xp.NivelOf, c.Cuerpo.Xp.XpOf }));
			(g.Crt, g.FronteraCombate, g.Diplomacia) = (p.Crt.Semilla, p.FronteraCombate, p.Diplomacia.Select(b => (int)b).ToArray());
			g.HistorialDiplomacia = p.Diplo.Historial.Select(e => new int[] { e.Tipo, e.De, e.A, e.Param, e.Veces, e.Id, e.Minuto }).ToList();
			g.ColaDiplomacia = p.Diplo.Cola.Select(m => new int[] { m.Tipo, m.De, m.A, m.Param, m.Id, m.Retardo }).ToList();
			g.SalientesDiplomacia = p.Diplo.Salientes.Select(m => new int[] { m.Tipo, m.De, m.A, m.Param, m.Id }).ToList();
			g.RondaDiplomacia = p.Diplo.Ronda.Select(b => (int)b).ToArray();
			g.Partes.AddRange(p.Edificios.Where(e => e.Partes.Count > 0)
				.Select(e => e.Id + ":" + string.Join(",", e.Partes.Select(x => Convert.ToHexString(x.Escribir())))));
			return g;
		}

		public string Json() => JsonSerializer.Serialize(this, Opciones);
		public static PartidaGuardada DeJson(string json) => JsonSerializer.Deserialize<PartidaGuardada>(json, Opciones);

		/// <summary>Reconstruye la partida: carga el original y le aplica el estado guardado.</summary>
		/// <param name="nombres">bases de nombres (las mismas con las que se jugó)</param>
		public Partida Cargar(Escenario original, Logica.Unidades.Nombres nombres = null)
		{
			if (Formato != "openarsenal-partida" || Version != 1)
				throw new InvalidDataException($"partida guardada no reconocida: {Formato} v{Version}");
			var p = new Partida(original, Roles, nombres, Corren);
			p.Ticks = Tick;
			Array.Copy(Metal, p.Metal, 8);
			Array.Copy(Finanzas, p.Finanzas, 8);
			Array.Copy(Combustible, p.Combustible, 8);
			Array.Copy(Topes[0], p.TopeFinanzas, 8);
			Array.Copy(Topes[1], p.TopeMetal, 8);
			Array.Copy(Topes[2], p.TopeCombustible, 8);
			// lo del original que ya no está (destruido o muerto): sale del juego sin explotar, antes de restaurar el resto
			var vivosE = Edificios.Select(e => e.Id).ToHashSet();
			foreach (var e in p.Edificios.Where(e => !vivosE.Contains(e.Id)).ToList())
				p.QuitarEdificio(e);
			var vivosQ = Quietos.Select(q => (uint)q[0]).ToHashSet();
			foreach (var q in p.Objetos.Values.OfType<Quieto>().Where(q => q.EsUnidad && !vivosQ.Contains(q.Id)).ToList())
			{
				p.Tierra.Remove(q);
				p.Objetos.Remove(q.Id);
			}
			foreach (var cg in Cuerpos ?? new())
				if (p.Objetos.TryGetValue((uint)cg[0], out var oq) && oq is Quieto qq && p.CuerpoDe(qq) is { } cu)
				{
					cu.Vida = cg[1];
					cu.Xp.Restaurar(cg[2], cg[3], cg[4], cg[5]);
				}
			var vivosC = Camiones.Select(c => c.Id).ToHashSet();
			foreach (var c in p.Camiones.Where(c => !vivosC.Contains(c.Id)).ToList())
				p.QuitarUnidad(c.Cuerpo);
			var vivasU = (Unidades ?? new()).Select(u => u.Id).ToHashSet();
			foreach (var u in p.Unidades.Where(u => !vivasU.Contains(u.Id)).ToList())
				p.QuitarUnidad(u);
			foreach (var (i, palabra) in Terreno.Select(c => ((int)c[0], (ushort)c[1])))
				p.Mundo.PonerIndice(i, palabra);
			if (Territorio != null)
				p.Territorio.Restaurar(Territorio, Cuentas.Select(c => (c[0], c[1])));
			(p.Crt.Semilla, p.FronteraCombate) = (Crt == 0 ? p.Crt.Semilla : Crt, FronteraCombate);
			for (var i = 0; Diplomacia != null && i < Diplomacia.Length; i++)
				p.Diplomacia[i] = (byte)Diplomacia[i];
			if (HistorialDiplomacia != null)
				p.Diplo.Historial.AddRange(HistorialDiplomacia.Select(x => new DiplomaciaCpu.Entrada { Tipo = (byte)x[0], De = x[1], A = x[2],
					Param = (byte)x[3], Veces = (byte)x[4], Id = (ushort)x[5], Minuto = (ushort)x[6] }));
			if (ColaDiplomacia != null)
				p.Diplo.Cola.AddRange(ColaDiplomacia.Select(x => new DiplomaciaCpu.Mensaje { Tipo = (byte)x[0], De = (byte)x[1], A = (byte)x[2],
					Param = (byte)x[3], Id = (ushort)x[4], Retardo = (ushort)x[5] }));
			if (SalientesDiplomacia != null)
				p.Diplo.Salientes.AddRange(SalientesDiplomacia.Select(x => new DiplomaciaCpu.Mensaje { Tipo = (byte)x[0], De = (byte)x[1], A = (byte)x[2],
					Param = (byte)x[3], Id = (ushort)x[4] }));
			for (var i = 0; RondaDiplomacia != null && i < 8; i++)
				p.Diplo.Ronda[i] = (byte)RondaDiplomacia[i];
			p.ContadorRecuento = ContadorRecuento;
			p.ContadorCierre = ContadorCierre;
			var casas = p.Casas.ToDictionary(c => c.Id);
			foreach (var c in Casas ?? Array.Empty<long[]>())
				if (casas.TryGetValue((uint)c[0], out var casa))
					casa.Productor.Restaurar((int)c[1], (int)c[2]);
			for (var d = 0; d < 8; d++)
				p.Libros[d].Restaurar(Libros[d][..3], Libros[d][3..6], Libros[d][6..9]);
			object PorId(long id) => p.Objetos.TryGetValue((uint)id, out var o) ? o
				: p.EdificiosPorId.TryGetValue((uint)id, out var e) ? e : (uint)id;
			var camiones = p.Camiones.ToDictionary(c => c.Id);
			foreach (var cg in Camiones)
			{
				var c = camiones[cg.Id];
				c.BaseSprite = cg.BaseSprite;
				if (cg.Cuerpo != null)
				{
					c.Cuerpo.Vida = cg.Cuerpo[0];
					c.Cuerpo.Xp.Restaurar(cg.Cuerpo[1], cg.Cuerpo[2], cg.Cuerpo[3], cg.Cuerpo[4]);
				}
				c.Movil.Importar(cg.Movil, cg.Puntos);
				c.Trabajos.Importar(cg.Pila, cg.Variables.Select(v => (v[0], v[1])),
					cg.Enlaces.Select(e => ((int)e[0], p.EdificiosPorId.TryGetValue((uint)e[1], out var b) ? b : (object)(uint)e[1])));
			}

			foreach (var (gid, ids) in Grupos ?? new Dictionary<uint, uint[]>())
				if (p.Grupos.TryGetValue(gid, out var lg))
				{
					lg.Clear();
					lg.AddRange(ids);
				}

			foreach (var (d, ids) in Avistados ?? new Dictionary<int, uint[]>())
				if (p.Avistados.TryGetValue(d, out var l))
				{
					l.Clear();
					l.AddRange(ids);
				}

			p.EfectosGlobales.Clear();
			p.EfectosGlobales.AddRange(Efectos.Select(h => Motor.Efectos.Efecto.Leer(Convert.FromHexString(h))));
			p.Plantas.Clear();
			p.Plantas.AddRange(Plantas.Select(v => new Unidades.Planta
			{
				X = v[0], Y = v[1], Px = v[2], Py = v[3], Base14 = v[4], Especie = v[5], Etapa = v[6], Cuadro = v[7], B1f = v[8], Vaiven = v[9], Espera = v[10],
			}));
			foreach (var eg in Edificios)
				if (p.EdificiosPorId.TryGetValue(eg.Id, out var ef))
				{
					(ef.Encargo, ef.Cantidad, ef.Palabra20, ef.Palabra22, ef.Frontera) = (eg.Encargo, eg.Cantidad, (ushort)eg.Palabras[0], (ushort)eg.Palabras[1], eg.Frontera);
					(ef.Vida, ef.Banderas) = (eg.Vida, eg.Banderas);
					if (eg.Dueno is int d && d != ef.Dueno)
					{
						ef.Dueno = d;
						if (ef.Objeto is Quieto q)
							q.Dueno = d;
					}

				}

			foreach (var e in p.Edificios)
				e.Partes.Clear();
			foreach (var pe in Partes)
			{
				var (id, hex) = (uint.Parse(pe[..pe.IndexOf(':')]), pe[(pe.IndexOf(':') + 1)..]);
				if (p.EdificiosPorId.TryGetValue(id, out var ed))
					ed.Partes.AddRange(hex.Split(',').Select(h => Motor.Efectos.Efecto.Leer(Convert.FromHexString(h))));
			}
			foreach (var q in Quietos)
				if (p.Objetos.TryGetValue((uint)q[0], out var o) && o is Quieto qq)
				{
					qq.BanderasObjeto = (int)q[1];
					qq.Campo68 = (int)q[2];
				}

			if (Azar != null)
				p.Azar.Restaurar(Azar);
			Investigado?.CopyTo(p.InvestigadoBits, 0);
			Investigable?.CopyTo(p.InvestigableBits, 0);
			if (Poderes != null)
				for (var d = 0; d < 8; d++)
					(p.Nivel[d], p.Puesto[d], p.Poder[d], p.CuentaUnidades[d], p.CuentaEdificios[d]) = (Poderes[d][0], Poderes[d][1], Poderes[d][2], Poderes[d][3], Poderes[d][4]);
			for (var i = 0; i < 64 && Agravios != null; i++)
				p.Agravios[i] = (ushort)Agravios[i];
			for (var i = 0; i < 64 && Contacto != null; i++)
				p.Contacto[i] = (byte)Contacto[i];
			if (Victoria != null)
				(p.ContadorVictoria, p.Fin, p.Terminada) = (Victoria[0], Victoria[1] != 0, Victoria[2] != 0);
			Registro504?.CopyTo(p.Registro504, 0);
			if (Bolsas != null)
				p.Nombres?.RestaurarBolsas(Bolsas);
			if (SiguienteId != 0)
				p.SiguienteId = SiguienteId;
			var enTierra = new List<(int Pos, Unidades.Unidad U)>();
			var adentro = new List<(int Pos, Unidades.Unidad U)>();
			var existentes = p.Unidades.ToDictionary(x => x.Id);   // las que el archivo trae adentro ya las creó la Partida
			p.Adentro.Clear();
			var enSumergidos = new List<(int Pos, Movil M)>();
			foreach (var ug in Unidades ?? new())
				if (existentes.TryGetValue(ug.Id, out var ya))
				{
					// las del archivo que corren (submarinos) ya están en sus listas: se vuelven a poner en su lugar guardado; si cambiaron de
					// objeto (21 ↔ 44, FUN_0046fe6f), el del archivo sale y entra uno nuevo con el mismo id
					p.Tierra.Remove(ya);
					p.Sumergidos.Remove(ya.Movil);
					if (ya.Tipo != ug.Tipo)
					{
						p.Unidades.Remove(ya);
						existentes.Remove(ug.Id);
					}
				}

			foreach (var ug in Unidades ?? new())
				if (!existentes.ContainsKey(ug.Id))
				{
					var nuevo = new Movil(p.Mundo, p.Ocupacion, ug.Tipo, 0, 0, ocupar: false);
					var camion = ug.Tipo == 1 ? p.NuevoCamion(nuevo) : null;   // el Truck creado corre como camión
					var nueva = camion?.Cuerpo ?? new Unidades.Unidad(ug.Tipo, nuevo);
					nueva.Id = ug.Id;
					if (camion != null)
						camion.Id = ug.Id;
					p.Unidades.Add(nueva);
					p.Objetos[nueva.Id] = nuevo;
					existentes[ug.Id] = nueva;
				}

			object Enlace(long id) => (id >> 32) == 1 ? existentes.TryGetValue((uint)id, out var x) ? x : (object)(uint)id : p.PorId((uint)id);
			foreach (var eg in Edificios)
				if (p.EdificiosPorId.TryGetValue(eg.Id, out var ef))
					ef.Trabajos.Importar(eg.Pila, eg.Variables.Select(v => (v[0], v[1])), eg.Enlaces.Select(x => ((int)x[0], Enlace(x[1]))));
			foreach (var ug in Unidades ?? new())
			{
				var u = existentes[ug.Id];

				var m = u.Movil;
				m.Importar(ug.Movil, ug.Puntos);
				m.IdObjeto = ug.Id;
				var dueno = ug.Duenos[0];
				m.EnGuerra = otro => p.EnGuerra(dueno, otro.Dueno);
				(u.Dueno, u.DuenoOriginal, u.Vida, u.Sprite, u.Nombre, u.Torreta, u.Frontera, u.Recarga, u.EsperaTorreta, u.CuentaBarrido) =
					(ug.Duenos[0], ug.Duenos[1], ug.Datos[0], ug.Datos[1], ug.Datos[2], ug.Datos[3], ug.Datos[4], ug.Datos[5], ug.Datos[6], ug.Datos[7]);
				if (p.EnLista(u) is Camion cc)
					cc.BaseSprite = ug.Datos[1];   // +0x14 del camión creado
				u.Congelada = ug.Datos[8] != 0;
				if (ug.Datos.Length >= 13)
					(u.Lanzador, u.EsperaLanzador, u.RecargaMisil, u.EsperaMisil) = (ug.Datos[9], ug.Datos[10], ug.Datos[11], ug.Datos[12]);
				if (ug.Datos.Length >= 14)
					u.RecargaCarga = ug.Datos[13];
				if (ug.Datos.Length >= 15)
					u.RecargaTorpedo = ug.Datos[14];
				p.Cablear(u);
				u.Xp.Restaurar(ug.Xp[0], ug.Xp[1], ug.Xp[2], ug.Xp[3]);
				u.Trabajos.Importar(ug.Pila, ug.Variables.Select(v => (v[0], v[1])), ug.Enlaces.Select(x => ((int)x[0], Enlace(x[1]))));
				enTierra.AddRange(ug.Tierra.Select(i => (i, u)));
				enSumergidos.AddRange((ug.Sumergidos ?? System.Array.Empty<int>()).Select(i => (i, m)));
				if (u.Tipo == 44)
					p.ArmarSumergido(m);
				if (ug.Adentro >= 0)
					adentro.Add((ug.Adentro, u));
				if (((int)m.Banderas & 0x200) != 0)
				{
					m.SaliendoDe = u.Trabajos.Enlace<Unidades.Edificio>(7);
					p.ArmarFinSalida(u);
				}
			}

			foreach (var (pos, u) in enTierra.OrderBy(t => t.Pos))
				p.Tierra.Insert(pos, p.EnLista(u));
			p.Adentro.AddRange(adentro.OrderBy(t => t.Pos).Select(t => t.U));
			foreach (var (pos, m) in enSumergidos.OrderBy(t => t.Pos))
				p.Sumergidos.Insert(pos, m);

			// aviones en vuelo creados en la partida: salen de la lista los que el original traía quietos y ya no están, y entran los guardados
			p.Vuelo.RemoveAll(o => o is Unidades.Avion || o is Quieto qv && !vivosQ.Contains(qv.Id));
			foreach (var ag in (Aviones ?? new()).OrderBy(x => x.Pos))
			{
				var a = new Unidades.Avion(p, ag.Tipo)
				{
					Id = ag.Id, Dueno = ag.Duenos[0], DuenoOriginal = ag.Duenos[1], Px = (short)ag.Datos[0], Py = (short)ag.Datos[1], Sprite = ag.Datos[2], Vida = ag.Datos[3],
					Nombre = ag.Datos[4], Celda = ag.Datos[5], Banderas = ag.Banderas, Palabras = new Logica.Unidades.EstadoObjeto { Actual = (ushort)ag.Palabras[0], Anterior = (ushort)ag.Palabras[1] },
					Meta = ag.Meta, PasoX = (sbyte)ag.Pasos[0], PasoY = (sbyte)ag.Pasos[1], B4c = (byte)ag.B[0], Rumbo = (byte)ag.B[1], Giro = (byte)ag.B[2], B4f = (byte)ag.B[3], B50 = (byte)ag.B[4],
					Combustible = (ushort)ag.Comb[0], Espera54 = (ushort)ag.Comb[1], U58 = (ushort)ag.Comb[2],
					Dx = (ushort)ag.Vuelo[0], Dy = (ushort)ag.Vuelo[1], P60 = (short)ag.Vuelo[2], P62 = (short)ag.Vuelo[3], Centro64 = (short)ag.Vuelo[4], Centro66 = (short)ag.Vuelo[5],
					Punto68 = (short)ag.Vuelo[6], Punto6a = (short)ag.Vuelo[7],
					Etapa = (byte)ag.B2[0], RumboMeta = (byte)ag.B2[1], B6e = (byte)ag.B2[2], Velocidad = (byte)ag.B2[3], Carga = (byte)ag.B2[4], Modo = (byte)ag.B2[5],
					Altura72 = (byte)ag.B2[6], Altura73 = (byte)ag.B2[7], Restante = (ushort)ag.Restante, DeCaida = ag.DeCaida,
				};
				a.Xp.Restaurar(ag.Xp[0], ag.Xp[1], ag.Xp[2], ag.Xp[3]);
				p.Objetos[a.Id] = a;
				p.Vuelo.Insert(System.Math.Min(ag.Pos, p.Vuelo.Count), a);
			}

			foreach (var ag in Aviones ?? new())
				((Unidades.Avion)p.Objetos[ag.Id]).Trabajos.Importar(ag.Pila, ag.Variables.Select(v => (v[0], v[1])), ag.Enlaces.Select(x => ((int)x[0], Enlace(x[1]))));

			p.Proyectiles.Clear();
			for (var i = 0; i < Proyectiles.Count; i++)
			{
				var d = Proyectiles[i];
				var x = i < ProyectilesExtra.Count ? ProyectilesExtra[i] : new long[] { 0, 0, 0, 0, 0, -1 };
				p.Proyectiles.Add(new Partida.Disparo
				{
					Arma = (int)d[0], Espera = (int)d[1], Atacante = d[2] == 0 ? null : p.Unidades.Find(u => u.Id == (uint)d[2]),
					P = Logica.Unidades.Proyectil.Importar(Datos.Armas.Proyectil((int)d[0]), d[3..].Select(v => (int)v).ToArray(), p.Mundo.Ancho * 24,
						p.Mundo.Alto * 24),
					AtacanteAvion = x[0] == 0 ? null : PorId(x[0]) as Unidades.Avion, Regado = x[1] != 0 && p.EdificiosPorId.TryGetValue((uint)x[1], out var reg) ? reg : null,
					IdAtacante = (uint)x[2], B1d = (byte)x[3], B22 = (byte)x[4], Raiz = x[5] == -1 ? null : System.BitConverter.GetBytes(x[5]),
				});
			}

			p.Ocupacion.Limpiar();
			foreach (var oc in Ocupacion)
				if (oc[1] == -1)
					p.Ocupacion.Reservar((int)oc[0]);
				else
					p.Ocupacion.Poner((int)oc[0], PorId(oc[1]));
			return p;
		}
	}
}
