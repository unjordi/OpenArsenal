using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace OpenArsenal.Importador
{
	/// <summary>Las pistas de audio del CD de Taste of Power (V1) que el jugador aporta, opcional: la imagen BIN/CUE (raw 2352), la carpeta que la trae o
	/// una carpeta con las pistas ya extraídas (.wav, .ogg o .mp3). Salen a <c>cd-trackNN.wav</c> (44,1 kHz, 16 bits, estéreo; Godot no decodifica FLAC)
	/// en la carpeta de destino. Mismo recorte por pista que herramientas/cd-audio.py.</summary>
	public static class CdAudio
	{
		const int Sector = 2352;
		static readonly string[] Extensiones = { ".wav", ".ogg", ".mp3" };

		/// <summary>Las pistas ya extraídas o la pareja CUE/BIN de <paramref name="ruta"/> (hasta 3 niveles de carpetas); null y el porqué en <paramref name="error"/>.</summary>
		public static (string Cue, string Bin, IReadOnlyList<string> Sueltas)? Localizar(string ruta, out string error)
		{
			error = null;
			if (string.IsNullOrWhiteSpace(ruta) || !(File.Exists(ruta) || Directory.Exists(ruta)))
			{
				error = $"«{ruta}» no existe.";
				return null;
			}

			if (File.Exists(ruta))
			{
				if (!ruta.EndsWith(".cue", StringComparison.OrdinalIgnoreCase) && !ruta.EndsWith(".bin", StringComparison.OrdinalIgnoreCase))
				{
					error = $"«{ruta}» no es una imagen .cue/.bin ni una carpeta.";
					return null;
				}

				var hermanos = Directory.GetFiles(Path.GetDirectoryName(Path.GetFullPath(ruta))!);
				var cue = hermanos.FirstOrDefault(x => x.EndsWith(".cue", StringComparison.OrdinalIgnoreCase) && string.Equals(Path.GetFileNameWithoutExtension(x), Path.GetFileNameWithoutExtension(ruta), StringComparison.OrdinalIgnoreCase))
					?? hermanos.FirstOrDefault(x => x.EndsWith(".cue", StringComparison.OrdinalIgnoreCase));
				var bin = hermanos.FirstOrDefault(x => x.EndsWith(".bin", StringComparison.OrdinalIgnoreCase) && string.Equals(Path.GetFileNameWithoutExtension(x), Path.GetFileNameWithoutExtension(ruta), StringComparison.OrdinalIgnoreCase))
					?? hermanos.FirstOrDefault(x => x.EndsWith(".bin", StringComparison.OrdinalIgnoreCase));
				if (cue == null || bin == null)
				{
					error = $"Hace falta la pareja .cue y .bin junto a «{ruta}».";
					return null;
				}

				return (cue, bin, null);
			}

			var cues = Buscar(ruta, 3, ".cue");
			foreach (var c in cues)
			{
				var hermanos = Directory.GetFiles(Path.GetDirectoryName(c)!).Where(x => x.EndsWith(".bin", StringComparison.OrdinalIgnoreCase)).ToList();
				var b = hermanos.FirstOrDefault(x => string.Equals(Path.GetFileNameWithoutExtension(x), Path.GetFileNameWithoutExtension(c), StringComparison.OrdinalIgnoreCase)) ?? hermanos.FirstOrDefault();
				if (b != null)
					return (c, b, null);
			}

			var pistas = Directory.GetFiles(ruta).Where(f => Extensiones.Contains(Path.GetExtension(f).ToLowerInvariant())).OrderBy(f => f, StringComparer.Ordinal).ToList();
			if (pistas.Count > 0)
				return (null, null, pistas);
			error = $"No encuentro una imagen .cue/.bin ni pistas de audio (.wav, .ogg, .mp3) en «{ruta}».";
			return null;
		}

		static IEnumerable<string> Buscar(string dir, int niveles, string patron)
		{
			foreach (var f in Directory.GetFiles(dir).Where(x => x.EndsWith(patron, StringComparison.OrdinalIgnoreCase)).OrderBy(x => x, StringComparer.Ordinal))
				yield return f;
			if (niveles > 1)
				foreach (var d in Directory.GetDirectories(dir).OrderBy(x => x, StringComparer.Ordinal))
					foreach (var f in Buscar(d, niveles - 1, patron))
						yield return f;
		}

		/// <summary>Extrae las pistas de audio a <paramref name="destino"/> (lo reescribe entero); devuelve cuántas. Lanza <see cref="InvalidOperationException"/>
		/// con el porqué si la fuente no sirve.</summary>
		public static int Importar(string ruta, string destino, Action<string, double> progreso = null)
		{
			progreso ??= (_, _) => { };
			var fuente = Localizar(ruta, out var error) ?? throw new InvalidOperationException(error);
			var temporal = destino.TrimEnd(Path.DirectorySeparatorChar) + ".importando";
			if (Directory.Exists(temporal))
				Directory.Delete(temporal, true);
			Directory.CreateDirectory(temporal);
			var n = 0;
			if (fuente.Sueltas != null)
			{
				foreach (var f in fuente.Sueltas)
				{
					progreso($"Copiando {Path.GetFileName(f)}", (double)n / fuente.Sueltas.Count);
					File.Copy(f, Path.Combine(temporal, $"cd-track{n + 2:00}{Path.GetExtension(f).ToLowerInvariant()}"));
					n++;
				}
			}
			else
				n = PistasDeLaImagen(fuente.Cue, fuente.Bin, temporal, progreso);
			if (n == 0)
			{
				Directory.Delete(temporal, true);
				throw new InvalidOperationException($"La copia de Taste of Power «{ruta}» no trae pistas de audio.");
			}

			if (Directory.Exists(destino))
				Directory.Delete(destino, true);
			Directory.Move(temporal, destino);
			progreso("Listo", 1);
			return n;
		}

		/// <summary>Las pistas AUDIO de la CUE, cada una del INDEX 01 al de la siguiente (la última, al fin del .bin), como <c>cd-trackNN.wav</c>.</summary>
		public static int PistasDeLaImagen(string cue, string bin, string destino, Action<string, double> progreso = null)
		{
			var pistas = new List<(int N, string Modo, long Ini)>();
			int n = 0; string modo = null;
			foreach (var linea in File.ReadAllLines(cue, Encoding.Latin1))
			{
				var t = Regex.Match(linea, @"^\s*TRACK\s+(\d+)\s+(\S+)", RegexOptions.IgnoreCase);
				if (t.Success) { n = int.Parse(t.Groups[1].Value); modo = t.Groups[2].Value.ToUpperInvariant(); continue; }
				var i = Regex.Match(linea, @"^\s*INDEX\s+01\s+(\d+):(\d+):(\d+)");
				if (i.Success && modo != null)
				{
					pistas.Add((n, modo, ((long)int.Parse(i.Groups[1].Value) * 60 + int.Parse(i.Groups[2].Value)) * 75 + int.Parse(i.Groups[3].Value)));
					modo = null;
				}
			}

			var total = new FileInfo(bin).Length / Sector;
			var hechas = 0;
			using var f = File.OpenRead(bin);
			for (var k = 0; k < pistas.Count; k++)
			{
				if (pistas[k].Modo != "AUDIO")
					continue;
				var fin = k + 1 < pistas.Count ? pistas[k + 1].Ini : total;
				progreso?.Invoke($"Pista {pistas[k].N:00} del CD", (double)k / pistas.Count);
				var largo = (int)((fin - pistas[k].Ini) * Sector);
				var pcm = new byte[largo];
				f.Seek(pistas[k].Ini * Sector, SeekOrigin.Begin);
				f.ReadExactly(pcm, 0, largo);
				File.WriteAllBytes(Path.Combine(destino, $"cd-track{pistas[k].N:00}.wav"), Wav(pcm));
				hechas++;
			}

			return hechas;
		}

		/// <summary>PCM de 16 bits, estéreo, 44 100 Hz con su cabecera RIFF de 44 bytes.</summary>
		public static byte[] Wav(byte[] pcm)
		{
			using var m = new MemoryStream(44 + pcm.Length);
			using var w = new BinaryWriter(m);
			w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + pcm.Length); w.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
			w.Write(16); w.Write((short)1); w.Write((short)2); w.Write(44100); w.Write(44100 * 4); w.Write((short)4); w.Write((short)16);
			w.Write(Encoding.ASCII.GetBytes("data")); w.Write(pcm.Length); w.Write(pcm);
			return m.ToArray();
		}

		/// <summary>Los archivos de pista de una carpeta ya importada, en orden de pista (por nombre).</summary>
		public static IReadOnlyList<string> Pistas(string carpeta) =>
			Directory.Exists(carpeta)
				? Directory.GetFiles(carpeta).Where(f => Extensiones.Contains(Path.GetExtension(f).ToLowerInvariant())).Select(Path.GetFileName).OrderBy(x => x, StringComparer.Ordinal).ToList()
				: new List<string>();
	}
}
