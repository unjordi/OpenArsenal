using System.Collections.Generic;
using System.Linq;
using OpenArsenal.Motor.Archivos;
using OpenArsenal.Motor.Infra;
using OpenArsenal.Motor.Unidades;
using Unidad = OpenArsenal.Motor.Unidades.Unidad;

namespace OpenArsenal.Motor
{
	// GUARDAR LA PARTIDA EN CURSO (FUN_00475c69 → FUN_00432e95): el estado vivo de la Partida vuelto a un Escenario, que el escritor del exe
	// (GuardarPartida.Escribir) serializa. Lo que el Motor no cambia sale de la copia del escenario cargado; lo que sí, del estado vivo.
	public sealed partial class Partida
	{
		byte[] origenBytes;   // el escenario cargado y normalizado, tal como lo escribe FUN_00432e95

		/// <summary>Los bytes de la partida en curso como los escribe el exe (FUN_00432e95 con el segundo argumento en 1), sin empaquetar.</summary>
		public byte[] GuardarEnCurso(string autor = null) => GuardarPartida.Escribir(ComoEscenario(), true, autor);

		byte[] descripcion;

		/// <summary>DAT_004ca15d: el tercer texto de la cabecera (char[30], FUN_00432d41 +0x4d), la descripción que «Guardar como» edita en su
		/// sitio (FUN_004756b8 con 0x1d) y que el escritor guarda.</summary>
		public byte[] Descripcion => descripcion ??= origenBytes == null ? new byte[30] : origenBytes[89..119];

		byte[] autor;

		/// <summary>DAT_004ca17b: el cuarto texto de la cabecera (char[30], +0x6b), el autor ofuscado (cada byte + 'c'); lo escribe el generador
		/// al cerrar la partida (FUN_0043bb54).</summary>
		public byte[] Autor => autor ??= origenBytes == null ? new byte[30] : origenBytes[119..149];

		/// <summary>El estado vivo como escenario: jugadores, rejilla, efectos, edificios, unidades por lista, ids por celda, plantas, diplomacia y azar.</summary>
		public Escenario ComoEscenario()
		{
			var e = Escenario.Leer(origenBytes ?? throw new System.InvalidOperationException("la partida no viene de un escenario completo: no se puede guardar"));
			e.JugadorLocal = JugadorLocalEfectivo is >= 0 and < 8 ? JugadorLocalEfectivo : e.JugadorLocal;
			e.SiguienteId = SiguienteId;
			e.Clima = Mundo.Clima;   // byte 25 de la cabecera (lo cambia el editor)
			e.Bytes24[1] = (byte)Mundo.Clima;
			if (descripcion != null)
				System.Array.Copy(descripcion, 0, e.Textos, 60, 30);
			if (autor != null)
				System.Array.Copy(autor, 0, e.Textos, 90, 30);
			System.Array.Copy(investigable, e.Investigable, 8);
			System.Array.Copy(investigado, e.Investigado, 8);
			foreach (var j in e.Jugadores)
				if (j.Indice is >= 0 and < 8)
				{
					(j.Finanzas, j.Metal, j.Combustible) = ((uint)Finanzas[j.Indice], (uint)Metal[j.Indice], (uint)Combustible[j.Indice]);
					j.Banderas = Registro504[j.Indice];
					System.Array.Copy(Contacto, j.Indice * 8, j.B40, 0, 8);
					(j.CiudadPos, j.CiudadPos2) = ((ushort)ciudadPos[j.Indice], (ushort)ciudadPos2[j.Indice]);   // 0x4c83d4 / 0x4c83d6 + j·0x20 (el HQ nuevo, FUN_00461448, la cambia)
					j.B48[0] = Diplo.Ronda[j.Indice];   // registro +0x48: la ronda de la diplomacia de la CPU
					j.B48[1] = rangoJefe[j.Indice];     // +0x49 (lo edita el panel del editor)
					j.Comandante = comandante[j.Indice];   // +4
					j.Ciudad = ciudadJefe[j.Indice];       // la ciudad del campamento
					j.Plan.Clear();
					j.Plan.AddRange(planes[j.Indice] ?? new());
				}

			for (var i = 0; i < e.Celda.Length; i++)
				e.Celda[i] = Mundo.Celdas[i];
			e.Efectos = EfectosGlobales.Select(x =>
			{
				var b = x.Escribir();
				(b[0], b[1]) = ((byte)Datos.Clases.CodigoEfecto, (byte)(Datos.Clases.CodigoEfecto >> 8));   // la clase de la raíz (FUN_00446558 la pone al crearlo)
				return b;
			}).ToArray();
			e.Diplomacia = (byte[])diplomacia.Clone();
			e.Misiles = Proyectiles.Select(EscribirMisil).ToArray();
			e.Arboles.Clear();
			foreach (var p in Plantas)
				e.Arboles.Add(new Archivos.Arbol
				{
					Raiz = p.Raiz ?? new[] { (byte)Datos.Clases.CodigoPlanta, (byte)(Datos.Clases.CodigoPlanta >> 8), (byte)0, (byte)1, (byte)0, (byte)0, (byte)0, (byte)0 },
					Px = (ushort)p.Px, Py = (ushort)p.Py, Sprite = p.Base14, Especie = (byte)p.Especie, Etapa = (byte)p.Etapa, Cuadro = (byte)p.Cuadro,
					B1f = (byte)p.B1f, Vaiven = (ushort)p.Vaiven, Espera = (ushort)p.Espera, Celda = (ushort)(p.X | p.Y << 8),
				});
			var estado = Azar.Estado();
			e.Azar = new byte[estado.Length * 4];
			System.Buffer.BlockCopy(estado, 0, e.Azar, 0, e.Azar.Length);
			e.FirmaFinal = e.Azar.Length;
			Edificios_(e);
			Unidades_(e);
			e.IdsObjeto = IdsPorCelda(e.Celda.Length);
			return e;
		}

		uint IdDeObjeto(object o) => o switch
		{
			Unidad u => u.Id,
			Camion c => c.Id,
			Movil m => m.IdObjeto,
			Quieto q => q.Id != 0 || !edificioDeObjeto.TryGetValue(q, out var dueno) ? q.Id : dueno.Id,   // el objeto de un edificio activado por el generador puede no llevar su id
			Avion a => a.Id,
			Unidades.Edificio ed => ed.Id,
			uint id => id,
			_ => throw new System.IO.InvalidDataException($"objeto sin id en la partida: {o}"),
		};

		uint[] IdsPorCelda(int n)
		{
			var ids = new uint[n];
			foreach (var (celda, o) in Ocupacion.Todas())
				ids[(celda >> 8) * Mundo.Ancho + (celda & 0xff)] = o == null ? 0xffffffff : IdDeObjeto(o);   // la celda va empaquetada (x | y << 8); la rejilla del archivo es fila-mayor del ancho del mapa
			return ids;
		}

		// pila, variables y enlaces de un objeto vivo al formato del archivo (las variables y los enlaces, al revés: el exe los da de alta al frente)
		void GuardarTrabajos(Archivos.Objeto o, Trabajos t)
		{
			o.Trabajos.Clear();
			o.Trabajos.AddRange(t.Pila().Select(x => (ushort)x));
			o.Variables.Clear();
			o.Variables.AddRange(t.Variables().Reverse().Select(v => ((ushort)v.Clave, (ushort)v.Valor)));
			o.Enlaces.Clear();
			o.Enlaces.AddRange(t.Enlaces().Reverse().Select(x => ((ushort)x.Rol, IdDeObjeto(x.Objeto))));
		}

		void Edificios_(Escenario e)
		{
			var porId = e.Edificios.ToDictionary(b => b.Id);
			e.Edificios.Clear();
			foreach (var ed in Edificios)
			{
				var b = porId.TryGetValue(ed.Id, out var antes) && antes.Tipo == ed.Tipo ? antes : NuevoEdificio(ed);
				(b.Dueno, b.DuenoOriginal, b.Banderas, b.Palabra20, b.Palabra22, b.Vida) = (ed.Dueno, ed.DuenoOriginal, ed.Banderas, ed.Palabra20, ed.Palabra22, ed.Vida);
				(b.B48, b.B49) = (ed.Encargo, ed.Cantidad);
				if (ed.Tipo is 3 or 5 or 10)
					b.Extra = ed.Variante;
				GuardarTrabajos(b, ed.Trabajos);
				if (ed.Tipo == 0 && Casas.Find(c => c.Id == ed.Id) is { } casa)   // la casa lleva su espera (variable 0x14) y sus civiles (+0x49) en su productor
				{
					var i = b.Variables.FindIndex(v => v.Clave == 0x14);
					if (i >= 0)
						b.Variables[i] = (0x14, (ushort)casa.Productor.Espera);
					else
						b.Variables.Add((0x14, (ushort)casa.Productor.Espera));
					b.B49 = casa.Productor.Civiles;
				}

				if (ed.Tipo == 13 && ed.Dueno < 8 && Avistados.TryGetValue(ed.Dueno, out var av))
				{
					b.Miembros.Clear();
					b.Miembros.AddRange(av);
				}

				if (ed.Tipo == 14)
				{
					if (Grupos.TryGetValue(ed.Id, out var gr))
					{
						b.Miembros.Clear();
						b.Miembros.AddRange(gr);
					}

					b.Cupo = (byte[])ed.Cupo?.Clone() ?? b.Cupo;
					b.Reunion = (ushort[])ed.Puntos.Clone();
					b.Fuerza86 = ed.Fuerza86;
					b.Ruta.Clear();
					b.Ruta.AddRange(ed.Ruta);
				}

				e.Edificios.Add(b);
			}
		}

		static Archivos.Edificio NuevoEdificio(Unidades.Edificio ed)
		{
			var codigo = Datos.Clases.CodigoEdificio[ed.Tipo];
			var b = new Archivos.Edificio
			{
				Tipo = ed.Tipo, Id = ed.Id, X = ed.X, Y = ed.Y,
				Raiz = new byte[] { (byte)codigo, (byte)(codigo >> 8), 0, 1, 0, 0, 0, 0 },
			};
			if (ed.Tipo < 13)
				b.Sprite = Datos.Clases.SpriteEdificio[ed.Tipo][(ed.Variante) & 0xf];
			(b.Px, b.Py) = ed.Objeto is Quieto q ? (q.Px, q.Py) : (ed.X * 24, ed.Y * 24);   // PxEdificio (0x26c) al crearlo
			return b;
		}

		void Unidades_(Escenario e)
		{
			var porId = e.Unidades.ToDictionary(u => u.Id);
			e.Unidades.Clear();
			void Lista(int lista, IEnumerable<object> objetos)
			{
				foreach (var o in objetos)
				{
					var id = IdDeObjeto(o);
					porId.TryGetValue(id, out var antes);
					var u = o switch
					{
						Camion c => DeUnidad(c.Cuerpo, c.BaseSprite, antes, lista),
						Unidad un => DeUnidad(un, un.Sprite, antes, lista),
						Quieto q => DeQuieto(q, antes, lista),
						Avion av => DeAvion(av, antes, lista),
						Movil m when UnidadDe(m) is { } un2 => DeUnidad(un2, un2.Sprite, antes, lista),
						_ => throw new System.IO.InvalidDataException($"objeto de lista sin guardar: {o}"),
					};
					e.Unidades.Add(u);
				}
			}

			Lista(0, Tierra);
			Lista(1, Vuelo);
			Lista(2, Sumergidos);
			Lista(3, Adentro);
		}

		static int Cuantos(int tipo) => tipo switch
		{
			3 or 5 or 8 or 9 or 10 or 11 or 13 or 20 or 54 => 2, 12 => 4, 19 => 2, 21 or 44 => 3, 22 => 7, 23 or 24 => 6, 25 or 28 => 1, >= 29 and <= 38 => 3, _ => 0,
		};

		Archivos.Unidad DeUnidad(Unidad u, int sprite, Archivos.Unidad antes, int lista)
		{
			var codigo = Datos.Clases.CodigoUnidad[u.Tipo];
			var capa = (byte)(u.Tipo switch { 44 => 1, >= 45 => 5, >= 39 and <= 43 => 3, _ => 2 });   // +9 que pone la fábrica del tipo (las defensas, 3)
			var a = antes ?? new Archivos.Unidad
			{
				Tipo = u.Tipo, Id = u.Id, Raiz = new byte[] { (byte)codigo, (byte)(codigo >> 8), 0, capa, 0, 0, 0, 0 }, B4c = new byte[6],
				Propio = new byte[Cuantos(u.Tipo)],
			};
			if (u.ObjetoNuevo && antes != null)   // el posado que nace al posarse un avión es un objeto nuevo de la fábrica (FUN_00417936): lo que el archivo dibujó en la raíz (+4…+7) y en lo propio no pasa
			{
				a.Raiz = new byte[] { a.Raiz[0], a.Raiz[1], 0, capa, 0, 0, 0, 0 };
				a.Propio = new byte[Cuantos(u.Tipo)];
			}

			a.B4c[4] = GrupoDeControl.TryGetValue(u.Id, out var grupo) ? grupo : (byte)0xff;   // +0x50: el grupo de control (0xff al crearla)
			if (antes != null && antes.Tipo != u.Tipo)   // cambió de objeto (el submarino 21 ↔ 44, FUN_0046fe6f): el nuevo es de su clase y capa, y lleva lo que el otro dibujó (+4…+7)
			{
				a.Tipo = u.Tipo;
				(a.Raiz[0], a.Raiz[1], a.Raiz[3]) = ((byte)codigo, (byte)(codigo >> 8), capa);
			}

			a.Lista = lista;
			var m = u.Movil.Exportar();   // Celda, Siguiente, Meta, Destino, Px, Py, Rumbo, RumboDeseado, EsperaGiro, Combustible, Banderas, Pal.A, Pal.B, sx, sy, ax, ay, error, dirX, dirY, vx, vy, restoX, restoY, esperaBloqueo, Campo68, Dueno
			(a.Px, a.Py, a.Sprite, a.Dueno, a.DuenoOriginal, a.Vida, a.Nombre) = (m[4], m[5], sprite, u.Dueno, u.DuenoOriginal, u.Vida, u.Nombre);
			(a.NivelOf, a.XpOf) = (u.Xp.NivelOf, u.Xp.XpOf);
			(a.Palabra20, a.Palabra22) = ((ushort)m[11], (ushort)m[12]);
			(a.Id, a.Banderas, a.X, a.Y) = (u.Id, (uint)m[10], m[0] & 0xff, m[0] >> 8);
			GuardarTrabajos(a, u.Trabajos);
			a.U48 = (ushort)m[2];
			a.U4a = (ushort)((byte)m[13] | (byte)m[14] << 8);
			a.B4c[0] = (byte)m[7];
			a.B4c[1] = (byte)m[6];
			a.B4c[2] = (byte)m[8];
			a.B4c[3] = (byte)u.CuentaBarrido;
			a.B4c[5] = (byte)u.Xp.NivelDef;
			(a.NivelDef, a.XpDef, a.Combustible) = (u.Xp.NivelDef, u.Xp.XpDef, m[9]);
			a.U54 = (ushort)u.Recarga;
			a.U58 = (ushort)m[17];
			if (u.Tipo is >= 39 and <= 43 || u.Tipo is >= 45 and <= 53)
				return a;
			a.Vehiculo = new ushort[]
			{
				(ushort)m[1], (ushort)m[3], (ushort)((byte)m[15] | (byte)m[16] << 8), (ushort)((byte)m[20] | (byte)m[21] << 8),
				(ushort)((byte)m[18] | (byte)m[19] << 8), (ushort)((byte)m[22] | (byte)m[23] << 8),
			};
			a.B68 = (byte)m[25];
			a.B69 = (byte)m[24];
			a.Ruta.Clear();
			a.Ruta.AddRange(u.Movil.Puntos.Select(c => (ushort)c));
			var p = a.Propio.Length == Cuantos(u.Tipo) ? a.Propio : new byte[Cuantos(u.Tipo)];
			if (p.Length > 0)
			{
				if (u.Tipo == 19)   // FUN_00466237: el tanquero guarda su +0x70
				{
					p[0] = (byte)u.Torreta;
					p[1] = (byte)(u.Torreta >> 8);
				}
				else if (u.Tipo is 21 or 44)
				{
					p[0] = (byte)u.Torreta;
					p[1] = (byte)u.RecargaTorpedo;
					p[2] = (byte)(u.RecargaTorpedo >> 8);
				}
				else
				{
					p[0] = (byte)u.Torreta;
					if (p.Length > 1 && (Unidad.ConTorreta(u.Tipo) || u.Tipo is >= 22 and <= 24))
						p[1] = (byte)u.EsperaTorreta;
					if (u.Tipo is >= 22 and <= 24)
						(p[2], p[3], p[4], p[5]) = ((byte)u.Lanzador, (byte)u.EsperaLanzador, (byte)u.RecargaMisil, (byte)u.EsperaMisil);
					if (u.Tipo == 22)
						p[6] = (byte)u.RecargaCarga;
				}
			}

			a.Propio = p;
			return a;
		}

		Archivos.Unidad DeQuieto(Quieto q, Archivos.Unidad antes, int lista)
		{
			var u = DeQuieto_(q, antes, lista);
			if (VariablesQuietos.TryGetValue(q.Id, out var vars))   // las variables que el Motor le puso (la plaza del aeródromo, 2); una nueva entra al frente de la lista (al final de la del archivo)
				foreach (var (clave, valor) in vars)
				{
					var i = u.Variables.FindIndex(v => v.Clave == clave);
					if (i >= 0)
						u.Variables[i] = ((ushort)clave, (ushort)valor);
					else
						u.Variables.Add(((ushort)clave, (ushort)valor));
				}

			return u;
		}

		Archivos.Unidad DeQuieto_(Quieto q, Archivos.Unidad antes, int lista)
		{
			if (antes == null)
				throw new System.IO.InvalidDataException($"unidad quieta sin su registro del archivo: {q.Id}");
			var cuerpo = CuerpoDe(q);
			if (cuerpo != null && cuerpo.Tipo != 1)
			{
				var a = DeUnidad(cuerpo, cuerpo.Sprite, antes, lista);
				a.Banderas = (uint)q.BanderasObjeto;
				if (a.Vehiculo != null)
					(a.Vehiculo[0], a.B68) = ((ushort)q.Siguiente, (byte)q.Campo68);
				return a;
			}

			antes.Lista = lista;
			(antes.Dueno, antes.Banderas) = (q.Dueno, (uint)q.BanderasObjeto);
			if (antes.Vehiculo != null)
				(antes.Vehiculo[0], antes.B68) = ((ushort)q.Siguiente, (byte)q.Campo68);
			return antes;
		}

		// el registro de un avión en vuelo (FUN_00405443: +0x5c…+0x73 y +0x74 tras la base de unidad): espejo del constructor Avion(Partida, Archivos.Unidad)
		Archivos.Unidad DeAvion(Avion av, Archivos.Unidad antes, int lista)
		{
			var codigo = Datos.Clases.CodigoUnidad[av.Tipo];
			if (antes != null && antes.Tipo != av.Tipo)   // el posado que despegó: el avión es otro objeto con su mismo id (FUN_00408243), con su base de unidad nueva
				antes = null;
			var a = antes ?? new Archivos.Unidad
			{
				Tipo = av.Tipo, Id = av.Id, Raiz = new byte[] { (byte)codigo, (byte)(codigo >> 8), 0, 5, 0, 0, 0, 0 }, B4c = new byte[6],   // capa 5 de los aviones en vuelo
			};
			a.Lista = lista;
			(a.Px, a.Py, a.Sprite, a.Dueno, a.DuenoOriginal, a.Vida, a.Nombre) = (av.Px, av.Py, av.Sprite, av.Dueno, av.DuenoOriginal, av.Vida, av.Nombre);
			(a.NivelOf, a.XpOf, a.NivelDef, a.XpDef) = (av.Xp.NivelOf, av.Xp.XpOf, av.Xp.NivelDef, av.Xp.XpDef);
			(a.Palabra20, a.Palabra22) = ((ushort)av.Palabras.Actual, (ushort)av.Palabras.Anterior);
			(a.Id, a.Banderas, a.X, a.Y) = (av.Id, av.Banderas, av.Celda & 0xff, av.Celda >> 8);
			GuardarTrabajos(a, av.Trabajos);
			a.U48 = (ushort)av.Meta;
			a.U4a = (ushort)((byte)av.PasoX | (byte)av.PasoY << 8);
			(a.B4c[0], a.B4c[1], a.B4c[2], a.B4c[3], a.B4c[4], a.B4c[5]) = (av.B4c, av.Rumbo, av.Giro, av.B4f, GrupoDeControl.TryGetValue(av.Id, out var grupoAv) ? grupoAv : (byte)0xff, (byte)av.Xp.NivelDef);
			(a.Combustible, a.U54, a.U58) = (av.Combustible, av.Espera54, av.U58);
			var v = new byte[24];
			void W(int o, int x)
			{
				v[o] = (byte)x;
				v[o + 1] = (byte)(x >> 8);
			}

			W(0, av.Dx);
			W(2, av.Dy);
			W(4, av.P60);
			W(6, av.P62);
			W(8, av.Centro64);
			W(10, av.Centro66);
			W(12, av.Punto68);
			W(14, av.Punto6a);
			(v[16], v[17], v[18], v[19], v[20], v[21], v[22], v[23]) = (av.Etapa, av.RumboMeta, av.B6e, av.Velocidad, av.Carga, av.Modo, av.Altura72, av.Altura73);
			a.Vuelo = v;
			a.Vuelo74 = av.Restante;
			return a;
		}
	}
}
