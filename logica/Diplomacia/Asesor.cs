using System;
using System.Collections.Generic;
using System.Linq;

namespace OpenArsenal.Logica.Diplomacia
{
	// Lo que el ASESOR lee del registro del campamento (0x4c84b8 + j·0x54) además de IMundoDiplomatico.
	public interface IFichas
	{
		string Nombre(int j);   // +0x15
		int Rango(int j);       // +0x49: rango del jefe (0 = sin título)
		int Color(int j);       // +0x02: 0 BLUE … 7 GREY
		int Puesto(int j);      // DAT_004c875c + j·0x68: 1.º … 8.º por poder
		int Nivel(int j);       // DAT_004c8758 + j·0x68: nivel de dificultad (3 = normal)
		bool Activo(int j);     // FUN_00410f9e: presente y no derrotado
	}

	// ALLIANCE ADVISOR (título 598; lo abre el clic en un mensaje, FUN_00412488): texto que evalúa al campamento p2 desde el punto de vista
	// de p1. Todo por sprintf en el exe (leído del DESENSAMBLADO: Ghidra omite los argumentos variables). T(id) = texto id del idioma.
	public static class Asesor
	{
		// FUN_004132e9: agrega un elemento de lista — quedan > 1 → "buf X," · queda 1 → "buf X and" · último → "buf X."
		public static string Lista(Func<int, string> T, string buf, int quedan, string x) =>
			(ushort)quedan > 1 ? $"{buf} {x}," : quedan == 1 ? $"{buf} {x} {T(414)}" : $"{buf} {x}.";

		// PLANTILLA (FUN_00413c16, razones de la CPU en FUN_00413cef): si n > 0 agrega ", " + el texto id; lo que va entre { } solo sale si
		// n > 1 y, dentro, cada % se vuelve n ("You rejected {% times }my peace offer"); fuera de las llaves el % queda literal.
		public static string Plantilla(Func<int, string> T, string buf, int id, int n)
		{
			if (n <= 0)
				return buf;
			var sb = new System.Text.StringBuilder(buf).Append(", ");
			System.Text.StringBuilder bloque = null, ultimo = new System.Text.StringBuilder();
			foreach (var ch in T(id))
			{
				if (ch == '{')
					bloque = ultimo = new System.Text.StringBuilder();
				else if (ch == '}')
				{
					if (n > 1)
						sb.Append(ultimo);   // también con '}' fuera de las llaves: el exe repite el último bloque
					bloque = null;
				}
				else if (ch == '%' && bloque != null)
					bloque.Append(n);
				else
					(bloque ?? sb).Append(ch);
			}

			return sb.ToString();
		}

		// FUN_0045d8b1: título de rango (0–17 → 320+, 18–20 → 990+)
		public static string Titulo(Func<int, string> T, int rango) => rango < 18 ? T(320 + rango) : rango < 21 ? T(990 + rango) : "?? rank ??";

		// FUN_0041315f: saludo según el poder relativo (FUN_00413055) → 450 "It's an honor…" … 454 "You owe me respect"
		public static string Saludo(Func<int, string> T, IMundoDiplomatico w, string buf, int a, int b) =>
			$"{buf}, {T(450 + Opinion.Relativo(w.Poder(a), w.Poder(b)))}";

		// FUN_004130f6 "I am <nombre> of <país>" · FUN_00413134 "from <nombre>"
		public static string Presentacion(Func<int, string> T, string nombre, string pais) => $"{T(408)} {nombre} {T(409)} {pais}";
		public static string De(Func<int, string> T, string nombre) => $"{T(411)} {nombre}";

		static IEnumerable<int> Otros(IMundoDiplomatico w, IFichas f, int p1, int p2) => w.Campamentos.Where(j => j != p1 && j != p2 && f.Activo(j));

		// FICHA (FUN_0041352a): "Ruled by <título nombre>, <COLOR> is the <N.º> nation." + "Allied with …" + "At war with …" (lo que p2 opina
		// de los otros) + opinión por afinidad de nación (FUN_004133f9: 0–2 insulto 485+ · 3 "They are <nación>" · 4–5 elogio 490+ ·
		// 6 "They are our brother") + "…la reputación (texto) de <338 + ideología>" (salvo 5, el centro).
		public static string Ficha(Func<int, string> T, IMundoDiplomatico w, IFichas f, int p1, int p2)
		{
			var nombre = f.Rango(p2) != 0 ? $"{Titulo(T, f.Rango(p2))} {f.Nombre(p2)}" : f.Nombre(p2);
			var buf = $"{T(436)} {nombre}, {T(312 + f.Color(p2))} {T(439)} {T(439 + f.Puesto(p2))} {T(448)}.";
			foreach (var (texto, bit) in new[] { (437, Matriz.Aliado), (438, Matriz.Guerra) })
			{
				var js = Otros(w, f, p1, p2).Where(j => (w.Rel(p2, j) & bit) != 0).ToList();
				if (js.Count == 0)
					continue;
				buf = $"{buf} {T(texto)}";
				var n = js.Count;
				foreach (var j in js)
					buf = Lista(T, buf, --n, T(312 + f.Color(j)));
			}

			var nac = w.Nacion(p2);
			buf = Opinion.Afinidad(w, p1, p2) switch
			{
				>= 0 and <= 2 => $"{buf} {T(485 + nac)}",
				4 or 5 => $"{buf} {T(490 + nac)}",
				6 => $"{buf} {T(474)}",
				_ => $"{buf} {T(599)} {T(224 + nac)}",
			};
			var rep = w.Ideologia(p2);
			return rep != 5 ? $"{buf} {T(449)} {T(338 + rep)}" : buf;
		}

		// RAZONES (FUN_00413815; guerra = evalúa una guerra, si no una oferta): suma a (generosidad), b (valentía), c (lealtad), topados a ±5,
		// y agrega los motivos al texto. NOTA: el exe asocia el poder relativo 0 a 605 "They are stronger" y el 1 a 604 "They are much
		// stronger" — se conserva así.
		public static string Razones(Func<int, string> T, IMundoDiplomatico w, IFichas f, int p1, int p2, bool guerra, string buf, ref int a, ref int b, ref int c)
		{
			int gen = 0, val = 0, leal = 0;
			if (Opinion.AtacoAliado(w, p1, p2)) { leal = guerra ? 2 : -2; buf += $", {T(603)}"; }
			else if ((w.Rel(p1, p2) & Matriz.Aliado) != 0) { leal = guerra ? -3 : 0; buf += $", {T(602)}"; }

			int? texto = null;
			if (guerra)
			{
				var t = Opinion.Relativo(w.Poder(p1), w.Poder(p2));
				(val, texto) = t switch { 0 => (-2, 605), 1 => (-1, 604), 2 => (0, 606), 3 => (0, 607), 4 => (0, 608), _ => (0, (int?)null) };
				if (texto is int x)
					buf += $", {T(x)}";
				texto = null;
				if (t < 3)
					(val, texto) = f.Nivel(p1) switch { 4 => (val - 1, 519), 5 => (val - 2, 520), 6 => (val - 3, 521), _ => (val, (int?)null) };
			}
			else
				(val, texto) = f.Nivel(p1) switch { 0 => (3, 517), 1 => (2, 517), 2 => (1, 517), 4 => (0, 519), 5 => (0, 520), 6 => (0, 521), _ => (0, (int?)null) };   // FUN_00413815: sin guerra, 4–6 no restan; textos 0x207–0x209
			if (texto is int y)
				buf += $", {T(y)}";

			if (Opinion.Agresor(w, p2)) { gen = guerra ? -1 : 1; buf += $", {T(508)}"; }
			else if (w.Agravios(p1, p2) is var ag && ag != 0) buf += $", {ag} {T(472)}";
			else if (Opinion.Victima(w, p2)) { gen = guerra ? 2 : -2; buf += $", {T(506)}"; }
			else if (guerra) gen = 1;

			a = Math.Clamp(a + gen, -5, 5);
			b = Math.Clamp(b + val, -5, 5);
			c = Math.Clamp(c + leal, -5, 5);
			return buf;
		}

		// RASGOS (FUN_0041335a): generosidad 349 Altruistic … 355 Tyrannical · valentía 356 Dauntless … 362 Fearful · lealtad 363 Traitorous
		// … 369 Devoted (cada uno ±3), solo los ≠ 0, en lista
		public static string Rasgos(Func<int, string> T, string buf, int a, int b, int c, int n)
		{
			if (a != 0) buf = Lista(T, buf, --n, T(Math.Clamp(a + 0x160, 0x15d, 0x163)));
			if (b != 0) buf = Lista(T, buf, --n, T(Math.Clamp(b + 0x167, 0x164, 0x16a)));
			if (c != 0) buf = Lista(T, buf, --n, T(Math.Clamp(c + 0x16e, 0x16b, 0x171)));
			return buf;
		}

		// CONSEJO (FUN_00413ac3 oferta / FUN_00413b6c guerra): ficha + razones; con algún rasgo → ". To accept would be:" (610) / ". This war
		// would be:" (609) + rasgos; sin ninguno → " Do what you feel." (611)
		public static string Consejo(Func<int, string> T, IMundoDiplomatico w, IFichas f, int p1, int p2, bool guerra)
		{
			int a = 0, b = 0, c = 0;
			var buf = Razones(T, w, f, p1, p2, guerra, Ficha(T, w, f, p1, p2), ref a, ref b, ref c);
			var n = (a != 0 ? 1 : 0) + (b != 0 ? 1 : 0) + (c != 0 ? 1 : 0);
			return n == 0 ? $"{buf} {T(611)}." : Rasgos(T, $"{buf}. {T(guerra ? 609 : 610)}:", a, b, c, n);
		}
	}
}
