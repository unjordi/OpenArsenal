using System;
using System.Collections.Generic;
using System.Linq;

namespace OpenArsenal.Logica.Diplomacia
{
	// Lo que la diplomacia de la CPU consulta y hace sobre el mundo; jugadores = índices del exe.
	public interface IMundoDiplomatico
	{
		IReadOnlyList<int> Campamentos { get; }
		byte Rel(int a, int b);
		bool Vivo(int j);
		int Poder(int j);
		int Agravios(int a, int b);
		int Contar(int tipo, int de, int a, int id, int edad);
		int Dado(int de, int a);
		int Nacion(int j);
		int Altruismo(int j);    // registro +0x3e: 0 ALTRUIST · 1 FAIR · 2 SELFISH
		int Lealtad(int j);      // +0x3c: 0 DISLOYAL · 1 NEUTRAL · 2 LOYAL
		int Cautela(int j);      // +0x3d: 0 BOLD · 1 WISE · 2 CAUTIOUS
		int Ideologia(int j);    // +0x4a: 0–10, 5 = centro
		bool Contacto(int a, int b);
		int Siguiente(int cpu);  // próximo campamento en la ronda de la CPU, −1 = ninguno
		int? Recurso(int j, int id);  // stock de 0x21d oro/finanzas, 0x21e combustible, 0x21f hierro/metal; null sin recursos
		bool Espera(int tipo, int de, int a, int param, int id, int minutos, out int veces);
		// retardo = recuentos en la cola antes de entregarse (FUN_0041609d, +0xe)
		void Enviar(byte tipo, int de, int a, int param, int id, int retardo = 0);
		void Respetar(int a, int b, bool si);
		void Demoler(int quien, int de);
		void Borrar(int tipo, int de, int a, int param, int id);
	}

	// OPINIÓN DE LA CPU (FUN_00413cef, docs/diseno-juego.md §Diplomacia de la CPU): pro − contra → <−29 0 · <−19 1 · <−9 2 · <10 3 ·
	// <20 4 · <30 5 · ≥30 6. Acepta pactos con ≥ 4. + la diplomacia periódica (FUN_00414f6e) y las respuestas (FUN_00415bbd).
	public static class Opinion
	{
		// FUN_004133f9: afinidad de nación (misma = 5)
		static readonly int[,] Afin = { { 5, 2, 4, 3, 3 }, { 2, 5, 2, 4, 2 }, { 4, 2, 5, 2, 2 }, { 3, 4, 2, 5, 3 }, { 3, 2, 2, 3, 5 } };

		public static int Afinidad(IMundoDiplomatico w, int a, int b)
		{
			int x = w.Nacion(a), y = w.Nacion(b);
			return x == y ? 5 : x >= 0 && x < 5 && y >= 0 && y < 5 ? Afin[x, y] : 3;
		}

		// FUN_00413479: cercanía de ideología
		public static int Ideologia(IMundoDiplomatico w, int a, int b)
		{
			int m = w.Ideologia(a), t = w.Ideologia(b);
			if (m == 5 || t == 5)
				return 3;
			var r = t switch { 0 => 0, 1 => 1, 2 => 1, 3 => 2, 4 => 2, 6 => 4, 7 => 4, 8 => 5, 9 => 5, _ => 6 };
			return m > 5 ? r : 6 - r;
		}

		// FUN_00413055: a·100/b (cada uno ≥ 100) → 0 <33 · 1 <66 · 2 <150 · 3 <300 · 4
		public static int Relativo(int a, int b)
		{
			a = Math.Max(a, 100);
			b = Math.Max(b, 100);
			var r = a * 100 / b;
			return r < 33 ? 0 : r < 66 ? 1 : r < 150 ? 2 : r < 300 ? 3 : 4;
		}

		static bool Guerra(IMundoDiplomatico w, int a, int b) => (w.Rel(a, b) & Matriz.Guerra) != 0;
		static bool Aliado(IMundoDiplomatico w, int a, int b) => (w.Rel(a, b) & Matriz.Aliado) != 0;

		static bool Existe(IMundoDiplomatico w, int a, int b, Func<int, bool> cond) =>
			w.Campamentos.Any(c => c != a && c != b && w.Vivo(c) && cond(c));

		// FUN_00411b82 / FUN_00411b4c
		static int PoderAliados(IMundoDiplomatico w, int a) => w.Campamentos.Where(c => Aliado(w, a, c)).Sum(w.Poder);
		static int PoderGuerra(IMundoDiplomatico w, int a) => w.Campamentos.Where(c => Guerra(w, a, c)).Sum(w.Poder);

		// FUN_004130cc / FUN_0041309f: el más fuerte / débil que no soy yo (−1 = nadie)
		static int Extremo(IMundoDiplomatico w, int a, bool fuerte)
		{
			var r = -1;
			var v = fuerte ? 0 : int.MaxValue - 1;
			foreach (var c in w.Campamentos)
			{
				var p = w.Poder(c);
				if (c != a && (fuerte ? v < p : p < v))
				{
					r = c;
					v = p;
				}
			}

			return r;
		}

		// FUN_00413006: b agredió a alguien
		public static bool Agresor(IMundoDiplomatico w, int b) => w.Campamentos.Any(c => (w.Rel(b, c) & Matriz.Agredido) != 0);   // los 8, también b

		// FUN_0041323d: ¿hay EXCUSA para que a agreda a b? — b ya agredió a alguien (FUN_00413006) o a tiene agravios contra b (FUN_00411ad9)
		public static bool Excusa(IMundoDiplomatico w, int a, int b) => Agresor(w, b) || w.Agravios(a, b) != 0;

		// FUN_0041302a: b fue atacado por un c que lo agredió
		public static bool Victima(IMundoDiplomatico w, int b) =>
			w.Campamentos.Any(c => (w.Rel(b, c) & Matriz.Atacado) != 0 && (w.Rel(c, b) & Matriz.Agredido) != 0);   // los 8, también b

		// FUN_00412f45: b atacó a un aliado de a
		public static bool AtacoAliado(IMundoDiplomatico w, int a, int b) => Existe(w, a, b, c => Aliado(w, a, c) && (w.Rel(c, b) & Matriz.Atacado) != 0);

		// FUN_00413266: ¿hay motivo? b agresor o agravio mío contra b; o soy SELFISH o DISLOYAL
		public static bool Motivo(IMundoDiplomatico w, int a, int b) =>
			Agresor(w, b) || w.Agravios(a, b) != 0 || w.Altruismo(a) == 2 || w.Lealtad(a) == 0;

		// FUN_004131dc: balance de a frente a b = Relativo(poder de sus aliados, poder de con quien está en guerra); sin guerra con b, b cuenta
		// del lado enemigo y, si es su aliado, deja de contar del suyo
		public static int Balance(IMundoDiplomatico w, int a, int b)
		{
			int mio = PoderAliados(w, a), suyo = PoderGuerra(w, a);
			if (!Guerra(w, a, b))
			{
				suyo += w.Poder(b);
				if (Aliado(w, a, b))
					mio -= w.Poder(b);
			}

			return Relativo(mio, suyo);
		}

		// FUN_0041329d: poder propio ≥ 200 y balance (FUN_004131dc) suficiente según la cautela
		public static bool Fuerte(IMundoDiplomatico w, int a, int b)
		{
			if (w.Poder(a) < 200)
				return false;
			var r = Balance(w, a, b);
			var c = w.Cautela(a);
			return c == 0 ? r != 0 : c == 2 ? r >= 3 : r >= 2;
		}

		/// <summary>Los textos de las razones que FUN_00413cef agrega a su búfer a favor (param_3) y en contra (param_4): «, texto» (formato
		/// 0x4b90e0 «%s, %s») o las variantes de abajo. Con <see cref="Variante"/> (param_5) muchos textos son el id + 1.</summary>
		public sealed class Razones
		{
			public Func<int, string> T;
			public string Pro = "", Contra = "";
			public bool Variante;
			internal int V(int id) => Variante ? id + 1 : id;
		}

		public static int De(IMundoDiplomatico w, int a, int b) => De(w, a, b, null);

		/// <summary>FUN_00413cef con los textos de sus razones en <paramref name="r"/> (null = solo la opinión).</summary>
		public static int De(IMundoDiplomatico w, int a, int b, Razones r)
		{
			int L = w.Lealtad(a), C = w.Cautela(a), A = w.Altruismo(a);
			int pro = 0, contra = 0;
			void Pro(int id) { if (r != null) r.Pro += ", " + r.T(id); }
			void Contra(int id) { if (r != null) r.Contra += ", " + r.T(id); }
			var nac = w.Nacion(b);

			// afinidad de nación (FUN_004133f9): 0–2 en contra con el texto 0x1e5 + nación; 4 a favor con 0x1ea + nación; 5 y 6 con 0x1d9
			switch (Afinidad(w, a, b))
			{
				case 0: contra = 30; Contra(0x1e5 + nac); break;
				case 1: contra = 20; Contra(0x1e5 + nac); break;
				case 2: contra = 10; Contra(0x1e5 + nac); break;
				case 4: pro = 10; Pro(0x1ea + nac); break;
				case 5: pro = 20; Pro(r?.V(0x1d9) ?? 0); break;
				case 6: pro = 30; Pro(r?.V(0x1d9) ?? 0); break;
			}

			// ideología (FUN_00413479): «, texto ideología» (0x4b9140 «%s, %s %s») con el texto 0x152 + ideología de b
			var ide = Ideologia(w, a, b);
			int idTexto = ide switch { 0 => 0x1aa, 1 => 0x1a9, 2 => 0x1a8, 4 => 0x1a7, 5 => 0x1a6, 6 => 0x1a5, _ => 0 };
			if (ide <= 2) contra += 30 - 10 * ide;
			else if (ide >= 4) pro += 10 * (ide - 3);
			if (idTexto != 0 && r != null)
			{
				var t = ", " + r.T(idTexto) + " " + r.T(0x152 + w.Ideologia(b));
				if (ide <= 2) r.Contra += t; else r.Pro += t;
			}

			var rel = w.Rel(a, b);
			if ((rel & Matriz.Aliado) == 0)
			{
				if ((rel & Matriz.Traicionado) != 0)
				{
					pro = 0;
					contra += 20;
					Contra(r?.V(0x1d1) ?? 0);
				}

				if ((rel & Matriz.Engano) != 0)
				{
					contra += 10;
					Contra(r?.V(0x1ef) ?? 0);
				}

				var guerras = w.Contar(1, b, a, 0x17d, 0);  // guerras que me declaró
				if (guerras != 0)
				{
					contra += 10 * guerras;
					Contra(r?.V(0x1e3) ?? 0);
				}

				var rechazos = w.Contar(0, b, a, 0x17e, 0);  // mis ofertas de paz que rechazó
				if (rechazos != 0)
				{
					contra += 10 * rechazos;
					if (r != null) r.Contra = Asesor.Plantilla(r.T, r.Contra, r.V(0x2a4), rechazos);   // FUN_00413c16
				}
			}

			if (Existe(w, a, b, c => Guerra(w, a, c) && Aliado(w, b, c)))  // FUN_00412e43: aliado de mi enemigo
			{
				contra += L == 2 ? 20 : 10;
				Contra(r?.V(0x1c9) ?? 0);
			}

			if (Existe(w, a, b, c => Guerra(w, a, c) && Guerra(w, b, c)))  // FUN_00412eef: enemigo común
			{
				pro += 10;
				Pro(r?.V(0x1cb) ?? 0);
			}

			var pw = Relativo(w.Poder(a), w.Poder(b));
			if (L == 0)
			{
				// DISLOYAL: poder frío; en contra con 0x201 (3) o 0x203 (4); el más fuerte suma a favor con 0x217
				var enContra = 0;
				if (pw == 0) { pro += 20; contra = 0; }
				else if (pw == 1) { pro += 10; contra = 0; }
				else if (pw == 3) { contra += 10; pro = 0; enContra = 0x201; }
				else if (pw == 4) { contra += 20; pro = 0; enContra = 0x203; }
				if (b == Extremo(w, a, true))
				{
					pro += 10;
					Pro(r?.V(0x217) ?? 0);
				}

				if (enContra != 0)
					Contra(r?.V(enContra) ?? 0);
			}
			else if (Existe(w, a, b, c => Aliado(w, a, c) && (w.Rel(c, b) & Matriz.Atacado) != 0))  // FUN_00412f45: atacó a un aliado mío
			{
				contra += L == 2 ? 20 : 10;
				Contra(r?.V(0x1cd) ?? 0);
			}
			else if (Existe(w, a, b, c => Aliado(w, a, c) && Aliado(w, b, c)))  // FUN_00412e99: aliado común
			{
				pro += 10;
				Pro(r?.V(0x1c7) ?? 0);
			}

			var apuro = Relativo(PoderAliados(w, a), PoderGuerra(w, a));
			if (apuro == 0)
			{
				pro += 20;
				Pro(0x208);
			}
			else if (apuro == 1 && C != 0)
			{
				pro += 10;
				Pro(0x206);
			}

			if (L != 0)
			{
				var si = w.Contar(1, b, a, 0x181, 0) + w.Contar(1, b, a, 0x17f, 0);
				if (si > 1)
				{
					if (r != null) r.Pro = Asesor.Plantilla(r.T, r.Pro, r.V(0x2a0), si);
					pro += si * (L == 2 ? 10 : 5);
				}

				var no = w.Contar(0, b, a, 0x181, 0) + w.Contar(0, b, a, 0x17f, 0);
				if (no != 0)
				{
					if (r != null) r.Contra = Asesor.Plantilla(r.T, r.Contra, r.V(0x2a2), no);
					contra += no * (L == 2 ? 10 : 5);
				}
			}

			var g = w.Agravios(a, b);
			if (g != 0)
			{
				if (r != null) r.Contra += $", {g} {r.T(r.V(0x1d7))}";   // 0x4b9118 «%s, %i %s»
				contra += A == 2 ? g * 10 : A == 0 ? g * 5 / 2 : g * 5;
			}

			var pedidos = w.Contar(3, a, b, 0, 2);
			if (pedidos > 2)
			{
				var media = w.Dado(b, a) / pedidos;
				if (media < 2000) { contra += 10; Contra(r?.V(0x28b) ?? 0); }
				else if (media < 10000) { contra += 5; Contra(r?.V(0x28d) ?? 0); }
				else if (media >= 50000) { pro += 10; Pro(r?.V(0x291) ?? 0); }
				else if (media >= 20000) { pro += 5; Pro(r?.V(0x28f) ?? 0); }
			}

			var quejas = w.Contar(6, a, b, 0, 5);  // quejas de territorio
			if (quejas != 0)
			{
				if (r != null) r.Contra += $", {r.T(r.V(0x23e))} {quejas} {r.T(0x183)}";   // 0x4b9130 «%s, %s %i %s»
				contra += 5 * quejas;
			}

			if (A == 2)
			{
				if (C == 2 && b == Extremo(w, a, false)) { contra += 10; Contra(r?.V(0x1f5) ?? 0); }
				else if (C == 0 && b == Extremo(w, a, true)) { contra += 10; Contra(r?.V(0x1f7) ?? 0); }
				switch (pw)
				{
					case 2: contra += 10; Contra(r?.V(0x249) ?? 0); break;
					case 3: contra += 20; Contra(r?.V(0x1fd) ?? 0); break;
					case 4: contra += 30; Contra(r?.V(0x1ff) ?? 0); break;
				}
			}
			else if (A == 0)
			{
				if (Agresor(w, b)) { contra += 20; Contra(r?.V(0x1fb) ?? 0); }
				else if ((rel & Matriz.Guerra) == 0 && Victima(w, b)) { pro += 20; Pro(r?.V(0x1f9) ?? 0); }
			}

			if (C == 2)
			{
				if (pw == 0) { pro += 20; Pro(0x217); }
				else if (pw == 1) { pro += 10; Pro(0x218); }
			}

			var v = pro - contra;
			return v < -29 ? 0 : v < -19 ? 1 : v < -9 ? 2 : v < 10 ? 3 : v < 20 ? 4 : v < 30 ? 5 : 6;
		}
	}
}
