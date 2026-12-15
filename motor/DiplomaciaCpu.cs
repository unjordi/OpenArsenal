using System.Collections.Generic;
using System.Linq;
using OpenArsenal.Logica.Diplomacia;
using OpenArsenal.Motor.Archivos;
using OpenArsenal.Motor.Unidades;

namespace OpenArsenal.Motor
{
	/// <summary>Diplomacia de la CPU sobre la matriz de la partida (DAT_004c8aa8): la cola DAT_004c8a98 (FUN_0041609d → FUN_004161c4 en el
	/// recuento → FUN_00415bbd), el historial DAT_004c8b68 (FUN_004117ec), la diplomacia periódica (FUN_00414f6e), las respuestas de la CPU, la
	/// matriz (FUN_00415a3a, FUN_004159bd, FUN_00415941, FUN_00415a18), la retirada de edificios (FUN_00414e1f) y las transferencias
	/// (FUN_00415741). La opinión es Logica.Diplomacia.Opinion.De (FUN_00413cef) sobre esta clase.
	/// La llama la fase 6 de la IA (Partida.Fase6 = ~FUN_00423f06, desde el despachador ~FUN_00426757). Lo que manda un
	/// campamento que no es CPU sale con el comando 0xb (FUN_0041626f) y se despacha al ciclo siguiente (<see cref="RecibirSalientes"/>). FRONTERAS: el panel del humano (~FUN_00411d13), su
	/// personalidad (FUN_00413815), el texto del registro (~FUN_00415b36 → ~FUN_00442f0c) y la puntuación (FUN_004628d2)
	/// no se portan.
	/// NOTA DEL REMAKE: el reloj de minutos (DAT_004c9136 · 60 + DAT_004c9134) lo avanza una función excluida por la regla de licencia; aquí es
	/// la regla documentada de 1 s cada 25 ticks desde el tick 0 de la partida.</summary>
	public sealed class DiplomaciaCpu : IMundoDiplomatico
	{
		/// <summary>Registro del historial (0x40 B; lo crea Anotar): +0x36 tipo, +0x37 parámetro, +0x38 veces, +0x3a id, +0x3c minuto; emisor y
		/// receptor se guardan por su identidad (nombre +0x15 y bytes +3/+4/+5 del registro; la fija el constructor).</summary>
		public sealed class Entrada
		{
			public byte Tipo, Param, Veces;
			public int De, A;
			public ushort Id, Minuto;
		}

		/// <summary>Mensaje de la cola (FUN_0041610c, 0x18 B): +8 tipo, +9 emisor, +10 receptor, +0xb parámetro, +0xc id, +0xe retardo en recuentos.</summary>
		public sealed class Mensaje
		{
			public byte Tipo, De, A, Param;
			public ushort Id, Retardo;
			/// <summary>+0x14: el texto de la carta (+0x10: su largo, a lo más 0x1d7).</summary>
			public string Texto = "";
		}

		/// <summary>DAT_004ca3f4: los textos de messages.* (nulo: las cartas van sin texto).</summary>
		public System.Func<int, string> Textos;
		/// <summary>~FUN_00411d13: el panel de una carta para el jugador local (destino que no es CPU en FUN_00415bbd).</summary>
		public System.Action<Mensaje> AlLocal;
		/// <summary>FUN_0046bb72(j, 10): el color del campamento j para el registro (de la interfaz).</summary>
		public System.Func<int, uint> ColorDe;

		string T(int id) => Textos?.Invoke(id) ?? "";
		static string Mas(string buf, string x) => buf + ", " + x;   // 0x4b90e0 «%s, %s»
		string NombreDeJ(int j) => identidad[j & 7].Item1;
		string CiudadDeJ(int j) => p.CiudadDeCampamento(j);
		string NacionDeJ(int j) => T(0x138 + p.ColorDeCampamento(j));
		string Presentacion(int j) => $"{T(0x198)} {NombreDeJ(j)} {T(0x199)} {CiudadDeJ(j)}";        // FUN_004130f6
		string DeQuien(int j) => $"{T(0x19b)} {NombreDeJ(j)}";                                          // FUN_00413134
		string Saludo(int a, int b, string buf) => Mas(buf, T(0x1c2 + Opinion.Relativo(Poder(a), Poder(b))));   // FUN_0041315f

		/// <summary>FUN_00413cef con sus textos: <paramref name="pro"/> y <paramref name="contra"/> llevan lo escrito y salen con las razones.</summary>
		int Op(int a, int b, ref string pro, ref string contra, bool variante)
		{
			if (Textos == null)
				return Opinion.De(this, a, b);
			var r = new Opinion.Razones { T = T, Pro = pro, Contra = contra, Variante = variante };
			var v = Opinion.De(this, a, b, r);
			(pro, contra) = (r.Pro, r.Contra);
			return v;
		}

		readonly Partida p;
		readonly (string, byte, byte, byte)[] identidad = new (string, byte, byte, byte)[8];
		readonly byte[] nacion = new byte[8], lealtad = new byte[8], cautela = new byte[8], ideologia = new byte[8];
		readonly byte[] rangoJefe = new byte[8];   // registro +0x49: rango del jefe
		public string NombreDe(int j) => identidad[j & 7].Item1;
		public int RangoJefe(int j) => rangoJefe[j & 7];

		public readonly List<Entrada> Historial = new();   // el más reciente al frente
		public readonly List<Mensaje> Cola = new();
		public readonly byte[] Ronda = new byte[8];          // registro +0x48: último campamento mirado por la diplomacia periódica

		public DiplomaciaCpu(Partida p, Escenario esc)
		{
			this.p = p;
			foreach (var j in esc.Jugadores.Where(j => j.Indice is >= 0 and < 8))
			{
				identidad[j.Indice] = (j.Nombre ?? "", j.Nacion, j.Comandante, j.BaseNombres);   // FUN_00411584: la identidad del jugador (nombre y registro +3/+4/+5)
				nacion[j.Indice] = j.Nacion;
				(lealtad[j.Indice], cautela[j.Indice]) = (j.B3c[0], j.B3c[1]);
				(Ronda[j.Indice], ideologia[j.Indice]) = (j.B48[0], j.B48[2]);
				rangoJefe[j.Indice] = j.B48[1];
			}
		}

		/// <summary>Minuto del reloj de la partida: horas · 60 + minutos.</summary>
		public ushort Minuto => (ushort)(p.Ticks / 25 / 60);

		byte[] M => p.Diplomacia;
		static bool Rango(int a, int b) => a < 8 && b < 8;
		bool Muerto(int j) => (p.Registro504[j] >> 2 & 1) != 0;                                      // FUN_00410f89
		public bool Derrotado(int j) => Muerto(j & 7);   // FUN_00410f89
		public bool Vivo(int j) => j < 8 && p.Presente(j) && !Muerto(j);                            // FUN_00410f9e
		bool Aliados(int a, int b) => Rango(a, b) && (M[a * 8 + b] & 1) != 0;                       // FUN_004119d2
		bool EnGuerra(int a, int b) => Rango(a, b) && (M[a * 8 + b] & 2) != 0;                      // FUN_00411a22
		bool Mismo(int guardado, int j) => identidad[guardado].Equals(identidad[j]);              // FUN_004115bf
		/// <summary>El primer campamento con la identidad de <paramref name="j"/> (8 si ninguno).</summary>
		public int Primero(int j) => Enumerable.Range(0, 8).FirstOrDefault(k => Mismo(j, k), 8);

		// ── historial ───────────────────────────────────────────────────────────────────────────────────────────────────────────────

		// FUN_004116c9 = FUN_00411633 desde el principio: tipo −1, emisor/receptor 0xff, parámetro −1 (como char: 0xff también) e id 0 = cualquiera
		IEnumerable<int> Buscar(int tipo, int de, int a, int param, int id)
		{
			for (var i = 0; i < Historial.Count; i++)
			{
				var e = Historial[i];
				if ((id == 0 || e.Id == (ushort)id) && (tipo == -1 || e.Tipo == (byte)tipo) && ((sbyte)param == -1 || e.Param == (byte)param)
					&& (de == 0xff || Mismo(e.De, de)) && (a == 0xff || Mismo(e.A, a)))
					yield return i;
			}
		}

		/// <summary>FUN_004117ec: anota al frente con veces = las del último igual + 1 y el minuto.</summary>
		void Anotar(byte tipo, int de, int a, byte param, ushort id)
		{
			var u = Buscar(tipo, de, a, param, id).Select(i => Historial[i]).FirstOrDefault();
			Historial.Insert(0, new Entrada { Tipo = tipo, De = de, A = a, Param = param, Id = id, Veces = (byte)((u?.Veces ?? 0) + 1), Minuto = Minuto });   // FUN_0041185a: el registro del historial
		}

		/// <summary>FUN_004116f2: con el último igual, ¿minuto ≥ el suyo + veces · minutos? (sin ninguno, sí); veces = las del último (0 sin él).</summary>
		public bool Espera(int tipo, int de, int a, int param, int id, int minutos, out int veces)
		{
			var u = Buscar(tipo, de, a, param, id).Select(i => Historial[i]).FirstOrDefault();
			veces = u?.Veces ?? 0;
			return u == null || Minuto >= u.Veces * minutos + u.Minuto;
		}

		/// <summary>FUN_00411748: cuántos iguales tienen al menos <paramref name="edad"/> minutos (el contador es un byte).</summary>
		public int Contar(int tipo, int de, int a, int id, int edad) =>
			(byte)Buscar(tipo, de, a, -1, id).Count(i => Historial[i].Minuto + edad <= Minuto);

		/// <summary>FUN_004118c5: el cursor de la búsqueda queda en el registro SIGUIENTE al encontrado y ~FUN_0041c277 quita ese; así, hasta
		/// quitar el encontrado: se va el primero igual y todo lo que sigue tras él.</summary>
		public void Borrar(int tipo, int de, int a, int param, int id)
		{
			var i = Buscar(tipo, de, a, param, id).DefaultIfEmpty(-1).First();
			if (i >= 0)
				Historial.RemoveRange(i, Historial.Count - i);
		}

		/// <summary>FUN_004117a3 por cada recurso: lo que <paramref name="de"/> le dio a <paramref name="a"/> (parámetros de los hechos 0x21d–0x21f) × 1000.</summary>
		public int Dado(int de, int a) =>
			new[] { 0x21d, 0x21e, 0x21f }.Sum(id => Buscar(1, de, a, -1, id).Sum(i => Historial[i].Param) * 1000);

		// ── cola ────────────────────────────────────────────────────────────────────────────────────────────────────────────────────

		/// <summary>Un mensaje del jugador desde el panel (FUN_0041609d sin retardo) con el texto que compuso.</summary>
		public void EncolarDelJugador(byte tipo, int de, int a, int param, int id, string texto = "") => Encolar(tipo, de, a, param, id, 0, texto);

		/// <summary>FUN_0041609d: al final de la cola con su texto (FUN_0041610c lo corta a 0x1d7); un hecho (tipo 1) avisa a los aliados de
		/// quien actúa (FUN_00414d15).</summary>
		void Encolar(byte tipo, int de, int a, int param, int id, int retardo, string texto = "")
		{
			texto ??= "";
			if (texto.Length > 0x1d7) texto = texto[..0x1d7];
			Cola.Add(new Mensaje { Tipo = tipo, De = (byte)de, A = (byte)a, Param = (byte)param, Id = (ushort)id, Retardo = (ushort)retardo, Texto = texto });
			if (tipo == 1)
				AvisarAliados(de, a, param, id, retardo);
		}

		/// <summary>FUN_00414d15: con 0x17d–0x181, a cada aliado vivo de quien actúa (salvo él y el receptor), en orden de índice, un tipo 5 con el
		/// blanco (el parámetro con 0x181, si no el receptor) y retardo + 2, + 3…</summary>
		void AvisarAliados(int de, int a, int param, int id, int retardo)
		{
			if (id is < 0x17d or > 0x181)
				return;
			var blanco = id == 0x181 ? param : a;
			var t = id switch { 0x17e => 0x20e, 0x17f => 0x20c, 0x180 => 0x210, _ => 0x20a };
			var texto = Textos == null ? "" : $"{T(t)} {NacionDeJ(blanco)} {NombreDeJ(blanco)} {T(0x199)} {CiudadDeJ(blanco)}";   // 0x4b9174
			retardo += 2;
			for (var c = 0; c < 8; c++)
				if (c != de && c != a && Vivo(c) && Aliados(de, c))
					Cola.Add(new Mensaje { Tipo = 5, De = (byte)de, A = (byte)c, Param = (byte)blanco, Id = (ushort)id, Retardo = (ushort)retardo++, Texto = texto });
		}

		/// <summary>FUN_004161c4 (recuento): sobre una copia de la cola, en orden, los de retardo 0 se despachan y salen; a los demás se les
		/// resta 1. Lo que se encola mientras tanto espera al recuento siguiente.</summary>
		public void Recuento()
		{
			foreach (var m in Cola.ToArray())
			{
				if (m.Retardo != 0)
				{
					m.Retardo--;
					continue;
				}

				if (p.EsCpu(m.De))
					Despachar(m.Tipo, m.De, m.A, m.Param, m.Id, m.Texto);
				else
					Salientes.Add(m);   // FUN_0041626f: el comando 0xb
				Cola.Remove(m);
			}
		}

		/// <summary>Los mensajes de un campamento que no es CPU que el recuento mandó con el comando 0xb (FUN_0041626f). En la partida de un
		/// jugador la bomba de la sesión local (FUN_0044ebd3 desde FUN_0041f223, antes de la simulación) los recibe en el ciclo siguiente con
		/// FUN_00416029 → FUN_00415bbd.</summary>
		public readonly List<Mensaje> Salientes = new();

		/// <summary>FUN_00416029 sobre cada comando 0xb pendiente, en orden.</summary>
		public void RecibirSalientes()
		{
			if (Salientes.Count == 0)
				return;
			var l = Salientes.ToArray();
			Salientes.Clear();
			foreach (var m in l)
				Despachar(m.Tipo, m.De, m.A, m.Param, m.Id, m.Texto);
		}

		/// <summary>FUN_00415bbd desde fuera (lo que entrega la red: los mensajes del humano).</summary>
		public void Recibir(byte tipo, int de, int a, byte param, ushort id, string texto = "") => Despachar(tipo, de, a, param, id, texto);

		/// <summary>FUN_00415bbd: historial, la respuesta del receptor si es CPU y el efecto del hecho (tipo 1).</summary>
		void Despachar(byte tipo, int de, int a, byte param, ushort id, string texto = "")
		{
			Anotar(tipo, de, a, param, id);
			if (!p.EsCpu(a))
			{
				if (a == p.LocalDiplo)   // con DAT_004d3428 & 0x10: la partida local
					AlLocal?.Invoke(new Mensaje { Tipo = tipo, De = (byte)de, A = (byte)a, Param = param, Id = id, Texto = texto ?? "" });
			}
			else
				switch (tipo)
				{
					case 2 when id == 0x17e:   // FUN_004149c5
					{
						string pro = Saludo(a, de, Presentacion(a)), contra = pro;
						if (Op(a, de, ref pro, ref contra, false) >= 4)
							Encolar(1, a, de, 0xff, id, 3, Mas(pro, T(0x18f)));
						else
							Encolar(0, a, de, 0xff, id, 3, Mas(contra, T(0x191)));
						break;
					}
					case 2 when id == 0x17f:   // FUN_004148d6
					{
						string pro = Saludo(a, de, Presentacion(a)), contra = pro;
						var op = Op(a, de, ref pro, ref contra, false);
						if (op > 3)
							Encolar(1, a, de, 0xff, id, 3, Mas(pro, T(0x190)));
						else
						{
							if (op == 0) contra = Mas(contra, T(0x1db));
							else if (op < 3) contra = Mas(contra, T(0x1dd));
							Encolar(0, a, de, 0xff, id, 3, Mas(contra, T(0x192)));
						}
						break;
					}
					case 2 when id == 0x181:
						Ataque(a, de, param);
						break;
					case 3:
						Recursos(a, de, id);
						break;
					case 5:
						AvisoDeAliado(a, de, param, id);
						break;
					case 6 when id == 0x182:   // FUN_00414e81
					{
						string pro = T(0x237), contra = pro;
						if (Op(a, de, ref pro, ref contra, false) < 5 && Opinion.Fuerte(this, a, de))
							Encolar(0, a, de, 0xff, 0x182, 3, Mas(contra, T(0x193)));
						else
						{
							M[a * 8 + de] |= 0x80;
							Encolar(1, a, de, 0xff, 0x182, 3, Mas(pro, T(0x18e)));
						}

						break;
					}
				}

			if (tipo != 1)
				return;
			string registro = null;
			switch (id)
			{
				case 0x181:
					if (param < 8 && !EnGuerra(de, param))
					{
						if (de == p.LocalDiplo)
							p.AcumularPersonalidad(de, param, true);   // FUN_00413815 con el perfil del local
						DeclararGuerra(de, param);
						if (param == p.LocalDiplo)   // el aviso de guerra al local (DAT_004d5e60 con 0x4b91b8)
							AlLocal?.Invoke(new Mensaje { Tipo = 0, De = (byte)de, A = param, Param = 0xff, Id = 0x17d, Texto = Textos == null ? "" :
								$"{T(0x198)} {NombreDeJ(de)} {T(0x199)} {CiudadDeJ(de)}, {T(0x215)} {NacionDeJ(a)} {T(0x216)}, {T(0x187)}" });
						registro = Registro(Textos == null ? null : $"{NacionDeJ(de)} {T(0x19e)} {NacionDeJ(a)} {T(0x19c)} {NacionDeJ(param)}", de, param, id);   // 0x4b9174
					}
					break;
				case 0x17d:
					if (de == p.LocalDiplo) p.AcumularPersonalidad(de, a, true);
					registro = Registro(Textos == null ? null : $"{NacionDeJ(de)} {T(0x194)} {NacionDeJ(a)}", de, a, id);   // 0x4b90f0
					DeclararGuerra(de, a);
					break;
				case 0x17e:
					if (de == p.LocalDiplo) p.AcumularPersonalidad(de, a, false);
					registro = Registro(Textos == null ? null : $"{NacionDeJ(de)} {T(0x195)} {NacionDeJ(a)}", de, a, id);   // 0x4b90f0
					AceptarAlto(de, a);
					break;
				case 0x17f:
					if (de == p.LocalDiplo) p.AcumularPersonalidad(de, a, false);
					registro = Registro(Textos == null ? null : $"{NacionDeJ(de)} {T(0x196)} {NacionDeJ(a)}", de, a, id);   // 0x4b90f0
					AceptarAlianza(de, a);
					break;
				case 0x180:
					registro = Registro(Textos == null ? null : $"{NacionDeJ(de)} {T(0x197)} {NacionDeJ(a)}", de, a, id);   // 0x4b90f0
					RomperAlianza(de, a);
					break;
				case 0x182: Demoler(de, a); break;
				case 0x21d: Transferir(p.Finanzas, p.TopeFinanzas, de, a, param * 1000); break;
				case 0x21e: Transferir(p.Combustible, p.TopeCombustible, de, a, param * 1000); break;
				case 0x21f: Transferir(p.Metal, p.TopeMetal, de, a, param * 1000); break;
			}

			if (registro != null)   // FUN_00442f0c con el color FUN_0046bb72(de, 10)
				p.AvisarTexto(registro, ColorDe?.Invoke(de) ?? 0);
		}

		/// <summary>FUN_00415b36: si ni <paramref name="de"/> ni <paramref name="a"/> son el local, con 0x17d–0x181 se agregan las voces
		/// «$nación de$acto$nación a» (0x4b91ac: 0x1a3 + color de, 0x1c8/0x1cb/0x1c9/0x1ca/0x1c8, 0x1ce + color a).</summary>
		string Registro(string texto, int de, int a, int id)
		{
			if (texto == null || de == p.LocalDiplo || a == p.LocalDiplo)
				return texto;
			var voz = id switch { 0x17d or 0x181 => 0x1c8, 0x17e => 0x1cb, 0x17f => 0x1c9, 0x180 => 0x1ca, _ => 0 };
			if (voz == 0)
				return texto;
			return $"{texto}${0x1a3 + p.ColorDeCampamento(de)}${voz}${0x1ce + p.ColorDeCampamento(a)}";
		}

		/// <summary>FUN_00414608: le piden atacar a <paramref name="blanco"/>. Con opinión de quien pide ≥ 4: acepta si ya está en guerra con el
		/// blanco, o si su opinión del blanco es &lt; 2 con motivo (FUN_00413266) y fuerza (FUN_0041329d); si no, rechaza (parámetro 0xff).</summary>
		void Ataque(int cpu, int de, int blanco)
		{
			string pro = Presentacion(cpu), contra = pro;
			var op = Op(cpu, de, ref pro, ref contra, false);
			if (op < 4)
			{
				if (op == 0) contra = Mas(contra, T(0x1db));
				else if (op < 3) contra = Mas(contra, T(0x1dd));
				Encolar(0, cpu, de, 0xff, 0x181, 0, Mas(contra, T(0x193)));
				return;
			}

			pro = Textos == null ? "" : $"{DeQuien(cpu)} : {T(0x212)} {NombreDeJ(blanco)} {T(0x199)} {CiudadDeJ(blanco)}";   // 0x4b9154
			if (EnGuerra(cpu, blanco))
			{
				pro = Mas(pro, T((M[cpu * 8 + de] & 8) != 0 ? 0x1e4 : 0x1d0));   // FUN_00411a4a(de, cpu) = [cpu][de] & 8
				Encolar(1, cpu, de, blanco, 0x181, 0, Mas(pro, T(0x18e)));
				return;
			}

			contra = pro;
			var op2 = Op(cpu, blanco, ref contra, ref pro, true);   // razones a favor en la copia, en contra en el texto
			if (op2 < 2)
			{
				pro = Mas(pro, T(op2 == 0 ? 0x1dc : 0x1de));
				var sin = 0;
				if (!Opinion.Motivo(this, cpu, blanco))   // FUN_00413266
				{
					sin = 0x1a0;
					pro = $"{pro} {T(0x1a0)} {T(0x214)}";   // 0x4b90f0
				}

				if (!Opinion.Fuerte(this, cpu, blanco))   // FUN_0041329d
				{
					sin = sin != 0 ? 0x19e : 0x1a0;
					pro = $"{pro} {T(sin)} {T(0x213)}";
				}

				if (sin == 0)
				{
					Encolar(1, cpu, de, blanco, 0x181, 0, Mas(pro, T(0x18e)));
					return;
				}

				contra = pro;
			}
			else if (op2 is 2 or 3)
			{
				if (op2 == 2) pro = $"{pro}, {T(0x1de)} ";   // 0x4b914c
				pro = $"{pro}, {T(0x1a0)} {T(0x21b)}";        // 0x4b9140
				contra = pro;
			}
			else
				contra = Mas(contra, T(op2 == 6 ? 0x1e2 : 0x1e0));
			Encolar(0, cpu, de, 0xff, 0x181, 0, Mas(contra, T(0x193)));
		}

		/// <summary>FUN_00414a81: pedido de recursos. Con opinión &lt; 4 rechaza; si no, da según su reserva (≥ 10000: 2 · 20000: 5 · 50000: 10 ·
		/// 100000: 20 · 200000: 50, por mil), el doble si es altruista (+0x3e = 0) y la mitad si es egoísta (2). Ambas con retardo 3.</summary>
		void Recursos(int cpu, int de, ushort id)
		{
			string pro = Saludo(cpu, de, Presentacion(cpu)), contra = pro;
			if (Op(cpu, de, ref pro, ref contra, false) < 4)
			{
				Encolar(0, cpu, de, 0xff, id, 3, Mas(contra, T(0x193)));
				return;
			}

			var s = (uint)(id == 0x21d ? p.Finanzas[cpu] : id == 0x21e ? p.Combustible[cpu] : p.Metal[cpu]);
			var k = s < 10000 ? 0 : s < 20000 ? 1 : s < 50000 ? 2 : s < 100000 ? 3 : s < 200000 ? 4 : 5;
			uint n = new uint[] { 0, 2, 5, 10, 20, 50 }[k];
			var alt = ((IPartidaInvestigacion)p).Altruismo(cpu);
			n = alt == 0 ? n * 2 : alt == 2 ? n >> 1 : n;
			Encolar(1, cpu, de, (int)n, id, 3, $"{pro}, {T(0x224 + k)} {n * 1000}");   // 0x4b9168
		}

		/// <summary>FUN_00414bf4: un aliado avisa de un acto contra <paramref name="blanco"/>. Opinión del blanco 3: calla; con alto el fuego o
		/// alianza (0x17e, 0x17f) contesta 6 si la opinión es &lt; 3 y 0 si es ≥ 4; con lo hostil, al revés.</summary>
		void AvisoDeAliado(int cpu, int de, int blanco, ushort id)
		{
			var hostil = id != 0x17e && id != 0x17f;
			var t = id switch { 0x17e => 0x20f, 0x17f => 0x20d, 0x180 => 0x211, _ => 0x20b };
			string pro = Textos == null ? "" : $"{T(t)} {NacionDeJ(blanco)}", contra = pro;   // 0x4b7c48
			var op = Op(cpu, blanco, ref pro, ref contra, true);
			if (op >= 4)
				Encolar(hostil ? (byte)6 : (byte)0, cpu, de, 0xff, id, 0, Mas(pro, T(hostil ? 0x18d : 0x18c)));
			else if (op <= 2)
				Encolar(hostil ? (byte)0 : (byte)6, cpu, de, 0xff, id, 0, Mas(contra, T(hostil ? 0x18c : 0x18d)));
		}

		// ── diplomacia periódica ─────────────────────────────────────────────────────────────────────────────────────────────────────

		/// <summary>FUN_00414f6e (al principio de la fase 6 de la IA de la CPU): la ronda +0x48 avanza hasta 8 veces buscando un campamento con
		/// contacto que no esté muerto; con él, según la opinión: guerra (0, sin guerra, con motivo y fuerza), ruptura (&lt; 3 siendo aliado y
		/// leal), alianza (&gt; 4, cada 3 minutos por vez, menos de 3 veces) o alto el fuego (&gt; 3 en guerra, cada 2 minutos; gasta un rand(4)
		/// del CRT); el respeto de territorio 0x80 (con él, retira los edificios que pisan territorio ajeno si el otro tiene agravios contra
		/// él); en guerra, pide a sus aliados que ataquen; la queja de territorio (0x182) y los pedidos de recursos a los aliados (reserva &lt; 5000).</summary>
		// medido igual al exe (docs/diferenciales.tsv): FUN_00410f74 (contacto)
		public void Periodica(int cpu)
		{
			var b = Ronda[cpu];
			var hallado = false;
			for (var k = 0; k < 8 && !hallado; k++)
			{
				b = (byte)(b + 1 > 7 ? 0 : b + 1);
				Ronda[cpu] = b;
				hallado = b != cpu && p.Contacto[cpu * 8 + b] != 0 && !Muerto(b);
			}

			if (!hallado)
				return;
			var pres = Presentacion(cpu);   // puVar9
			string pro = pres, contra = pres;   // puVar7 / puVar8: se reusan (y acumulan) en los envíos de abajo
			var op = Op(cpu, b, ref pro, ref contra, false);
			var rel = M[cpu * 8 + b];
			if (op < 3)
			{
				if ((rel & 1) == 0 || lealtad[cpu] == 0)
				{
					if (op == 0 && (rel & 2) == 0 && Opinion.Motivo(this, cpu, b) && Opinion.Fuerte(this, cpu, b))
					{
						contra = Mas(contra, T(0x187));
						Encolar(1, cpu, b, 0xff, 0x17d, 0, contra);
						rel |= 2;
					}
				}
				else
				{
					contra = Mas(contra, T(0x18b));
					Encolar(1, cpu, b, 0xff, 0x180, 0, contra);
					rel &= 0xfe;
				}
			}
			else if (op > 3)
			{
				if ((rel & 2) == 0)
				{
					if (op > 4 && (rel & 1) == 0 && Espera(2, cpu, b, -1, 0x17f, 3, out var v) && v < 3)
					{
						pro = Mas(pro, T(0x189));
						if (v is 1 or 2) pro = Mas(pro, T(v == 1 ? 0x22e : 0x22f));
						Encolar(2, cpu, b, 0xff, 0x17f, 0, pro);
					}
				}
				else if (Espera(2, cpu, b, -1, 0x17e, 2, out _))
				{
					var r = p.Crt.Siguiente(4);   // ~FUN_00471bd9(4): elige el texto de la oferta
					pro = $"{T(0x22a + r)}, {T(0x188)}";
					Encolar(2, cpu, b, 0xff, 0x17e, 0, pro);
				}
			}

			M[cpu * 8 + b] &= 0x7f;
			if ((rel & 1) != 0 || ((rel & 2) == 0 && (op > 4 || !Opinion.Fuerte(this, cpu, b))))
			{
				M[cpu * 8 + b] |= 0x80;
				if (p.Agravios[b * 8 + cpu] != 0)
					Demoler(cpu, b);
			}

			if ((rel & 2) != 0)
			{
				pro = (M[cpu * 8 + b] & 8) == 0   // FUN_00411a4a(b, cpu) = [cpu][b] & 8
					? $"{T(0x18a)} {T(0x19c)}: {NacionDeJ(b)} {NombreDeJ(b)} {T(0x199)} {CiudadDeJ(b)}"     // 0x4b9184
					: $"{T(0x219)} {NacionDeJ(b)}: {NombreDeJ(b)} {T(0x199)} {CiudadDeJ(b)}, {T(0x21a)}";   // 0x4b9198
				for (var c = 0; c < 8; c++)
					if (c != cpu && c != b && !Muerto(c) && Aliados(cpu, c) && !EnGuerra(c, b) && Espera(2, cpu, c, b, 0x181, 3, out var v) && v < 3)
					{
						if (v is 1 or 2) pro = Mas(pro, T(v == 1 ? 0x22e : 0x22f));
						Encolar(2, cpu, c, b, 0x181, 0, pro);
					}
			}

			var agravios = (byte)p.Agravios[cpu * 8 + b];   // el exe mira solo el byte bajo
			if (agravios == 0)
				Borrar(6, cpu, b, -1, 0x182);
			else if ((rel & 2) == 0 && op < 4 && Espera(6, cpu, b, -1, 0x182, 3, out var q) && q < 3)
			{
				pro = $"{agravios} {T(0x1d7)}";   // 0x4b9098
				if (Aliados(cpu, b)) pro = $"{pro}, {T(0x1d3)} ";   // 0x4b914c
				pro = Mas(pro, T(q == 0 ? 0x231 : q == 1 ? 0x232 : 0x233));
				Encolar(6, cpu, b, 0xff, 0x182, 0, pro);
			}

			foreach (var (stock, id) in new[] { (p.Finanzas, 0x21d), (p.Combustible, 0x21e), (p.Metal, 0x21f) })
				if ((uint)stock[cpu] < 5000)
					for (var c = 0; c < 8; c++)
						if (c != cpu && !Muerto(c) && Aliados(cpu, c) && Espera(3, cpu, c, -1, id, 2, out var e))
						{
							pro = $"{(e != 0 ? T(0x230) : pres)}, {T(0x221 + id - 0x21d)}";
							Encolar(3, cpu, c, 0xff, id, 0, pro);
						}
		}

		// ── matriz ──────────────────────────────────────────────────────────────────────────────────────────────────────────────────

		/// <summary>FUN_00415a3a: [a][b] = (viejo &amp; 0x70) | 2; sin alto el fuego previo y con b agresor de un aliado de a (FUN_00412f45) no
		/// se marca agredido; si no, sin excusa (FUN_0041323d) |= 4; [a][b] &amp;= ~0x40. [b][a] |= 0x0a, |= 0x10 si era aliado, &amp;= 0x3a.</summary>
		void DeclararGuerra(int a, int b)
		{
			var v = M[a * 8 + b];
			M[a * 8 + b] = (byte)((v & 0x70) | 2);
			if ((v & 0x40) == 0 && Opinion.AtacoAliado(this, a, b))
			{
				for (var c = 0; c < 8; c++)   // puntúa 0x13 (+500) por cada aliado vivo de a al que b atacó
					if (c != a && c != b && Vivo(c) && Aliados(a, c) && (M[c * 8 + b] & 8) != 0)
						p.Puntuar(a, 0x13, 0, null, c);
			}
			else if (!Opinion.Excusa(this, a, b))
			{
				M[a * 8 + b] |= 4;
				p.Puntuar(a, 0x12, 0, null, b);   // agresor sin excusa: −1000
			}
			M[a * 8 + b] &= 0xbf;
			M[b * 8 + a] |= 0x0a;
			if ((M[b * 8 + a] & 1) != 0)
			{
				M[b * 8 + a] |= 0x10;
				p.Puntuar(a, 0x14, 0, null, b);   // rompe con un aliado: −2000
			}
			M[b * 8 + a] &= 0x3a;
		}

		/// <summary>FUN_00415826: por cada c vivo aliado de a al que b atacó ([c][b] &amp; 8): [c][a] |= 0x20 y a puntúa 0x15 (−500) con c
		/// de víctima. Verdadero si hubo alguno.</summary>
		bool Engano(int a, int b)
		{
			var hubo = false;
			for (var c = 0; c < 8; c++)
				if (c != a && c != b && Vivo(c) && Aliados(a, c) && (M[c * 8 + b] & 8) != 0)
				{
					M[c * 8 + a] |= 0x20;
					p.Puntuar(a, 0x15, 0, null, c);
					hubo = true;
				}
			return hubo;
		}

		/// <summary>FUN_004159bd: engaño (sin él, a puntúa 0x11); las dos = (&amp; 0x10) | 0xc0.</summary>
		void AceptarAlto(int a, int b)
		{
			if (!Engano(a, b))
				p.Puntuar(a, 0x11, 0, null, b);   // alto el fuego sin engaño: +1000
			M[a * 8 + b] = (byte)((M[a * 8 + b] & 0x10) | 0xc0);
			M[b * 8 + a] = (byte)((M[b * 8 + a] & 0x10) | 0xc0);
		}

		/// <summary>FUN_00415941: engaño; las dos = (&amp; 0xd1) | 0x81 y contacto mutuo (registro +0x40); con el local de un lado, lo del otro
		/// explora (FUN_004158ac = Partida.VistaDelAliado).</summary>
		void AceptarAlianza(int a, int b)
		{
			Engano(a, b);
			M[a * 8 + b] = (byte)((M[a * 8 + b] & 0xd1) | 0x81);
			M[b * 8 + a] = (byte)((M[b * 8 + a] & 0xd1) | 0x81);
			p.Contacto[a * 8 + b] = p.Contacto[b * 8 + a] = 1;
			if (a == p.LocalDiplo)
				p.VistaDelAliado(b);
			else if (b == p.LocalDiplo)
				p.VistaDelAliado(a);
		}

		/// <summary>FUN_00415a18: las dos &amp;= 0xd0.</summary>
		void RomperAlianza(int a, int b)
		{
			M[a * 8 + b] &= 0xd0;
			M[b * 8 + a] &= 0xd0;
		}

		/// <summary>FUN_00414e1f: cada edificio de <paramref name="quien"/> con +0x32 &amp; 0x40 con alguna celda de su huella en territorio de
		/// <paramref name="de"/> (0x2b8 = FUN_0040ad60) se destruye (0x244(1)).</summary>
		public void Demoler(int quien, int de)
		{
			foreach (var e in p.Edificios.ToArray())
				if (e.Dueno == quien && (e.Banderas & 0x400000) != 0 && PisaTerritorio(e, de))
					p.DestruirPorDiplomacia(e);
		}

		/// <summary>vslot 0x2b8 = FUN_0040ad60: ¿alguna celda de la huella del edificio es territorio de <paramref name="de"/> (0xff = sin
		/// dueño)?</summary>
		public bool PisaTerritorio(Unidades.Edificio e, int de)
		{
			for (var j = 0; j < e.Huella; j++)
				for (var i = 0; i < e.Huella; i++)
					if ((p.Territorio.Capa(e.X + i, e.Y + j) & 0xff) == de)
						return true;
			return false;
		}

		/// <summary>FUN_00415741: pasa min(cuánto, lo que tiene quien da); quien recibe queda topado a su tope del recuento; si quien da es el
		/// local, su generosidad (Partida.Regalo).</summary>
		void Transferir(int[] stock, int[] tope, int de, int a, int cuanto)
		{
			var pasa = (uint)System.Math.Min((uint)cuanto, (uint)stock[de]);
			stock[de] = (int)((uint)stock[de] - pasa);
			var r = (uint)stock[a] + pasa;
			stock[a] = (int)System.Math.Min(r, (uint)tope[a]);
			if (de == p.LocalDiplo)
				p.Regalo(pasa, (uint)stock[de]);   // la generosidad del perfil del local
		}

		// ── IMundoDiplomatico (para Opinion) ──────────────────────────────────────────────────────────────────────────────────────

		static readonly int[] Todos = { 0, 1, 2, 3, 4, 5, 6, 7 };
		public IReadOnlyList<int> Campamentos => Todos;
		public byte Rel(int a, int b) => Rango(a, b) ? M[a * 8 + b] : (byte)0;
		public int Poder(int j) => j < 8 ? p.Poder[j] : 0;
		public int Agravios(int a, int b) => Rango(a, b) ? p.Agravios[a * 8 + b] : 0;
		public int Nacion(int j) => nacion[j];
		public void FijarLealtadCautela(int j, int lealtadJ, int cautelaJ) => (lealtad[j], cautela[j]) = ((byte)lealtadJ, (byte)cautelaJ);
		/// <summary>Fija la identidad de j sin su nación: nombre (+0x15), comandante (+4) y base de nombres (+5).</summary>
		public void FijarIdentidad(int j, string nombre, byte comandante, byte baseNombres) =>
			identidad[j & 7] = (nombre, identidad[j & 7].Item2, comandante, baseNombres);

		/// <summary>Fija el rango del jefe de j (registro +0x49).</summary>
		public void FijarRango(int j, int rango) => rangoJefe[j & 7] = (byte)rango;

		/// <summary>Fija la nación (registro de jugador +3) y la ideología (+0x4a) de j (perfil del jugador o escenario).</summary>
		public void FijarNacionIdeologia(int j, int nacionJ, int ideologiaJ) => (nacion[j], ideologia[j]) = ((byte)nacionJ, (byte)ideologiaJ);
		public int Altruismo(int j) => ((IPartidaInvestigacion)p).Altruismo(j);
		public int Lealtad(int j) => lealtad[j];
		public int Cautela(int j) => cautela[j];
		public int Ideologia(int j) => ideologia[j];
		public bool Contacto(int a, int b) => Rango(a, b) && p.Contacto[a * 8 + b] != 0;
		public int Siguiente(int cpu) => throw new System.NotSupportedException("la ronda es la de Periodica");
		public int? Recurso(int j, int id) => id == 0x21d ? p.Finanzas[j] : id == 0x21e ? p.Combustible[j] : p.Metal[j];
		public void Enviar(byte tipo, int de, int a, int param, int id, int retardo = 0) => Encolar(tipo, de, a, param < 0 ? 0xff : param, id, retardo);
		public void Respetar(int a, int b, bool si) => M[a * 8 + b] = (byte)(si ? M[a * 8 + b] | 0x80 : M[a * 8 + b] & 0x7f);
	}
}
