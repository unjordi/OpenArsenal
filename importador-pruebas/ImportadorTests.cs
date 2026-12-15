using System;
using System.IO;
using System.IO.Compression;
using System.Collections.Generic;
using System.Linq;
using OpenArsenal.Importador;
using Xunit;

namespace OpenArsenal.Importador.Tests
{
	/// <summary>Skip (no OK) si la copia original no está en la máquina: ORIGINAL_ADF o ~/.arsenal/arsenal2.adf.</summary>
	public sealed class FactConCopia : FactAttribute
	{
		public FactConCopia()
		{
			if (Ruta() == null)
				Skip = "SKIP: no hay copia original (ORIGINAL_ADF o ~/.arsenal/arsenal2.adf)";
		}

		public static string Ruta()
		{
			var e = Environment.GetEnvironmentVariable("ORIGINAL_ADF");
			var r = !string.IsNullOrEmpty(e) ? e : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".arsenal", "arsenal2.adf");
			return File.Exists(r) ? r : null;
		}
	}

	/// <summary>Skip si no está la copia de la V2.0H: ORIGINAL_ADF_H o ~/.arsenal/v2h/arsenal2.adf.</summary>
	public sealed class FactConCopiaH : FactAttribute
	{
		public FactConCopiaH()
		{
			if (Ruta() == null)
				Skip = "SKIP: no hay copia de la V2.0H (ORIGINAL_ADF_H o ~/.arsenal/v2h/arsenal2.adf)";
		}

		public static string Ruta()
		{
			var e = Environment.GetEnvironmentVariable("ORIGINAL_ADF_H");
			var r = !string.IsNullOrEmpty(e) ? e : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".arsenal", "v2h", "arsenal2.adf");
			return File.Exists(r) ? r : null;
		}
	}

	public class ImportadorTests : IClassFixture<ImportadorTests.Compartida>
	{
		static CopiaOriginal CopiaH() => Origen.Localizar(FactConCopiaH.Ruta(), out _);

		static CopiaOriginal SinHuella(CopiaOriginal c) => new(c.Adf, c.Procedencia, new string('0', 64));

		[FactConCopiaH]
		public void LaCopiaDeH_SePasaComoValidaYSeReconoceSuVersion()
		{
			Assert.Null(Origen.Verificar(CopiaH()));
			Assert.Equal("V2.0H", Versiones.Nombre(CopiaH().Sha256));
		}

		[FactConCopia]
		public void LaCopiaDeD_SeReconoceComoV2_0D()
		{
			Assert.Equal("V2.0D", Versiones.Nombre(Copia().Sha256));
		}

		[FactConCopiaH]
		public void UnaVersionSinHuellaConocida_SeAceptaPorSuEstructura()
		{
			Assert.Null(Origen.Verificar(SinHuella(CopiaH())));
			if (FactConCopia.Ruta() != null)
				Assert.Null(Origen.Verificar(SinHuella(Copia())));
		}

		[Fact]
		public void UnArchivoAjeno_SeRechaza()
		{
			var basura = new byte[200000];
			new Random(3).NextBytes(basura);
			Assert.NotNull(Origen.Verificar(new CopiaOriginal(basura, "ajeno", new string('1', 64))));
			Assert.NotNull(Origen.Verificar(new CopiaOriginal(new byte[100], "vacío", new string('2', 64))));
		}

		[FactConCopiaH]
		public void UnaVersionSinHuellaConRegistrosCortados_SeRechaza()
		{
			var c = CopiaH();
			var cortado = c.Adf.Take(c.Adf.Length / 2).ToArray();
			Assert.NotNull(Origen.Verificar(new CopiaOriginal(cortado, "cortado", new string('3', 64))));
		}

		[FactConCopiaH]
		public void ImportarLaH_DaLosMismosArchivosYLosBancosConLaNumeracionDeLaD()
		{
			using var tmp = new CarpetaTemporal();
			var d = tmp.Ruta;
			Importador.Importar(CopiaH(), d);
			var orig = Path.Combine(d, "originales");
			Assert.True(Importador.Completo(d, CopiaH().Sha256));
			foreach (var (banco, minimo) in new[] { ("sprites", 5852), ("mouse", 389), ("menus", 289), ("0_irland", 136), ("1_winter", 136), ("2_sahara", 136) })
			{
				var n = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(orig, $"banco-{banco}.json"))).RootElement.GetArrayLength();
				Assert.True(n >= minimo, $"banco {banco}: {n} frames, la D numera {minimo}");
			}

			Assert.Equal(19 * 16, Directory.GetFiles(Path.Combine(orig, "unidades")).Length);
			Assert.True(File.Exists(Path.Combine(d, "recursos", "V2", "datos", "textos", "eng", "messages.eng")));
		}

		[FactConCopia]
		public void LoImportadoDeLaHTieneLosFramesDeUnidadesConLasDimensionesDeLaD()
		{
			var dd = Importado();
			if (FactConCopiaH.Ruta() == null)
				return;
			using var tmp = new CarpetaTemporal();
			var dh = tmp.Ruta;
			Importador.Importar(CopiaH(), dh);
			var nombres = Directory.GetFiles(Path.Combine(dd, "originales", "unidades")).Select(Path.GetFileName).OrderBy(x => x).ToList();
			Assert.Equal(nombres, Directory.GetFiles(Path.Combine(dh, "originales", "unidades")).Select(Path.GetFileName).OrderBy(x => x).ToList());
			foreach (var n in nombres)
			{
				var a = File.ReadAllBytes(Path.Combine(dd, "originales", "unidades", n)); var b = File.ReadAllBytes(Path.Combine(dh, "originales", "unidades", n));
				Assert.True(a.Skip(16).Take(8).SequenceEqual(b.Skip(16).Take(8)), $"{n}: otras dimensiones");
			}
		}

		static string Raiz()
		{
			for (var d = new DirectoryInfo(AppContext.BaseDirectory); d != null; d = d.Parent)
				if (File.Exists(Path.Combine(d.FullName, "OpenArsenal.slnx")))
					return d.FullName;
			throw new InvalidOperationException("no encuentro la raíz del repo");
		}

		static CopiaOriginal Copia() => Origen.Localizar(FactConCopia.Ruta(), out _);

		/// <summary>La importación que comparten las pruebas de la clase: se hace la primera vez que una la pide y se borra al terminar la clase.</summary>
		public sealed class Compartida : IDisposable
		{
			readonly CarpetaTemporal tmp = new();
			bool hecha;

			public string Ruta()
			{
				if (!hecha)
					Importador.Importar(Copia(), tmp.Ruta);
				hecha = true;
				return tmp.Ruta;
			}

			public void Dispose() => tmp.Dispose();
		}

		readonly Compartida compartida;

		public ImportadorTests(Compartida compartida) => this.compartida = compartida;

		string Importado() => compartida.Ruta();

		[FactConCopia]
		public void LaCopiaDeD_SePasaComoValida()
		{
			Assert.Null(Origen.Verificar(Copia()));
		}

		[FactConCopia]
		public void UnAdfAlterado_SeRechazaConSuHash()
		{
			var c = Copia();
			var malo = (byte[])c.Adf.Clone();
			var sprites = new OpenArsenal.Motor.Infra.Adf(malo).Registros.Last(r => r.Nombre == "sprites.rgb");
			malo[sprites.Inicio + sprites.Comprimido / 2] ^= 0xff;   // un byte del banco de sprites
			var m = Origen.Verificar(new CopiaOriginal(malo, "alterado", Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(malo)).ToLowerInvariant()));
			Assert.NotNull(m);
			Assert.Contains("dañado", m);
		}

		[Fact]
		public void UnaCarpetaSinAdf_DaUnErrorQueNombraLaCarpeta()
		{
			using var tmp = new CarpetaTemporal();
			var d = tmp.Ruta;
			Assert.Null(Origen.Localizar(d, out var error));
			Assert.Contains(d, error);
		}

		[FactConCopia]
		public void LaCopiaSeEncuentraEnUnaCarpetaYEnUnZip_ConElMismoHash()
		{
			var c = Copia();
			using var tmp = new CarpetaTemporal();
			var carpeta = Path.Combine(tmp.Ruta, "ARSENAL", "juego");
			Directory.CreateDirectory(carpeta);
			File.WriteAllBytes(Path.Combine(carpeta, "arsenal2.adf"), c.Adf);
			var enCarpeta = Origen.Localizar(Path.GetDirectoryName(Path.GetDirectoryName(carpeta)), out _);
			var zip = Path.Combine(tmp.Ruta, "copia.zip");
			using (var z = ZipFile.Open(zip, ZipArchiveMode.Create))
			{
				var e = z.CreateEntry("ARSENAL/juego/arsenal2.adf");
				using var s = e.Open();
				s.Write(c.Adf);
			}

			var enZip = Origen.Localizar(zip, out _);
			Assert.Equal(c.Sha256, enCarpeta.Sha256);
			Assert.Equal(c.Sha256, enZip.Sha256);
		}

		[FactConCopia]
		public void LosArchivosCopiadosSonLosDeRecursosV2()
		{
			var v2 = Path.Combine(Raiz(), "recursos", "V2");
			if (!Directory.Exists(v2))
				return;
			var d = Path.Combine(Importado(), "recursos", "V2");
			var n = 0;
			foreach (var f in Directory.EnumerateFiles(d, "*", SearchOption.AllDirectories))
			{
				var rel = Path.GetRelativePath(d, f);
				var esperado = Path.Combine(v2, rel);
				Assert.True(File.Exists(esperado), $"{rel} no está en recursos/V2");
				Assert.True(File.ReadAllBytes(f).SequenceEqual(File.ReadAllBytes(esperado)), $"{rel} difiere de recursos/V2");
				n++;
			}

			Assert.Equal(249, n);   // el escenario se montó: mapas, textos, nombres, paletas y sonidos
			foreach (var imprescindible in new[] { "mapas/market garden.agf", "datos/textos/eng/messages.eng", "datos/textos/eng/speech.eng", "graficos/fuentes/arsfonts.pcx", "graficos/paletas/gamepal.pcx", "audio/source-audios/game.sbk", "datos/nombres/african.nam" })
				Assert.True(File.Exists(Path.Combine(d, imprescindible)), imprescindible);
		}

		static IEnumerable<string> Archivos(string raiz) => Directory.EnumerateFiles(raiz, "*", SearchOption.AllDirectories)
			.Where(f => !f.EndsWith(".import") && !f.EndsWith(".uid")).Select(f => Path.GetRelativePath(raiz, f).Replace('\\', '/')).OrderBy(f => f, StringComparer.Ordinal);

		[FactConCopia]
		public void LosBancosMouseYMenusJuntanSusDosArchivos()
		{
			var d = Path.Combine(Importado(), "originales");
			Assert.Equal(373 + 16, System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(d, "banco-mouse.json"))).RootElement.GetArrayLength());   // mouse.rgb + mouse01.rgb (los cursores 43–47 usan los frames 373+)
			Assert.Equal(282 + 7, System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(d, "banco-menus.json"))).RootElement.GetArrayLength());   // menus.rgb + menus01.rgb
		}

		[FactConCopia]
		public void OriginalesTrae_ExactamenteLosArchivosQueDejaLaHerramientaDePython_Y_IgualesEnContenido()
		{
			var orig = Path.Combine(Raiz(), "godot", "originales");
			if (!Directory.Exists(orig))
				return;
			var d = Path.Combine(Importado(), "originales");
			var mios = Archivos(d).ToList(); var suyos = Archivos(orig).ToList();
			Assert.Equal(suyos, mios);   // la lista completa, subcarpetas incluidas (unidades/, fuentes/)
			Assert.Equal(1 + 3 + 3 + 9 * 2 + 19 * 16 + 14 + 3, mios.Count);   // paleta-juego, terreno ×3, minimapa ×3, 9 bancos × (png + json), 19 unidades × 16 rumbos, 14 fuentes, 3 tarjetas de campaña
			foreach (var rel in mios)
			{
				var a = Path.Combine(d, rel); var e = Path.Combine(orig, rel);
				if (rel.EndsWith(".png"))
				{
					var (w, h, px) = Imagen.LeerPng(File.ReadAllBytes(a));
					var (w2, h2, px2) = Imagen.LeerPng(File.ReadAllBytes(e));
					Assert.Equal((w2, h2), (w, h));
					Assert.True(px.AsSpan().SequenceEqual(px2), $"{rel}: píxeles distintos");
				}
				else if (rel.EndsWith(".ttf"))
					Assert.Equal(Ttf.Leer(File.ReadAllBytes(e)), Ttf.Leer(File.ReadAllBytes(a)));   // mismas métricas, mapa de caracteres y píxeles encendidos
				else
					Assert.Equal(File.ReadAllText(e), File.ReadAllText(a));
			}
		}

		/// <summary>La rocola lista del .adf solo las de alexel, en el orden del exe; sin .adf no lista ninguna; el importador deja el .adf para leerlas.</summary>
		[FactConCopia]
		public void LaRocolaListaSoloLasDeAlexelDelAdfEnElOrdenDelExe()
		{
			var c = Copia();
			var delAdf = new OpenArsenal.Motor.Infra.Adf(c.Adf).Registros.Select(r => r.Nombre.ToLowerInvariant()).Where(n => n.EndsWith(".mp3") && n.Contains("alexel")).Distinct().OrderBy(n => n, StringComparer.Ordinal).ToList();
			Assert.NotEmpty(delAdf);   // ningún número de pista dado por hecho: lo que traiga el .adf del jugador
			Assert.Equal(delAdf, OpenArsenal.Motor.Infra.MusicaAdf.Canciones(c.Adf));
			Assert.Empty(OpenArsenal.Motor.Infra.MusicaAdf.Canciones(null));
			Assert.Equal(new OpenArsenal.Motor.Infra.Adf(c.Adf).Registros.First(r => r.Nombre.ToLowerInvariant() == delAdf[0]).Tamano, OpenArsenal.Motor.Infra.MusicaAdf.Extraer(c.Adf, delAdf[0]).Length);
			Assert.DoesNotContain("carcariass", string.Concat(OpenArsenal.Motor.Infra.MusicaAdf.Canciones(c.Adf)));
			Assert.Equal(c.Adf, File.ReadAllBytes(Path.Combine(Importado(), "arsenal2.adf")));
		}

		/// <summary>Una imagen BIN/CUE con una pista de datos y dos de audio: salen las dos de audio, en WAV, con los sectores de su INDEX 01 al siguiente.</summary>
		[Fact]
		public void ElCdSacaSoloSusPistasDeAudioComoWav()
		{
			using var tmp = new CarpetaTemporal();
			var d = tmp.Ruta;
			var bin = new byte[10 * 2352];
			for (var s = 0; s < 10; s++)
				Array.Fill(bin, (byte)(s + 1), s * 2352, 2352);
			File.WriteAllBytes(Path.Combine(d, "x.BIN"), bin);
			File.WriteAllText(Path.Combine(d, "x.cue"), "FILE \"x.BIN\" BINARY\n  TRACK 01 MODE1/2352\n    INDEX 01 00:00:00\n  TRACK 02 AUDIO\n    INDEX 01 00:00:03\n  TRACK 03 AUDIO\n    INDEX 01 00:00:07\n");
			var salida = Path.Combine(d, "salida");
			Assert.Equal(2, CdAudio.Importar(d, salida));
			Assert.Equal(new[] { "cd-track02.wav", "cd-track03.wav" }, CdAudio.Pistas(salida));
			var w2 = File.ReadAllBytes(Path.Combine(salida, "cd-track02.wav"));
			Assert.Equal(44 + 4 * 2352, w2.Length);
			Assert.Equal(4, w2[44]);      // el sector 3 (valor 4) abre la pista 2
			Assert.Equal(7, w2[^1]);      // y el 6 (valor 7) la cierra
			var w3 = File.ReadAllBytes(Path.Combine(salida, "cd-track03.wav"));
			Assert.Equal(44 + 3 * 2352, w3.Length);   // la última llega al fin del .bin
			Assert.Equal(10, w3[^1]);
			Assert.Throws<InvalidOperationException>(() => CdAudio.Importar(Path.Combine(d, "no-existe"), salida + "2"));
		}

		[FactConCopia]
		public void ElDestinoCompletoSeReconoceSoloConElHashDeSuCopia()
		{
			var c = Copia();
			Assert.True(Importador.Completo(Importado(), c.Sha256));
			Assert.False(Importador.Completo(Importado(), "otro"));
			Assert.False(Importador.Completo(Importado() + "-no-existe", c.Sha256));
		}

		[FactConCopia]
		public void LoImportadoPorOtraVersionDelImportadorNoEstaAlDia()
		{
			Assert.True(Importador.AlDia(Importado()));
			using var tmp = new CarpetaTemporal();
			var d = tmp.Ruta;
			File.WriteAllText(Path.Combine(d, Importador.Marca), $"{Importador.Version - 1} {Copia().Sha256}\n");   // la marca que dejó la versión anterior
			Assert.False(Importador.AlDia(d));
			Assert.False(Importador.AlDia(d + "-no-existe"));
		}
	}

	/// <summary>Lectura mínima de una TTF de píxeles: por glifo su avance, su lsb y la lista de cuadrados (esquina inferior izquierda), y el mapa carácter → glifo.</summary>
	static class Ttf
	{
		public static string Leer(byte[] d)
		{
			int U16(int p) => d[p] << 8 | d[p + 1];
			int I16(int p) => (short)U16(p);
			uint U32(int p) => (uint)(U16(p) << 16 | U16(p + 2));
			var n = U16(4); var t = new Dictionary<string, (int o, int l)>();
			for (var i = 0; i < n; i++)
				t[System.Text.Encoding.ASCII.GetString(d, 12 + 16 * i, 4)] = ((int)U32(12 + 16 * i + 8), (int)U32(12 + 16 * i + 12));
			var nG = U16(t["maxp"].o + 4);
			var largo = U16(t["head"].o + 50) == 1;
			var sb = new System.Text.StringBuilder();
			sb.Append($"upem {U16(t["head"].o + 18)} asc {I16(t["hhea"].o + 4)} desc {I16(t["hhea"].o + 6)} glifos {nG}\n");
			for (var g = 0; g < nG; g++)
			{
				int a = t["loca"].o, o1 = largo ? (int)U32(a + 4 * g) : U16(a + 2 * g) * 2, o2 = largo ? (int)U32(a + 4 * g + 4) : U16(a + 2 * g + 2) * 2;
				var cuadrados = new SortedSet<(int, int)>();
				if (o2 > o1)
				{
					var p = t["glyf"].o + o1; var nc = I16(p);
					var ptos = U16(p + 10 + 2 * (nc - 1)) + 1; var q = p + 10 + 2 * nc; q += 2 + U16(q);
					var flags = new List<int>();
					while (flags.Count < ptos) { var f = d[q++]; flags.Add(f); if ((f & 8) != 0) { var r = d[q++]; for (var z = 0; z < r; z++) flags.Add(f); } }
					int Coord(int corto, int mismo) { var v = 0; var res = new List<int>(); foreach (var f in flags) { if ((f & corto) != 0) { var dv = d[q++]; v += (f & mismo) != 0 ? dv : -dv; } else if ((f & mismo) == 0) { v += I16(q); q += 2; } res.Add(v); } return 0; }
					var xs = new List<int>(); var ys = new List<int>(); var vx = 0; var vy = 0;
					foreach (var f in flags) { if ((f & 2) != 0) { var dv = d[q++]; vx += (f & 16) != 0 ? dv : -dv; } else if ((f & 16) == 0) { vx += I16(q); q += 2; } xs.Add(vx); }
					foreach (var f in flags) { if ((f & 4) != 0) { var dv = d[q++]; vy += (f & 32) != 0 ? dv : -dv; } else if ((f & 32) == 0) { vy += I16(q); q += 2; } ys.Add(vy); }
					for (var c = 0; c + 3 < ptos; c += 4)
						cuadrados.Add((xs.Skip(c).Take(4).Min(), ys.Skip(c).Take(4).Min()));
				}

				var nh = U16(t["hhea"].o + 34);   // numberOfHMetrics: los glifos de más reusan el último avance y solo traen su lsb
				var av = U16(t["hmtx"].o + 4 * Math.Min(g, nh - 1));
				var lsb = g < nh ? I16(t["hmtx"].o + 4 * g + 2) : I16(t["hmtx"].o + 4 * nh + 2 * (g - nh));
				sb.Append($"g{g} av {av} lsb {lsb} [{string.Join(",", cuadrados)}]\n");
			}

			var cm = t["cmap"].o; var sub = cm + (int)U32(cm + 8);
			var seg = U16(sub + 6) / 2; var fin = sub + 14; var ini = fin + 2 * seg + 2; var dl = ini + 2 * seg; var ro = dl + 2 * seg;
			for (var c = 0x20; c <= 0xff; c++)
				for (var s = 0; s < seg; s++)
					if (c <= U16(fin + 2 * s)) { if (c >= U16(ini + 2 * s))
						{
							var off = U16(ro + 2 * s);
							var gid = off == 0 ? c + I16(dl + 2 * s) : U16(ro + 2 * s + off + 2 * (c - U16(ini + 2 * s))) is var v && v != 0 ? v + I16(dl + 2 * s) : 0;
							sb.Append($"c{c}={gid & 0xffff} ");
						}

						break;
					}
			return sb.ToString();
		}
	}
}
