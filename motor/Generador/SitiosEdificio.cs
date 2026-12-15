using System;
using System.Collections.Generic;
using OpenArsenal.Motor.Unidades;

namespace OpenArsenal.Motor.Generador
{
	/// <summary>Interfaz de sitios de los edificios para el generador de escenarios (vslots 0x2cc «celda apta» y 0x2d0 «sitio válido» de las
	/// clases de edificio): lee la capa de zonas (DAT_004ca1c4), el territorio (DAT_004ca1c8), la rejilla y la capa de costes (DAT_004ca1cc).
	/// <paramref name="dueno"/> es el campamento (+0x1c del objeto).</summary>
	/// <summary>Un edificio por ubicar: el objeto de la fábrica con su esquina (+0x34), dueño (+0x1c, +0x1d) y encargo (+0x48).</summary>
	public readonly record struct Candidato(int Tipo, int X, int Y, int Dueno, int Encargo);

	public sealed class SitiosEdificio
	{
		/// <summary>La lista global de edificios (DAT_004c83a4) que recorren los buscadores del generador.</summary>
		public IReadOnlyList<Edificio> Edificios
		{
			get => global.Elementos;
			set => global = value is List<Edificio> l ? new ListaCursor<Edificio>(l) : new ListaCursor<Edificio>(new List<Edificio>(value));
		}

		ListaCursor<Edificio> global = new(new List<Edificio>());

		/// <summary>La lista global con su cursor (DAT_004c83a0 y DAT_004c83a8).</summary>
		public ListaCursor<Edificio> ListaGlobal => global;

		/// <summary>Usa una lista global ya armada (con su cursor).</summary>
		public void UsarLista(ListaCursor<Edificio> lista) => global = lista;

		/// <summary>El recorrido que hacen los buscadores del exe: el cursor global al primero y, por elemento, hacia adelante; al terminar queda en la
		/// cola y, si el llamador deja de recorrer, en el elemento donde paró.</summary>
		public IEnumerable<Edificio> Escanear()
		{
			for (var i = 0; i < global.Count; i++)
			{
				global.Cursor = i;
				yield return global.Elementos[i];
			}

			global.Cursor = global.Count;
		}

		readonly Mundo mundo;
		readonly Func<int, int, int> territorio;
		readonly byte[] coste;

		/// <summary>Sustituye el contenido de las capas de costes (DAT_004ca1cc y DAT_004ca1d0), como al volver a correr FUN_004392c3.</summary>
		public void FijarCostes(byte[] nuevo, sbyte[] nuevo2)
		{
			Array.Copy(nuevo, coste, coste.Length);
			Coste2 = nuevo2;
		}

		public SitiosEdificio(Mundo mundo, Func<int, int, int> territorio, byte[] coste)
		{
			this.mundo = mundo;
			this.territorio = territorio;
			this.coste = coste;
		}

		/// <summary>FUN_00436c53: índice de la celda con una sola envoltura por eje.</summary>
		/// <summary>Diagnóstico: hash del byte bajo del territorio de todo el mapa.</summary>
		public uint HashTerritorio()
		{
			uint h = 0;
			for (var y = 0; y < mundo.Alto; y++)
				for (var x = 0; x < mundo.Ancho; x++)
					h = unchecked(h * 1000003 + (uint)(territorio(x, y) & 0xff));
			return h;
		}

		/// <summary>El byte de la capa de costes (DAT_004ca1cc) de la celda, con signo.</summary>
		public int Coste(int x, int y) => (sbyte)coste[Indice(x, y)];

		public int Indice(int x, int y)
		{
			if (x < 0) x += mundo.Ancho; else if (mundo.Ancho <= x) x -= mundo.Ancho;
			if (y < 0) y += mundo.Alto; else if (mundo.Alto <= y) y -= mundo.Alto;
			return y * mundo.Ancho + x;
		}

		public int ZonaAlta(int i) => (mundo.Zonas.Cruda(i % mundo.Ancho, i / mundo.Ancho) >> 8) & 0xff;

		/// <summary>FUN_00437480: el territorio de la celda es libre (0xff) o del dueño.</summary>
		public bool DuenoCompatible(int i, int dueno)
		{
			var t = (sbyte)territorio(i % mundo.Ancho, i / mundo.Ancho);
			return t == -1 || t == (sbyte)dueno;
		}

		/// <summary>La vslot 0x2cc del edificio del tipo: ¿la celda (índice de FUN_00436c53) sirve para su huella?</summary>
		public bool Apta(int tipo, int i, int dueno)
		{
			var x = i % mundo.Ancho; var y = i / mundo.Ancho;
			switch (tipo)
			{
				case 2:   // FUN_0043744a: zona 0x7700 == 0x1000
					return (mundo.Zonas.Cruda(x, y) & 0x7700) == 0x1000 && DuenoCompatible(i, dueno);
				case 3:   // FUN_004375ab: astillero, bit 0x20 de la zona
					return (ZonaAlta(i) & 0x20) != 0 && DuenoCompatible(i, dueno);
				case 4:   // FUN_0043760c: aeródromo, bit 0x800 de la rejilla y zona libre
					return (mundo.Celda(x, y) & 0x800) != 0 && (ZonaAlta(i) & 0x67) == 0 && DuenoCompatible(i, dueno);
				case 5:   // FUN_0043757e: refinería, bit 0x40 de la zona
					return (ZonaAlta(i) & 0x40) != 0 && DuenoCompatible(i, dueno);
				case 6:   // FUN_00437c27: búnker
					return (ZonaAlta(i) & 99) == 0 && DuenoCompatible(i, dueno);
				case 1:
				case 10:   // FUN_004378e0: tile en el conjunto del bulldozer (0x4c8c40) y zona libre
					return mundo.PasableTile(0, mundo.Celda(x, y) & 0x1ff) && (ZonaAlta(i) & 0x67) == 0 && DuenoCompatible(i, dueno);
				default:   // FUN_00437d1d (casa, radar, rotonda y demás)
					return (ZonaAlta(i) & 0x67) == 0 && DuenoCompatible(i, dueno);
			}
		}

		/// <summary>FUN_00437d4a (la 0x2d0 de astillero, refinería y los tipos 11–14): las cuatro esquinas de la huella son aptas y cabe (0x2c4).</summary>
		public bool Sitio(int tipo, int x, int y, int dueno, int huella, Func<int, int, bool> cabe)
		{
			return Apta(tipo, Indice(x, y), dueno) && Apta(tipo, Indice(x + huella - 1, y), dueno)
				&& Apta(tipo, Indice(x, y + huella - 1), dueno) && Apta(tipo, Indice(x + huella - 1, y + huella - 1), dueno) && cabe(x, y);
		}

		/// <summary>FUN_00437a82 (la 0x2d0 del tipo 9): coste de (x + 1, y + 1) mayor que 6 y sitio válido.</summary>
		public bool Sitio9(int x, int y, int dueno, int huella, Func<int, int, bool> cabe) =>
			(sbyte)coste[Indice(x + 1, y + 1)] > 6 && Sitio(9, x, y, dueno, huella, cabe);

		int Lado(int tipo) => tipo < Datos.Edificios.Huella.Length ? Datos.Edificios.Huella[tipo] : 0;   // los grupos de la IA (13, 14) miden 0 (vslot 0xa4)

		int Dist(int ax, int ay, int bx, int by) => mundo.Distancia(ax, ay, bx, by) & 0xff;

		int Centro(Candidato c) { var o = Lado(c.Tipo) >> 1; var (x, y) = mundo.Envolver(c.X + o, c.Y + o); return x | y << 8; }

		int Entrada(Candidato c) { var o = Lado(c.Tipo) - 1; var (x, y) = mundo.Envolver(c.X + o, c.Y + o); return x | y << 8; }

		static bool Dueno(int pedido, int dueno) => pedido == -1 || pedido == dueno;

		/// <summary>FUN_00435a15: un edificio armado (vslot 0x44: búnker y rotonda) con ese encargo y dueño, a distancia ≤ radio entre esquinas.</summary>
		public Edificio ArmadoCerca(Candidato s, int radio, int encargo, int dueno, Edificio propio = null)
		{
			foreach (var e in Escanear())
				if (!ReferenceEquals(e, propio) && e.Tipo is 6 or 8 && (sbyte)e.Encargo == (sbyte)encargo && Dueno(dueno, e.Dueno) && Dist(s.X, s.Y, e.X, e.Y) <= radio)
					return e;
			return null;
		}

		/// <summary>FUN_00435aa0: un edificio del tipo y dueño a distancia ≤ radio entre centros.</summary>
		public Edificio TipoCerca(Candidato s, int radio, int tipo, int dueno, Edificio propio = null)
		{
			var c = Centro(s);
			foreach (var e in Escanear())
			{
				if (e.Tipo != tipo || !Dueno(dueno, e.Dueno) || ReferenceEquals(e, propio)) continue;
				var ec = e.Centro(mundo);
				if (Dist(c & 0xff, c >> 8, ec & 0xff, ec >> 8) <= radio)
					return e;
			}

			return null;
		}

		/// <summary>FUN_004374ad: fundiciones del dueño a menos de 8 de la mina (tipo 12) más cercana a 7 del candidato.</summary>
		public int FundicionesJuntoAMina(Candidato s, Edificio propio = null)
		{
			var mina = TipoCerca(s, 7, 12, -1, propio);
			if (mina == null) return 0;
			var mc = mina.Centro(mundo);
			var n = 0;
			foreach (var e in Escanear())
			{
				if (e.Tipo != 2 || e.Dueno != s.Dueno || ReferenceEquals(e, propio)) continue;
				var ec = e.Centro(mundo);
				if (Dist(mc & 0xff, mc >> 8, ec & 0xff, ec >> 8) < 8) n++;
			}

			return n & 0xff;
		}

		/// <summary>FUN_00435b41 con el origen en la entrada (0xb4): otro edificio del tipo y dueño al que llega una ruta de costo &lt; tope.</summary>
		public Edificio RutaAOtro(Candidato s, int tope, int tipo, int dueno, Edificio propio = null)
		{
			var o = Entrada(s);
			foreach (var e in Escanear())
				if (e.Tipo == tipo && e.Dueno == dueno && !ReferenceEquals(e, propio) && mundo.CostoRuta(0, o, e.Entrada(mundo), tope, out _))
					return e;
			return null;
		}

		bool Sondas(Candidato s, (int, int)[] puntos, Func<int, int, bool> cabe) =>
			Array.TrueForAll(puntos, d => Apta(s.Tipo, Indice(s.X + d.Item1, s.Y + d.Item2), s.Dueno)) && cabe(s.X, s.Y);

		static readonly (int, int)[] Fabrica = { (0, 0), (1, 0), (3, 0), (0, 2), (4, 2), (0, 4), (2, 4), (4, 4) };
		static readonly (int, int)[] Aerodromo = { (0, 0), (2, 0), (4, 0), (-1, 2), (5, 2), (-1, 5), (2, 5), (5, 5) };
		static readonly (int, int)[] Base = { (0, 0), (2, 0), (4, 0), (0, 2), (4, 2), (0, 5), (2, 5), (4, 5) };

		/// <summary>La vslot 0x2d0 de los tipos que miran la lista de edificios (fundición FUN_00437554, fábrica 00437797, aeródromo FUN_0043764a,
		/// búnker FUN_00437c54, radar FUN_004375d8, rotonda FUN_00437bd0, base FUN_00437932). La base escribe su entrada en <paramref name="entradaBase"/>
		/// (DAT_004c83d4 + dueño·0x20) si el sitio vale.</summary>
		public bool SitioConListas(Candidato s, Func<int, int, bool> cabe, out int entradaBase, Edificio propio = null)
		{
			entradaBase = -1;
			var h = Lado(s.Tipo);
			bool Sitio_() => Sitio(s.Tipo, s.X, s.Y, s.Dueno, h, cabe);
			switch (s.Tipo)
			{
				case 2: return Sitio_() && FundicionesJuntoAMina(s, propio) < 2;
				case 1: return Sondas(s, Fabrica, cabe) && RutaAOtro(s, 0x10, 1, s.Dueno, propio) == null;
				case 4: return Sondas(s, Aerodromo, cabe) && TipoCerca(s, 0x10, 4, s.Dueno, propio) == null;
				case 7: return Sitio_() && TipoCerca(s, 0x14, 7, s.Dueno, propio) == null;
				case 8: return (sbyte)coste[Indice(s.X + 1, s.Y + 1)] > 5 && Sitio_() && TipoCerca(s, 10, 8, s.Dueno, propio) == null;
				case 6:
					switch ((sbyte)s.Encargo)
					{
						case 0x27: return Sitio_() && ArmadoCerca(s, 4, 0x27, s.Dueno, propio) == null;
						case 0x28: return (sbyte)coste[Indice(s.X, s.Y)] >= 6 && Sitio_() && ArmadoCerca(s, 5, 0x28, s.Dueno, propio) == null;
						case 0x29: return (sbyte)coste[Indice(s.X, s.Y)] >= 4 && Sitio_() && ArmadoCerca(s, 6, 0x29, s.Dueno, propio) == null;
						default: return Sitio_();
					}
				case 10:
					if (!Sondas(s, Base, cabe)) return false;
					entradaBase = Entrada(s);
					return true;
				default: throw new ArgumentOutOfRangeException(nameof(s));
			}
		}

		/// <summary>Capa DAT_004ca1d0 (bytes con signo): la usan las puntuaciones de las regiones.</summary>
		public sbyte[] Coste2 { get; set; }

		(int X0, int Y0, int X1, int Y1) Margen(int tipo)
		{
			var d = Infra.DatosInfra.MargenSitio;
			short S(int o) => BitConverter.ToInt16(d, tipo * 8 + o);
			return (S(0), S(2), S(4), S(6));
		}

		/// <summary>La vslot 0x2d4 (FUN_0043a23b): marca la huella con 0x800 en la rejilla y resta 0x100 a la zona de cada celda del margen.</summary>
		public void Quitar(Candidato s)
		{
			var h = Lado(s.Tipo);
			for (var j = 0; j < h; j++)
				for (var i = 0; i < h; i++)
				{
					var (x, y) = (Indice(s.X + i, s.Y + j) % mundo.Ancho, Indice(s.X + i, s.Y + j) / mundo.Ancho);
					mundo.PonerCelda(x, y, mundo.Celda(x, y) | 0x800);
				}

			var (x0, y0, x1, y1) = Margen(s.Tipo);
			for (var cy = s.Y + y0; cy <= s.Y + y1; cy++)
				for (var cx = s.X + x0; cx <= s.X + x1; cx++)
				{
					var i = Indice(cx, cy);
					mundo.Zonas.Sumar(i % mundo.Ancho, i / mundo.Ancho, -0x100);
				}
		}

		/// <summary>FUN_0043a31c (la 0x2d8 de la mayoría): suma el coste de las celdas aptas del margen, le suma 0x100 a su zona, devuelve la huella
		/// a construible (&amp; 0xf7ff) y descuenta la capa DAT_004ca1d0 bajo la huella. Devuelve el total (u16).</summary>
		public int Puntuar(Candidato s)
		{
			var h = Lado(s.Tipo);
			var total = 0;
			var (x0, y0, x1, y1) = Margen(s.Tipo);
			for (var cy = s.Y + y0; cy <= s.Y + y1; cy++)
				for (var cx = s.X + x0; cx <= s.X + x1; cx++)
				{
					var i = Indice(cx, cy);
					if (Apta(s.Tipo, i, s.Dueno)) total += (sbyte)coste[i];
					mundo.Zonas.Sumar(i % mundo.Ancho, i / mundo.Ancho, 0x100);
				}

			for (var j = 0; j < h; j++)
				for (var i2 = 0; i2 < h; i2++)
				{
					var i = Indice(s.X + i2, s.Y + j);
					var (x, y) = (i % mundo.Ancho, i / mundo.Ancho);
					mundo.PonerCelda(x, y, mundo.Celda(x, y) & 0xf7ff);
					total -= Coste2[i];
				}

			return total & 0xffff;
		}

		/// <summary>FUN_00439ecf (la 0x2d8 de la casa): por cada celda de la huella, devuelve la construible, le suma 0x100 a la zona y acumula
		/// coste − coste2, desde −(distancia de su centro al punto DAT_004ca26c[dueño], celdas x | y &lt;&lt; 8).</summary>
		public int PuntuarCasa(Candidato s, int punto)
		{
			var h = Lado(s.Tipo);
			var c = Centro(s);
			var total = -Dist(c & 0xff, c >> 8, punto & 0xff, punto >> 8);
			for (var j = 0; j < h; j++)
				for (var i2 = 0; i2 < h; i2++)
				{
					var i = Indice(s.X + i2, s.Y + j);
					var (x, y) = (i % mundo.Ancho, i / mundo.Ancho);
					mundo.PonerCelda(x, y, mundo.Celda(x, y) & 0xf7ff);
					mundo.Zonas.Sumar(x, y, 0x100);
					total += (sbyte)coste[i] - Coste2[i];
				}

			return total & 0xffff;
		}

		/// <summary>La vslot 0x2d4 del astillero y la refinería (FUN_00439fec): marca con 0x800 las celdas de la huella que no son costa y quita el
		/// bit 0x400 de la zona del margen.</summary>
		public void QuitarCostero(Candidato s)
		{
			var h = Lado(s.Tipo);
			for (var j = 0; j < h; j++)
				for (var i2 = 0; i2 < h; i2++)
				{
					var i = Indice(s.X + i2, s.Y + j);
					var (x, y) = (i % mundo.Ancho, i / mundo.Ancho);
					if (!Logica.Construccion.Colocacion.EsCosta(mundo.Celda(x, y) & 0xff))
						mundo.PonerCelda(x, y, mundo.Celda(x, y) | 0x800);
				}

			var (x0, y0, x1, y1) = Margen(s.Tipo);
			for (var cy = s.Y + y0; cy <= s.Y + y1; cy++)
				for (var cx = s.X + x0; cx <= s.X + x1; cx++)
				{
					var i = Indice(cx, cy);
					mundo.Zonas.Y(i % mundo.Ancho, i / mundo.Ancho, 0xfbff);
				}
		}

		/// <summary>La vslot 0x2d8 del astillero y la refinería (FUN_0043a0f6): suma el coste de las celdas aptas del margen y marca su zona con 0x400;
		/// devuelve la huella construible donde no es costa y descuenta la capa DAT_004ca1d0. Devuelve el total (i16).</summary>
		public int PuntuarCostero(Candidato s)
		{
			var h = Lado(s.Tipo);
			var total = 0;
			var (x0, y0, x1, y1) = Margen(s.Tipo);
			for (var cy = s.Y + y0; cy <= s.Y + y1; cy++)
				for (var cx = s.X + x0; cx <= s.X + x1; cx++)
				{
					var i = Indice(cx, cy);
					if (Apta(s.Tipo, i, s.Dueno)) total += (sbyte)coste[i];
					mundo.Zonas.Poner(i % mundo.Ancho, i / mundo.Ancho, 0x400);
				}

			for (var j = 0; j < h; j++)
				for (var i2 = 0; i2 < h; i2++)
				{
					var i = Indice(s.X + i2, s.Y + j);
					var (x, y) = (i % mundo.Ancho, i / mundo.Ancho);
					if (!Logica.Construccion.Colocacion.EsCosta(mundo.Celda(x, y) & 0xff))
						mundo.PonerCelda(x, y, mundo.Celda(x, y) & 0xf7ff);
					total -= Coste2[i];
				}

			return total & 0xffff;
		}

		/// <summary>FUN_00439f99 (la 0x2d8 de la fundición): la puntuación menos la distancia² entre su entrada y la de la mina enlazada (enlace 8).</summary>
		public int PuntuarFundicion(Candidato s, Edificio enlace8)
		{
			var total = (short)Puntuar(s);
			if (enlace8 != null)
				total = (short)(total - (short)mundo.DistanciaCuadrada(enlace8.Entrada(mundo), Entrada(s)));
			return total & 0xffff;
		}

		/// <summary>FUN_00439e91 (la 0x2d8 del radar): la distancia² entre su centro y el punto DAT_004ca26c[dueño] más la puntuación.</summary>
		public int PuntuarRadar(Candidato s, int punto)
		{
			var d = (short)mundo.DistanciaCuadrada(Centro(s), punto);
			return ((short)Puntuar(s) + d) & 0xffff;
		}

		/// <summary>FUN_00437ac4: recorre los edificios (tipos 0–10) de otro dueño; los que están a menos del umbral del arma de la rotonda suman su huella²
		/// y uno a menos de 0x12 (0x23 para la V1 Ramp, encargo 0x2b) devuelve esa huella² negada.</summary>
		public int CercaniaEnemiga(Candidato s)
		{
			var c = Centro(s);
			var umbral = s.Encargo == 0x2b ? Infra.DatosInfra.UmbralRotondaV1[0] : Infra.DatosInfra.UmbralRotonda[0];
			var corto = s.Encargo == 0x2b ? 0x23 : 0x12;
			short suma = 0;
			foreach (var e in Escanear())
			{
				if (e.Dueno == s.Dueno || e.Tipo > 10) continue;
				var ec = e.Centro(mundo);
				var d = Dist(c & 0xff, c >> 8, ec & 0xff, ec >> 8);
				if (d >= umbral) continue;
				var cuadro = (short)(e.Huella * e.Huella);
				if (d < corto) return (short)-cuadro & 0xffff;
				suma = (short)(suma + cuadro);
			}

			return suma & 0xffff;
		}

		/// <summary>FUN_00439bdb (la 0x2d8 de la rotonda): la puntuación más <see cref="CercaniaEnemiga"/>.</summary>
		public int PuntuarRotonda(Candidato s) => ((short)Puntuar(s) + (short)CercaniaEnemiga(s)) & 0xffff;

		/// <summary>DAT_004ca26c: el punto de cada campamento (celda x | y &lt;&lt; 8) que miden la casa, el radar y el búnker.</summary>
		public int[] PuntosCampamento { get; set; } = new int[8];

		static Candidato De(Edificio e) => new(e.Tipo, e.X, e.Y, e.Dueno, e.Encargo);

		/// <summary>La vslot 0x2d8 del edificio según su clase: casa FUN_00439ecf, fundición 00439f99, astillero y refinería 0043a0f6, búnker 00439bf6,
		/// radar 00439e91, rotonda 00439bdb y todas las demás 0043a31c.</summary>
		public int Colocar(Edificio e)
		{
			var c = De(e);
			var punto = PuntosCampamento[e.Dueno & 7];
			return e.Tipo switch
			{
				0 => PuntuarCasa(c, punto),
				2 => PuntuarFundicion(c, e.Trabajos.Enlace<Edificio>(8)),
				3 or 5 => PuntuarCostero(c),
				6 => PuntuarBunker(c, e.Trabajos.Enlace<Edificio>(4), e.Trabajos.TryLeer(0x22, out var v) ? v : -1, punto),
				7 => PuntuarRadar(c, punto),
				8 => PuntuarRotonda(c),
				_ => Puntuar(c),
			};
		}

		/// <summary>La vslot 0x2d4 del edificio según su clase: astillero y refinería FUN_00439fec, las demás 0043a23b.</summary>
		public void Retirar(Edificio e)
		{
			if (e.Tipo is 3 or 5)
				QuitarCostero(De(e));
			else
				Quitar(De(e));
		}

		/// <summary>DAT_004c83d4 + dueño · 0x20: la entrada de la base del campamento que fijó el último sitio válido del HQ (−1 si no hay).</summary>
		public int[] EntradaBase { get; } = { -1, -1, -1, -1, -1, -1, -1, -1 };

		/// <summary>La vslot 0x2d0 del edificio en (x, y) según su clase: casa, astillero, refinería y tipos 11–14 FUN_00437d4a (vía FUN_00437d0d); tipo 9
		/// FUN_00437a82; los demás con las listas (FUN_00437797, 00437554, 0043764a, 00437c54, 004375d8, 00437bd0, 00437932). La esquina del edificio la fija su 0x2c4.</summary>
		public bool Sitio2d0(Edificio e, int x, int y)
		{
			// el exe mide las cercanías (FUN_00435a15, FUN_00435aa0) con la esquina que dejó la 0x2c4 en +0x34/+0x35, ya envuelta, no con la x de la búsqueda (que puede
			// ser negativa: &0xff la vuelve 252 en la distancia FUN_0043121b)
			var (wx, wy) = mundo.Envolver(x, y);
			var c = new Candidato(e.Tipo, wx, wy, e.Dueno, e.Encargo);
			bool Cabe(int cx, int cy)   // la 0x2c4 fija la esquina del edificio (+0x34) antes de medir si cabe
			{
				(cx, cy) = mundo.Envolver(cx, cy);   // el exe mide en un mundo de cualquier tamaño: la esquina que fija 0x2c4 queda dentro del mapa (medido en el exe sobre 128×128: FUN_0043a31c solo ve x, y < 128); con &0xff solo valía en 256
				e.X = cx;
				e.Y = cy;
				if (e.Tipo is 3 or 5)   // FUN_0040ca08 guarda la variante (FUN_0040c87f) en +0x4c aunque no quepa
				{
					var (vx, vy) = mundo.Envolver(cx, cy);
					e.Variante = (byte)Partida.VarianteEn(mundo, vx, vy, Datos.Edificios.Huella[e.Tipo]);
				}

				return Partida.CabeEn(mundo, e.Tipo, cx, cy);
			}

			switch (e.Tipo)
			{
				case 9: return Sitio9(x, y, e.Dueno, Lado(9), Cabe);
				case 1: case 2: case 4: case 6: case 7: case 8: case 10:
				{
					var ok = SitioConListas(c, Cabe, out var entrada, e);
					if (ok && e.Tipo == 10)
						EntradaBase[e.Dueno & 7] = entrada;
					return ok;
				}

				default: return Sitio(e.Tipo, x, y, e.Dueno, Lado(e.Tipo), Cabe);
			}
		}

		/// <summary>Los tiles del conjunto DAT_004c9900 (los extremos de las rampas).</summary>
		static readonly int[] TilesRampa = { 0x4a, 0x4d, 0x50, 0x53 };

		/// <summary>FUN_00439bf6 (la 0x2d8 del búnker): la distancia² negada al punto del edificio enlazado (rol 4, su vslot 0xc4) y, según el caso, el
		/// coste de la huella: con enlace costero (astillero, refinería) menos la capa DAT_004ca1d0; con otro, coste − coste2; sin enlace pero con
		/// la variable 0x22 (celda de la rampa, bytes cambiados) menos la distancia² a ella y, si su tile es de rampa, menos el coste, si no menos la
		/// distancia² al punto del campamento; sin enlace ni variable, <see cref="Puntuar"/>. Devuelve el total (16 bits); la huella queda construible y su
		/// zona +0x100. <paramref name="variable22"/> = −1 si falta.</summary>
		public int PuntuarBunker(Candidato s, Edificio enlace4, int variable22, int punto)
		{
			var h = Lado(s.Tipo);
			var pos = s.X & 0xff | (s.Y & 0xff) << 8;
			var total = 0;
			var modo = 0;   // 0 costero · 1 otro enlace · 2 variable en rampa · 3 variable fuera de la rampa
			if (enlace4 != null)
			{
				total = -mundo.DistanciaCuadrada(enlace4.PuntoSalida(mundo), pos);
				modo = enlace4.Tipo is 3 or 5 ? 0 : 1;
			}
			else if (variable22 < 0)
				return Puntuar(s);
			else
			{
				var celda = (variable22 & 0xff) << 8 | (variable22 >> 8) & 0xff;
				total = -mundo.DistanciaCuadrada(celda, pos);
				var tile = mundo.CeldaCruda(celda & 0xff, celda >> 8) & 0xff;
				if (Array.IndexOf(TilesRampa, tile) >= 0)
					modo = 2;
				else
				{
					modo = 3;
					total -= mundo.DistanciaCuadrada(pos, punto);
				}
			}

			for (var j = 0; j < h; j++)
				for (var i2 = 0; i2 < h; i2++)
				{
					var i = Indice(s.X + i2, s.Y + j);
					var (x, y) = (i % mundo.Ancho, i / mundo.Ancho);
					total += modo switch { 0 => -Coste2[i], 1 => (sbyte)coste[i] - Coste2[i], 2 => -(sbyte)coste[i], _ => 0 };
					mundo.PonerCelda(x, y, mundo.Celda(x, y) & 0xf7ff);
					mundo.Zonas.Sumar(x, y, 0x100);
				}

			return total & 0xffff;
		}

		/// <summary>La vslot 0x2dc (FUN_0043439d): la distancia² de su centro a <paramref name="pos"/> (celdas x | y &lt;&lt; 8) más la capa DAT_004ca1d0
		/// bajo la huella. Devuelve los 16 bits bajos.</summary>
		public int Heuristica(Candidato s, int pos)
		{
			var h = Lado(s.Tipo);
			var total = mundo.DistanciaCuadrada(Centro(s), pos);
			for (var j = 0; j < h; j++)
				for (var i = 0; i < h; i++)
					total += Coste2[Indice(s.X + i, s.Y + j)];
			return total & 0xffff;
		}

		static int Letra(Edificio e) => Infra.DatosInfra.RegistroEdificio[e.Tipo * 0x40];

		Candidato Como(Edificio e) => new(e.Tipo, e.X, e.Y, e.Dueno, e.Encargo);

		/// <summary>FUN_0043441a: reordena los edificios de la lista siguiendo la plantilla de base (una letra por edificio, terminada en 0): el de la
		/// primera letra va primero; por cada letra siguiente va el de esa letra con menor <see cref="Heuristica"/> (16 bits con signo) respecto de la
		/// posición del anterior. Los elegidos quedan al frente, en ese orden.</summary>
		public void OrdenarPorPlantilla(ListaCursor<Edificio> lista, byte[] plantilla)
		{
			var res = new ListaCursor<Edificio>();
			lista.Primero();
			var letra = plantilla[0];
			var p = lista.Siguiente(e => Letra(e) == letra);
			var pos = 0;
			if (p != null)
			{
				pos = p.Centro(mundo);
				if (lista.Contiene(p))
					lista.Quitar();
				res.AgregarTras(p);
			}

			for (var k = 1; k < plantilla.Length && plantilla[k] != 0; k++)
			{
				Edificio mejor = null;
				var mejorPuntos = 0x7fff;
				lista.Primero();
				var c = plantilla[k];
				for (var q = lista.Siguiente(e => Letra(e) == c); q != null; q = lista.Siguiente(e => Letra(e) == c))
				{
					var puntos = Heuristica(Como(q), pos);
					if ((short)puntos < (short)mejorPuntos)
					{
						mejor = q;
						mejorPuntos = puntos;
					}
				}

				if (mejor != null)
				{
					pos = mejor.Centro(mundo);
					res.AgregarTras(mejor);
					if (lista.Contiene(mejor))
						lista.Quitar();
				}
			}

			lista.Primero();
			res.Primero();
			while (res.Count != 0)
			{
				lista.AgregarAntes(res.Elementos[res.Cursor]);
				if (lista.Cursor != lista.Count)
					lista.Cursor++;
				res.Quitar();
			}
		}

		int DistanciaCentros(int a, int b) => Dist(a & 0xff, a >> 8, b & 0xff, b >> 8);

		/// <summary>FUN_00434230: reordena la lista por vecindad: cada edificio, en el orden en que sale de la lista, entra en la lista nueva junto al más
		/// cercano de los ya puestos (distancia entre centros), antes de él si su vecino siguiente queda más lejos que el anterior, y al final la lista nueva
		/// vuelve a la original (FUN_00434884).</summary>
		public void OrdenarPorVecino(ListaCursor<Edificio> lista)
		{
			var res = new ListaCursor<Edificio>();
			lista.Primero();
			while (lista.Count != 0)
			{
				var p = lista.Elementos[lista.Cursor];
				var pos = p.Centro(mundo);
				lista.Quitar();
				var mejor = res.Count;
				var mejorD = 0x7fff;
				for (var i = 0; i < res.Count; i++)
				{
					var d = DistanciaCentros(pos, res.Elementos[i].Centro(mundo));
					if ((short)d < (short)mejorD)
					{
						mejor = i;
						mejorD = d;
					}
				}

				res.Cursor = mejor;
				if (mejor == 0 || mejor >= res.Count - 1)
					res.AgregarTras(p);
				else if (DistanciaCentros(pos, res.Elementos[mejor + 1].Centro(mundo)) <= DistanciaCentros(pos, res.Elementos[mejor - 1].Centro(mundo)))
					res.AgregarTras(p);
				else
					res.AgregarAntes(p);
			}

			lista.TrasladarDe(res);
		}

		/// <summary>FUN_00437df8: relleno por anillos desde (x, y) por las celdas del conjunto del bulldozer (0x4c8c40; el tope de cada anillo es la cuenta
		/// ya encolada): false si alguna celda expandida en los <paramref name="max"/> primeros anillos tiene el bit 0x800 de la zona.</summary>
		public bool RadioLibre(int x, int y, int max)
		{
			var r = new RellenoExe(mundo.Ancho, mundo.Alto) { Predicado = (cx, cy) => mundo.PasableTile(0, mundo.CeldaCruda(cx, cy) & 0xff) };
			r.Agregar(x, y);
			var tope = r.Cuenta;
			r.Anillo++;
			r.Tope = tope;
			max &= 0xff;
			while (r.Anillo <= max)
			{
				while (r.Siguiente(out var px, out var py))
					if ((mundo.Zonas.Cruda(px, py) & 0x800) != 0)
						return false;
				tope = r.Cuenta;
				r.Anillo++;
				r.Tope = tope;
			}

			return true;
		}

		/// <summary>FUN_004335b8: de los edificios de la lista cuya entrada (0xb4) NO está en la zona de <paramref name="destino"/> (celda x | y &lt;&lt; 8), la
		/// más cercana (distancia entre celdas, estrictamente menor); devuelve false si no hay ninguna.</summary>
		public bool EntradaMasCercanaOtraZona(IReadOnlyList<Edificio> lista, int destino, out int entrada)
		{
			entrada = 0;
			var mejor = 0x7fff;
			foreach (var e in lista)
			{
				var pos = e.Entrada(mundo);
				if (mundo.Zonas.Misma(pos & 0xff, pos >> 8, destino & 0xff, destino >> 8))
					continue;
				var d = DistanciaCentros(pos, destino);
				if ((ushort)d < (ushort)mejor)
				{
					entrada = pos;
					mejor = d;
				}
			}

			return mejor < 0x7fff;
		}

		/// <summary>FUN_0043363e: ¿alguno de los edificios de la lista llega a <paramref name="destino"/>? Si la celda es de agua (banda &lt; 4) con la
		/// locomoción 0x19 desde su punto de agua (0xb8); si no, con la 0 desde su entrada (0xb4); misma zona y costo &lt; 0xff (FUN_0045c3f7).</summary>
		public bool AlgunoLlega(IReadOnlyList<Edificio> lista, int destino)
		{
			var agua = Logica.Terreno.TerrenoMutable.Banda(mundo.Celda(destino & 0xff, destino >> 8) & 0xff) < 4;
			var tipo = agua ? 0x19 : 0;
			foreach (var e in lista)
			{
				var pos = agua ? e.PuntoAgua(mundo) : e.Entrada(mundo);
				if (mundo.CostoRuta(tipo, pos, destino, 0xff, out _))
					return true;
			}

			return false;
		}

		/// <summary>FUN_00467005: la celda de agua frente a un muelle (envuelta); si no es muelle, la misma.</summary>
		internal int FrenteDeMuelle(int celda)
		{
			int x = celda & 0xff, y = celda >> 8;
			var (fx, fy) = Logica.Terreno.Muelle.Frente(mundo.Celda(x, y) & 0x1ff, x, y);
			(fx, fy) = mundo.Envolver(fx, fy);
			return fx | fy << 8;
		}

		/// <summary>FUN_004336d8: el par (muelle de <paramref name="internos"/>, muelle de <paramref name="externos"/>) de menor costo total: por tierra
		/// desde cada externo hasta <paramref name="p2"/>, desde <paramref name="p1"/> hasta cada interno, y por mar (locomoción 0x19) entre sus frentes
		/// de muelle; devuelve false si ninguno llega. <paramref name="salidaInterno"/> y <paramref name="salidaExterno"/> son los elegidos.</summary>
		public bool MejorParDeMuelles(int p1, int p2, IReadOnlyList<int> internos, IReadOnlyList<int> externos, out int salidaInterno, out int salidaExterno)
		{
			salidaInterno = salidaExterno = 0;
			var mejor = 0x7fff;
			foreach (var a in externos)
			{
				if (!mundo.CostoRuta(0, a, p2, 0xff, out var ca))
					continue;
				foreach (var b in internos)
				{
					if (!mundo.CostoRuta(0, p1, b, 0xff, out var cb))
						continue;
					if (!mundo.CostoRuta(0x19, FrenteDeMuelle(b), FrenteDeMuelle(a), 0xff, out var cc))
						continue;
					if ((short)cc + (short)cb + (short)ca < (short)mejor)
					{
						mejor = (short)cc + (short)cb + (short)ca;
						salidaInterno = b;
						salidaExterno = a;
					}
				}
			}

			return (short)mejor < 0x7fff;
		}

		/// <summary>FUN_00435dbe: con <paramref name="limpiar"/> vacía la lista; agrega antes del cursor (FUN_0045c8a3) cada edificio de la lista global del tipo
		/// (−1 = cualquiera) y del dueño actual (+0x1c; −1 = cualquiera); deja el cursor en el primero y devuelve cuántos hay.</summary>
		public int RecolectarPorTipoYDueno(ListaCursor<Edificio> lista, int tipo, int dueno, bool limpiar)
		{
			if (limpiar)
				Vaciar(lista);
			foreach (var e in Escanear())
				if ((tipo == -1 || e.Tipo == tipo) && (dueno == -1 || e.Dueno == dueno))
					lista.AgregarAntes(e);
			lista.Primero();
			return lista.Count;
		}

		/// <summary>FUN_00435e52: vacía la lista y agrega tras el cursor (FUN_004438e5) los edificios activos (vslot 0x64: tipos 0–10) del dueño actual.</summary>
		public int RecolectarActivos(ListaCursor<Edificio> lista, int dueno)
		{
			Vaciar(lista);
			foreach (var e in Escanear())
				if (e.Dueno == dueno && e.Tipo <= 10)
					lista.AgregarTras(e);
			lista.Primero();
			return lista.Count;
		}

		static void Vaciar(ListaCursor<Edificio> lista)
		{
			lista.Primero();
			while (lista.Count != 0)
				lista.Quitar();
		}
	}
}
