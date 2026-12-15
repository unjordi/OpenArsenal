using Logica = OpenArsenal.Logica;

namespace OpenArsenal.Motor
{
	/// <summary>Consultas de la diplomacia sobre la matriz (DAT_004c8aa8 [a·8 + b]), los agravios (DAT_004c8ae8) y el poder (registro +8 de
	/// DAT_004c8758).</summary>
	public sealed partial class Partida
	{
		bool Rango8(int a, int b) => a >= 0 && a < 8 && b >= 0 && b < 8;

		/// <summary>FUN_004119f8: ni aliados ni en guerra ([a][b] &amp; 3 == 0). FUN_00454743: lo mismo entre los dueños de dos objetos.</summary>
		public bool Neutral(int a, int b) => Rango8(a, b) && (diplomacia[a * 8 + b] & 3) == 0;

		/// <summary>FUN_00411a73: a respeta el territorio de b ([a][b] &amp; 0x80).</summary>
		public bool RespetaTerritorio(int a, int b) => Rango8(a, b) && (diplomacia[a * 8 + b] & 0x80) != 0;

		/// <summary>FUN_00411ad9: agravios de a contra b; FUN_00411b1e: ¿alguno?</summary>
		public int AgraviosDe(int a, int b) => Rango8(a, b) ? Agravios[a * 8 + b] : 0;
		public bool TieneAgravio(int a, int b) => AgraviosDe(a, b) != 0;

		/// <summary>FUN_00411b4c: poder de los 8 campamentos en guerra con a (FUN_00411a22); FUN_00411b82: el de sus aliados (FUN_004119d2).</summary>
		public int PoderEnGuerra(int a)
		{
			var s = 0;
			for (var c = 0; c < 8; c++)
				if (EnGuerra(a, c))
					s += Poder[c];
			return s;
		}

		public int PoderAliado(int a)
		{
			var s = 0;
			for (var c = 0; c < 8; c++)
				if (a < 8 && (diplomacia[a * 8 + c] & 1) != 0)
					s += Poder[c];
			return s;
		}

		/// <summary>FUN_00411bb8: a no está en guerra con b.</summary>
		public bool NoEnGuerra(int a, int b) => !EnGuerra(a, b);

		/// <summary>FUN_0041302a (Opinion.Victima): algún c de los 8 (también b) con [b][c] &amp; 8 y [c][b] &amp; 4. FUN_00413006 (Opinion.Agresor):
		/// algún [b][c] &amp; 4.</summary>
		public bool EsVictima(int b) => Logica.Diplomacia.Opinion.Victima(Diplo, b);
		public bool EsAgresor(int b) => Logica.Diplomacia.Opinion.Agresor(Diplo, b);

		/// <summary>FUN_00413055 (Logica.Diplomacia.Opinion.Relativo): a·100/b, cada uno ≥ 100 → 0 &lt;33 · 1 &lt;66 · 2 &lt;150 · 3 &lt;300 · 4.</summary>
		public static int PoderRelativo(int a, int b) => Logica.Diplomacia.Opinion.Relativo(a, b);

		/// <summary>FUN_0041309f / FUN_004130cc: el campamento de menor / mayor poder que no es a (el primero en empate; 8 = ninguno: el mayor
		/// exige poder &gt; 0 y el menor &lt; 0x7ffffffe).</summary>
		public int MasDebil(int a)
		{
			int r = 8, v = 0x7ffffffe;
			for (var c = 0; c < 8; c++)
				if (Poder[c] < v && c != a)
					(r, v) = (c, Poder[c]);
			return r;
		}

		public int MasFuerte(int a)
		{
			int r = 8, v = 0;
			for (var c = 0; c < 8; c++)
				if (v < Poder[c] && c != a)
					(r, v) = (c, Poder[c]);
			return r;
		}

		/// <summary>FUN_004133f9 (Opinion.Afinidad): afinidad de las naciones (registro de jugador +3); FUN_00413479 (Opinion.Ideologia):
		/// cercanía de las ideologías (+0x4a).</summary>
		public int Afinidad(int a, int b) => Logica.Diplomacia.Opinion.Afinidad(Diplo, a, b);
		public int CercaniaIdeologica(int a, int b) => Logica.Diplomacia.Opinion.Ideologia(Diplo, a, b);

		/// <summary>FUN_004118f1 (al empezar una partida nueva): la matriz en 0 con la diagonal en aliado (1), la fila de agravios de cada
		/// campamento en 0 (FUN_00411a9a) y las listas de historial y de mensajes vacías (FUN_0041196b).</summary>
		public void ReiniciarDiplomacia()
		{
			System.Array.Clear(diplomacia);
			for (var j = 0; j < 8; j++)
			{
				diplomacia[j * 9] = 1;
				System.Array.Clear(Agravios, j * 8, 8);
			}
			VaciarListasDiplomacia();
		}

		/// <summary>FUN_0041196b: vacía el historial (DAT_004c8b68) y la cola de mensajes (DAT_004c8a98).</summary>
		public void VaciarListasDiplomacia()
		{
			Diplo.Historial.Clear();
			Diplo.Cola.Clear();
		}

		/// <summary>FUN_004119b0: los 64 bytes de la matriz que se escriben al guardar (vslot 0x68 del archivo).</summary>
		public byte[] MatrizParaGuardar() => (byte[])diplomacia.Clone();

		/// <summary>Personalidad diplomática del jugador local en su perfil (.apf 0x4d40b8 generosidad, 0x4d40b9 valentía, 0x4d40ba lealtad;
		/// −5…5).</summary>
		public sbyte PerfilGenerosidad, PerfilValentia, PerfilLealtad;

		/// <summary>DAT_004c835c para la diplomacia (Partida.JugadorLocal o, por omisión, el humano del archivo).</summary>
		internal int LocalDiplo => JugadorLocalEfectivo;

		/// <summary>Registro +2 del campamento j: su color.</summary>
		/// <summary>El color de campspal del campamento (registro +2): el del archivo, el del perfil (FUN_0044f772) o el de la sala (FUN_0044f3be).</summary>
		public int ColorDeCampamento(int j) => color[j & 7];

		/// <summary>FUN_004158ac(dueño): la 0x190(1) de cada objeto de la lista de tierra y luego de cada edificio de ese dueño, en orden.
		/// Unidades FUN_0041b03f: aliado del local (bit 0 de la matriz) → explora su celda con el radio de visión del tipo (+0x15). Edificios
		/// FUN_0041b0c3: aliado del local → explora su 0xbc con radio 6 (0–12 el centro ~FUN_0040a36a, campamento su celda FUN_0040c3fe, grupo
		/// FUN_00426ad7).</summary>
		internal void VistaDelAliado(int dueno)
		{
			bool aliado(int d) => d is >= 0 and < 8 && LocalDiplo is >= 0 and < 8 && (diplomacia[d * 8 + LocalDiplo] & 1) != 0;
			foreach (var o in Tierra.ToArray())
				if (DuenoTierra(o) == dueno && aliado(dueno))
				{
					var c = CeldaTierra(o);
					Explorar(c & 0xff, c >> 8, Datos.Unidades.Vision[TipoTierra(o)]);
				}

			foreach (var e in Edificios.ToArray())
				if (e.Dueno == dueno && aliado(dueno))
				{
					var c = e.Tipo switch { 13 => e.X | e.Y << 8, 14 => CentroDeGrupo(e), _ => e.Centro(Mundo) };
					Explorar(c & 0xff, c >> 8, 6);
				}
		}


		/// <summary>Al empezar la partida (~FUN_0044f772): cada contador del perfil pasa por FUN_0045d8a0 (≥ 3 → 2 · −2…2 → 1 · ≤ −3 → 0) y va
		/// al registro del campamento local: lealtad → +0x3c, valentía → +0x3d (cautela), generosidad → +0x3e (altruismo)
		/// (Logica.Diplomacia.Personalidad.Registros).</summary>
		public void AplicarPersonalidad()
		{
			var (l, c, a) = Logica.Diplomacia.Personalidad.Registros(PerfilGenerosidad, PerfilValentia, PerfilLealtad);
			Diplo.FijarLealtadCautela(LocalDiplo, l, c);
			altruismo[LocalDiplo & 7] = (byte)a;
		}

		/// <summary>FUN_00413815 desde FUN_00415bbd: un hecho 0x17d–0x181 del jugador local acumula en su perfil las razones (Asesor.Razones,
		/// guerra con 0x181 y 0x17d), cada contador topado en ±5.</summary>
		internal void AcumularPersonalidad(int de, int a, bool guerra)
		{
			int g = PerfilGenerosidad, v = PerfilValentia, l = PerfilLealtad;
			Logica.Diplomacia.Asesor.Razones(_ => "", Diplo, new FichasDiplo(this), de, a, guerra, "", ref g, ref v, ref l);
			(PerfilGenerosidad, PerfilValentia, PerfilLealtad) = ((sbyte)g, (sbyte)v, (sbyte)l);
		}

		/// <summary>FUN_00415741 con el local de quien da: la generosidad del perfil (Personalidad.Regalo).</summary>
		internal void Regalo(uint pasa, uint queda) => PerfilGenerosidad = Logica.Diplomacia.Personalidad.Regalo(PerfilGenerosidad, pasa, queda);

		sealed class FichasDiplo : Logica.Diplomacia.IFichas
		{
			readonly Partida p;
			public FichasDiplo(Partida p) => this.p = p;
			public string Nombre(int j) => p.Diplo.NombreDe(j);
			public int Rango(int j) => p.Diplo.RangoJefe(j);
			public int Color(int j) => p.color[j & 7];
			public int Puesto(int j) => p.Puesto[j & 7];
			public int Nivel(int j) => p.Nivel[j & 7];
			public bool Activo(int j) => p.Diplo.Vivo(j);
		}

		// ── panel de diplomacia del jugador ──

		/// <summary>FUN_00411bda: el tipo con que se envía una acción: 0x17d y 0x180 hechos (1), 0x182 aviso de territorio (6), 0x21d–0x21f
		/// regalos (3), el resto propuestas (2).</summary>
		public static int TipoDeEnvio(int id) => id is 0x17d or 0x180 ? 1 : id == 0x182 ? 6 : id is > 0x21c and < 0x220 ? 3 : 2;

		string TextoDiplo(int id) => Diplo.Textos?.Invoke(id) ?? "";

		/// <summary>FUN_00411bda: el local envía la acción del panel a a con su parámetro y el texto del panel (+0x6a).</summary>
		public void EnviarDelJugador(int id, int a, int param, string texto = "") =>
			Diplo.EncolarDelJugador((byte)TipoDeEnvio(id), LocalDiplo, a, param, id, texto);

		/// <summary>FUN_00411c4f: acepta la propuesta recibida (hecho, tipo 1, al emisor con su parámetro); el texto es el 0x18f (alto el fuego),
		/// 0x190 (alianza), 0x18e (ataque) o el del panel.</summary>
		public void AceptarDelJugador(int id, int emisor, int param, string texto = "") =>
			Diplo.EncolarDelJugador(1, LocalDiplo, emisor, param, id, id switch { 0x17e => TextoDiplo(0x18f), 0x17f => TextoDiplo(0x190), 0x181 => TextoDiplo(0x18e), _ => texto });

		/// <summary>FUN_00411cbb: la rechaza (tipo 0, parámetro 0xff) con el texto 0x191 (alto el fuego), 0x192 (alianza) o 0x193.</summary>
		public void RechazarDelJugador(int id, int emisor) =>
			Diplo.EncolarDelJugador(0, LocalDiplo, emisor, 0xff, id, TextoDiplo(id == 0x17e ? 0x191 : id == 0x17f ? 0x192 : 0x193));

		/// <summary>FUN_0041285b con el filtro de cada botón (FUN_004162d0 guerra 0x17d, FUN_004162fd alto 0x17e, FUN_0041632a alianza 0x17f,
		/// FUN_00416357 ataque 0x181, FUN_00416384 ruptura 0x180, FUN_004163b1 recursos 0x21c, FUN_004163da territorio 0x182;
		/// Logica.Diplomacia.Panel.EsObjetivo): los campamentos j ≠ local con contacto (registro +0x40 + j) que pasan el filtro.</summary>
		public System.Collections.Generic.List<int> ObjetivosDelPanel(int id)
		{
			var l = new System.Collections.Generic.List<int>();
			var y = LocalDiplo;
			for (var j = 0; j < 8; j++)
				if (j != y && Contacto[y * 8 + j] != 0 && Logica.Diplomacia.Panel.EsObjetivo(id, diplomacia[y * 8 + j], Agravios[y * 8 + j]))
					l.Add(j);
			return l;
		}

		/// <summary>FUN_0041285b con 0x181: la segunda lista, contra quién atacar: j ≠ local con contacto y en guerra con el local.</summary>
		public System.Collections.Generic.List<int> BlancosDeAtaque()
		{
			var l = new System.Collections.Generic.List<int>();
			var y = LocalDiplo;
			for (var j = 0; j < 8; j++)
				if (j != y && Contacto[y * 8 + j] != 0 && EnGuerra(y, j))
					l.Add(j);
			return l;
		}

		/// <summary>El consejo del asesor de alianzas sobre p2 (FUN_00413ac3 para una oferta, FUN_00413b6c para una guerra;
		/// Logica.Diplomacia.Asesor.Consejo): la ficha FUN_0041352a (título del rango FUN_0045d8b1, lista FUN_004132e9, afinidad de nación
		/// FUN_004133f9), las razones FUN_00413815 y los rasgos FUN_0041335a; texto = los mensajes del juego.</summary>
		public string ConsejoDelAsesor(System.Func<int, string> texto, int p1, int p2, bool guerra) =>
			Logica.Diplomacia.Asesor.Consejo(texto, Diplo, new FichasDiplo(this), p1, p2, guerra);

		/// <summary>FUN_004130f6 "I am &lt;nombre&gt; of &lt;país&gt;", FUN_00413134 "from &lt;nombre&gt;", FUN_0041315f el saludo por el poder relativo
		/// y FUN_00413c16 la plantilla de un mensaje (Asesor.Presentacion, De, Saludo, Plantilla).</summary>
		public string Presentacion(System.Func<int, string> texto, string nombre, string pais) => Logica.Diplomacia.Asesor.Presentacion(texto, nombre, pais);
		public string DeQuien(System.Func<int, string> texto, string nombre) => Logica.Diplomacia.Asesor.De(texto, nombre);
		public string Saludo(System.Func<int, string> texto, string buf, int a, int b) => Logica.Diplomacia.Asesor.Saludo(texto, Diplo, buf, a, b);
		public static string PlantillaMensaje(System.Func<int, string> texto, string buf, int id, int n) => Logica.Diplomacia.Asesor.Plantilla(texto, buf, id, n);
	}
}
