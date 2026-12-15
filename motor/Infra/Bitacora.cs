using System;
using System.Collections.Generic;
using System.Linq;

namespace OpenArsenal.Motor.Infra
{
	/// <summary>Las bitácoras de texto del exe (trace.trc, error.trc, playlist.txt…), escritas con el stdio del CRT: fopen «a+» en modo texto
	/// (_fmode en 0, nadie lo cambia): al abrir quita un Ctrl-Z final; cada '\n' se escribe como "\r\n". Los textos llegan ya con formato
	/// (el exe usa el mensaje como formato de vsprintf).</summary>
	public static class Bitacora
	{
		/// <summary>fopen(ruta, "a+") + fprintf + fclose del CRT medidos en el arnés (CreateFileA/WriteFile emulados).</summary>
		public static void AnexarTexto(ISistemaArchivosEscritura fs, string ruta, string texto)
		{
			var d = fs.Leer(ruta) ?? Array.Empty<byte>();
			if (d.Length > 0 && d[^1] == 0x1a)
				d = d[..^1];
			var t = new List<byte>();
			foreach (var c in System.Text.Encoding.Latin1.GetBytes(texto))
			{
				if (c == '\n')
					t.Add((byte)'\r');
				t.Add(c);
			}

			fs.Escribir(ruta, d.Concat(t).ToArray());
		}

		/// <summary>FUN_00471f90: una línea al final de un archivo de texto.</summary>
		public static void Linea(ISistemaArchivosEscritura fs, string ruta, string texto) => AnexarTexto(fs, ruta, texto + "\n");

		/// <summary>FUN_00471f0d: una línea en trace.trc.</summary>
		public static void Traza(ISistemaArchivosEscritura fs, string texto) => Linea(fs, "trace.trc", texto);

		/// <summary>FUN_0047185f (FUN_00471844 tope 0x7ffffffe + localtime): «aaaa/mm/dd-hhh:mmmn:sss».</summary>
		// medido igual al exe (docs/diferenciales.tsv): FUN_00471899 (dentro de FUN_00471fd5)
		public static string Fecha(DateTime local) =>
			$"{local.Year,4}/{local.Month:00}/{local.Day:00}-{local.Hour:00}h:{local.Minute:00}mn:{local.Second:00}s";

		/// <summary>FUN_00471844: la hora (time_t) recortada a 0x7ffffffe, en UTC (la zona la pone quien llama: es del sistema, no del juego).</summary>
		public static DateTime HoraUtc(uint t) => DateTimeOffset.FromUnixTimeSeconds(Math.Min(t, 0x7ffffffeu)).UtcDateTime;

		/// <summary>FUN_00471fd5: «fecha\ttexto» al final de un archivo de texto.</summary>
		public static void LineaConFecha(ISistemaArchivosEscritura fs, string ruta, string texto, DateTime local) =>
			AnexarTexto(fs, ruta, Fecha(local) + "\t" + texto + "\n");

		/// <summary>FUN_00471f5a: una línea con fecha en error.trc (de la carpeta DAT_004c7e7c, vacía).</summary>
		public static void Error(ISistemaArchivosEscritura fs, string texto, DateTime local) => LineaConFecha(fs, "error.trc", texto, local);
	}
}
