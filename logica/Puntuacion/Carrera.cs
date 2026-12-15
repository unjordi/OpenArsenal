using System;

namespace OpenArsenal.Logica.Puntuacion
{
	// CARRERA DEL JUGADOR AL TERMINAR LA PARTIDA (@0x4655e1; docs/diseno-juego.md §Rangos):
	//  · s = puntuación de la partida; si la partida duró t segundos (~FUN_0046260c) y s / t > 100 (FUN_0045d75b) → s = 0;
	//  · reputación ← limitar(rep + (s − rep) / 4, −50000, 50000) (FUN_00471e06);
	//  · si s > 0 → total ← mín(total + s, 49999 con la bandera 0x4c835a & 0x40, si no 0x7ffffffe) (FUN_00471e20);
	//  · grado de la partida FUN_004625b9 (tabla 0x4c3e68: umbral, ícono, texto) y sus estrellas 0–3 dentro del grado (FUN_004625d0).
	//  · título moral FUN_004625a2 (umbrales 0x4c3e3c → messages 338–348).
	public static class Carrera
	{
		public static readonly int[] UmbralesTitulo = { -20000, -19999, -9999, -4999, -1999, -999, 1000, 2000, 5000, 10000, 20000 };

		// grado: umbral, ícono y texto (messages: 757 Prison, 756 Degrade, 755 Blame, —, 667 Scout Pin … 671 Hero Star, 898 Tha'lab, 899 Permanent Honour, 900 Knight Cross)
		public static readonly (int Umbral, int Icono, int Texto)[] Grados =
		{
			(-20000, 50, 757), (-9999, 51, 756), (-4999, 52, 755), (-1999, 0, 0), (2000, 54, 667), (5000, 55, 668), (10000, 56, 669),
			(20000, 57, 670), (50000, 58, 671), (100000, 59, 898), (200000, 60, 899), (500000, 61, 900),
		};

		const int UmbralTrasElUltimo = 1000000;  // el dato que sigue a la tabla en el exe (lo lee el grado 11)

		static int Mayor(int valor, int n, Func<int, int> umbral)
		{
			for (var i = n - 1; i >= 1; i--)
				if (umbral(i) <= valor)
					return i;
			return 0;
		}

		/// <summary>FUN_004625a2: el título moral (la ideología del perfil, DAT_004d40ad → textos 338–348) de la reputación.</summary>
		public static int Titulo(int reputacion) => Mayor(reputacion, UmbralesTitulo.Length, i => UmbralesTitulo[i]);

		public static int Grado(int puntos) => Mayor(puntos, Grados.Length, i => Grados[i].Umbral);

		/// <summary>FUN_004625d0: las estrellas 0–3 dentro del grado.</summary>
		public static int Estrellas(int puntos)
		{
			var g = Grado(puntos);
			if (g < 4)
				return 0;
			var sig = g + 1 < Grados.Length ? Grados[g + 1].Umbral : UmbralTrasElUltimo;
			return puntos >= sig ? 3 : (puntos - Grados[g].Umbral) * 4 / (sig - Grados[g].Umbral);
		}

		public static (int Puntos, int Reputacion, int Total) Fin(int puntos, int segundos, int reputacion, int total, bool topeBajo)
		{
			if (segundos != 0 && puntos / segundos > 100)
				puntos = 0;
			reputacion = Math.Max(-50000, Math.Min(50000, reputacion + (puntos - reputacion) / 4));
			if (puntos > 0)
				total = Math.Min(unchecked(total + puntos), topeBajo ? 49999 : 0x7ffffffe);   // FUN_00471e20: mínimo con signo de la suma de 32 bits (desborda)
			return (puntos, reputacion, total);
		}
	
		// ESTADO DE CARRERA entre partidas (perfil): rango (+0x40ac), amonestaciones (+0x40be), degradaciones (+0x40c0), prisiones
		// (+0x40c2) y las citaciones (lista 0x4d40c8, de mayor a menor puntuación).
		public sealed class Estado
		{
			public int Reputacion, Total, Rango, Amonestaciones, Degradaciones, Prisiones;
			// fecha de salida de prisión (0x4d40bb..bd): día del mes, mes 0–11, año − 1900; la escribe FechaLiberacion
			public (byte Dia, byte Mes, byte Anio) Liberacion;
			public readonly System.Collections.Generic.List<(int Puntos, int Segundos, string Ciudad)> Citaciones = new();

			// FUN_0045d777 (al cargar el perfil, FUN_0045d821): quita las citaciones con puntos / segundos > 100 (FUN_0045d75b), resta su
			// suma del total (sin bajar de 0) y, si quitó algo, recalcula el rango (FUN_00462588). Devuelve las quitadas (el exe las anota
			// en removed.txt: E/S del adaptador).
			public System.Collections.Generic.List<(int Puntos, int Segundos, string Ciudad)> Purgar(Func<int, int> rangoDe)
			{
				var quitadas = Citaciones.FindAll(c => c.Segundos != 0 && c.Puntos / c.Segundos > 100);
				if (quitadas.Count == 0)
					return quitadas;
				Citaciones.RemoveAll(c => c.Segundos != 0 && c.Puntos / c.Segundos > 100);
				var suma = Suma(quitadas);
				if (suma != 0)
				{
					Total = suma < (uint)Total ? (int)((uint)Total - suma) : 0;
					Rango = rangoDe(Total);
				}

				return quitadas;
			}

			// la suma de los puntos de las quitadas en 32 bits sin signo (envuelve como el exe)
			static uint Suma(System.Collections.Generic.List<(int Puntos, int Segundos, string Ciudad)> quitadas)
			{
				uint suma = 0;
				foreach (var c in quitadas)
					suma = unchecked(suma + (uint)c.Puntos);
				return suma;
			}

			// FUN_0045d777: tras la purga el perfil se graba (FUN_0045cfe8) solo si la suma de las quitadas no es 0 (con suma 0 no graba
			// aunque haya quitado alguna)
			public static bool Graba(System.Collections.Generic.List<(int Puntos, int Segundos, string Ciudad)> quitadas) => Suma(quitadas) != 0;
		}

		public static System.Collections.Generic.List<string> FinDePartida(Estado e, int puntos, int segundos, string ciudad, bool topeBajo,
			DateTime ahoraLocal = default) => FinDePartida(e, puntos, segundos, ciudad, topeBajo, out _, ahoraLocal);

		// FIN DE PARTIDA → documentos que se muestran, en orden (@0x4655e1 → FUN_00465523 → FUN_004654a5):
		//  1. grado ≥ 4 → "citation" (y se registra, FUN_0045d667); grado < 3 → "blame" (grado 2 suma una amonestación; se anulan las
		//     3 − grado citaciones más altas, FUN_0045d6c5); grado 3 → nada.
		//  2. grado ≤ 2: Blame con amonestaciones ≠ 0 y múltiplo de 3 → pasa a Degrade; Degrade suma una degradación; se bajan 2 − grado
		//     rangos (FUN_00465185: total = umbral del rango − n). Si el rango del total cambió → "promotion" o "degrade".
		//  3. Degrade con degradaciones ≠ 0 y múltiplo de 3 → pasa a Prison; Prison suma una prisión → "prison" (3 días: FechaLiberacion).
		// ahoraLocal = el reloj local del sistema (lo pone el adaptador); solo se usa para la fecha de salida de prisión.
		/// <param name="puntosFinales">Los puntos de la partida que valen para la carrera (iVar4 de FUN_004655e1): de ellos salen el grado
		/// (DAT_004d4291) y las estrellas (DAT_004d4292) que pintan los documentos.</param>
		public static System.Collections.Generic.List<string> FinDePartida(Estado e, int puntos, int segundos, string ciudad, bool topeBajo,
			out int puntosFinales, DateTime ahoraLocal = default)
		{
			var docs = new System.Collections.Generic.List<string>();
			(puntos, e.Reputacion, e.Total) = Fin(puntos, segundos, e.Reputacion, e.Total, topeBajo);
			puntosFinales = puntos;
			var g = Grado(puntos);
			if (g >= 4)
			{
				var i = e.Citaciones.FindIndex(c => puntos >= c.Puntos);
				e.Citaciones.Insert(i < 0 ? e.Citaciones.Count : i, (puntos, segundos, ciudad));
				docs.Add("citation");
			}
			else if (g < 3)
			{
				if (g == 2)
					e.Amonestaciones = Math.Min(e.Amonestaciones + 1, 0xffff);
				e.Citaciones.RemoveRange(0, Math.Min(3 - g, e.Citaciones.Count));
				docs.Add("blame");
			}

			if (g <= 2)
			{
				if (g == 2 && e.Amonestaciones != 0 && e.Amonestaciones % 3 == 0)
					g = 1;
				if (g == 1)
					e.Degradaciones = Math.Min(e.Degradaciones + 1, 0xffff);
				var n = 2 - g;
				if (n > 0)
					e.Total = Tablas.Umbrales[Math.Max(0, e.Rango - n)];
			}

			var rango = Tablas.RangoDe(e.Total);
			if (rango != e.Rango)
			{
				docs.Add(rango > e.Rango ? "promotion" : "degrade");
				e.Rango = rango;
			}

			if (g == 1 && e.Degradaciones != 0 && e.Degradaciones % 3 == 0)
				g = 0;
			if (g == 0)
			{
				e.Prisiones = Math.Min(e.Prisiones + 1, 0xffff);
				e.Liberacion = FechaLiberacion(ahoraLocal, 3);
				docs.Add("prison");
			}

			return docs;
		}

		// FECHA DE SALIDA DE PRISIÓN (FUN_004651b3): hora local + dias·86400 s (FUN_00471844 la topa en 0x7ffffffe s de la época
		// Unix) pasada a fecha local (FUN_00489668); guarda tm_mday, tm_mon y tm_year truncados a byte.
		public static (byte Dia, byte Mes, byte Anio) FechaLiberacion(DateTime ahoraLocal, int dias) =>
			FechaLiberacion(ahoraLocal, dias, TimeZoneInfo.Local.GetUtcOffset(ahoraLocal));

		/// <summary>La tope vale sobre el instante (UTC): <paramref name="desfase"/> = hora local − UTC.</summary>
		public static (byte Dia, byte Mes, byte Anio) FechaLiberacion(DateTime ahoraLocal, int dias, TimeSpan desfase)
		{
			var tope = DateTime.UnixEpoch.AddSeconds(0x7ffffffe);
			var instante = ahoraLocal - desfase + TimeSpan.FromTicks(dias * TimeSpan.TicksPerDay);
			var f = (instante >= tope ? tope : instante) + desfase;
			return ((byte)f.Day, (byte)(f.Month - 1), (byte)(f.Year - 1900));
		}

		// ANOTAR UN PREMIO en las citaciones (FUN_0045d6ed; lo invoca la sustitución "award" de la plantilla, opcode 0x1a de
		// FUN_00464449, con el nombre del jugador local &DAT_004c83b8 + DAT_004c835c·0x20 y segundos = 0):
		// recorre la lista y NO hace nada si ya hay una citación del MISMO grado (el suyo se deriva de sus puntos, FUN_004625b9)
		// y el mismo texto; si no la hay, inserta AL FRENTE una citación con los puntos = UMBRAL de ese grado (tabla 0x4c3e68 =
		// Grados) y los segundos recibidos. Devuelve true si la anotó.
		// NOTA DEL REMAKE: el exe inserta al frente (no ordenado como FUN_0045d667) — se conserva tal cual.
		public static bool Anotar(Estado e, int grado, int segundos, string texto)
		{
			if (grado < 0 || grado >= Grados.Length)
				return false;
			texto ??= "";
			foreach (var c in e.Citaciones)
				if (Grado(c.Puntos) == grado && c.Ciudad == texto)
					return false;
			e.Citaciones.Insert(0, (Grados[grado].Umbral, segundos, texto));
			return true;
		}

		// IDIOMA del juego (tabla 0x4c2804, cadenas inline de 4 bytes leídas del exe: "eng", "fra", "ger"; la variable es DAT_004d3600).
		public enum Idioma { Ingles = 0, Frances = 1, Aleman = 2 }

		// FORMATO DE FECHA según el idioma (FUN_0045dffe): francés "%i %s %i" (3 octobre 1944) · alemán "%i. %s %i" (3. Oktober 1944)
		// · el resto, inglés "%s %i, %i" (October 3, 1944).
		public static string FormatoFecha(Idioma idioma) => idioma switch
		{
			Idioma.Frances => "%i %s %i",
			Idioma.Aleman => "%i. %s %i",
			_ => "%s %i, %i",
		};

		// Aplica ese formato: el propio patrón dice el orden (si abre con %s, el mes va primero). El nombre del mes lo da el
		// adaptador (viene de los textos del juego, que ya están traducidos).
		public static string Fecha(Idioma idioma, int dia, string mes, int anio)
		{
			var f = FormatoFecha(idioma);
			return f.StartsWith("%s", StringComparison.Ordinal)
				? $"{mes} {dia}, {anio}"
				: idioma == Idioma.Aleman ? $"{dia}. {mes} {anio}" : $"{dia} {mes} {anio}";
		}
	}
}
