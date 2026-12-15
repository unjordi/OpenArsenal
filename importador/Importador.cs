using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using OpenArsenal.Motor.Infra;

namespace OpenArsenal.Importador
{
	/// <summary>Del arsenal2.adf de la copia original a lo que lee el juego: <c>recursos/V2/…</c> (mapas, textos, nombres, paletas, fuente, sonidos: las
	/// entradas del adf tal cual) y <c>originales/…</c> (los atlas de terreno y sprites, el minimapa y la paleta del juego), todo bajo el destino.</summary>
	public static class Importador
	{
		/// <summary>Marca de un destino completo: la versión del importador y el SHA-256 del adf del que salió.</summary>
		public const string Marca = "importado.txt";
		public const int Version = 3;

		static readonly string[] Climas = { "0_irland", "1_winter", "2_sahara" };
		static readonly string[] Campanias = { "desertfox", "niklozisland", "tektonfortress" };   // tarjetas del selector, en el orden de los .acf
		static readonly string[] Paletas = { "0_irland", "1_winter", "2_sahara", "campspal", "gamepal", "intropal", "menupal", "whitepal" };
		/// <summary>Los frames del banco «sprites» de las unidades de tierra que Godot lee como originales/unidades/&lt;nombre&gt;_NN.png (16 rumbos desde el frame
		/// base; base de sprite de cada tipo en docs/tabla-unidades.csv y torretas), con el color de jugador azul (40, 100, 220) como la herramienta de Python.</summary>
		static readonly (string Nombre, int Base)[] Unidades =
		{
			("artillery", 2386), ("bulldozer", 1224), ("dca-truck", 4992), ("fire-engine", 2434), ("gas-truck", 1240), ("heavy-tank", 648), ("heavy-tank-torreta", 664),
			("hv-artillery", 2498), ("jeep", 600), ("lite-tank", 2466), ("medium-tank", 616), ("medium-tank-torreta", 632), ("rocket-lnchr", 2546), ("super-tank", 2514),
			("tank", 680), ("tank-torreta", 696), ("toxic-lnchr", 4832), ("truck-cargado", 1192), ("truck-vacio", 1176),
		};

		static readonly string[] Sonidos = { "game.sbk", "menus.sbk", "sound01.sbk" };

		/// <summary>¿El destino trae un import completo de esa copia?</summary>
		public static bool Completo(string destino, string sha256) =>
			File.Exists(Path.Combine(destino, Marca)) && File.ReadAllText(Path.Combine(destino, Marca)).Trim() == $"{Version} {sha256}";

		/// <summary>¿Lo importado en el destino salió de esta versión del importador? (sin leer el adf; false si no hay marca)</summary>
		public static bool AlDia(string destino) =>
			File.Exists(Path.Combine(destino, Marca)) && File.ReadAllText(Path.Combine(destino, Marca)).StartsWith($"{Version} ");

		/// <summary>La letra de la versión original de la que salió lo importado («D», «H»), por la huella de la marca; vacía si no se conoce o no hay marca.</summary>
		public static string Letra(string destino)
		{
			var marca = Path.Combine(destino, Marca);
			return File.Exists(marca) && File.ReadAllText(marca).Trim().Split(' ') is { Length: 2 } m ? Versiones.Letra(m[1]) : "";
		}

		/// <summary>Importa <paramref name="copia"/> a <paramref name="destino"/> (lo reescribe entero). <paramref name="progreso"/> recibe lo que hace y su avance 0–1.</summary>
		public static void Importar(CopiaOriginal copia, string destino, Action<string, double> progreso = null)
		{
			progreso ??= (_, _) => { };
			var adf = new Adf(copia.Adf);
			var ultimo = new Dictionary<string, Adf.Registro>();
			foreach (var r in adf.Registros)
				if (!r.Nombre.StartsWith('~'))
					ultimo[r.Nombre] = r;   // una actualización posterior reemplaza a la anterior
			byte[] Entrada(string n) => ultimo.TryGetValue(n, out var r) ? adf.Extraer(r) : throw new InvalidDataException($"[Importador] el arsenal2.adf no trae «{n}»");
			// lo que una versión no traiga (los bancos «01») se omite; los esenciales (Origen.Verificar) ya se comprobaron
			byte[] Opcional(string n) => ultimo.ContainsKey(n) ? Entrada(n) : null;

			var temporal = destino.TrimEnd(Path.DirectorySeparatorChar) + ".importando";
			if (Directory.Exists(temporal))
				Directory.Delete(temporal, true);
			var v2 = Path.Combine(temporal, "recursos", "V2");
			var orig = Path.Combine(temporal, "originales");
			Directory.CreateDirectory(orig);

			void Escribir(string carpeta, string nombre, byte[] d)
			{
				var dir = Path.Combine(v2, carpeta);
				Directory.CreateDirectory(dir);
				File.WriteAllBytes(Path.Combine(dir, nombre), d);
			}

			var crudas = ultimo.Keys.Where(n => Carpeta(n) != null).OrderBy(n => n, StringComparer.Ordinal).ToList();
			for (var i = 0; i < crudas.Count; i++)
			{
				progreso($"Copiando {crudas[i]}", 0.3 * i / crudas.Count);
				Escribir(Carpeta(crudas[i]), crudas[i], Entrada(crudas[i]));
			}

			for (var n = 0; n < Climas.Length; n++)
			{
				progreso($"Terreno {Climas[n]}", 0.3 + 0.05 * n);
				var (w, h, rgba) = Imagen.LeerPcx(Entrada(Climas[n] + ".pcx"));
				File.WriteAllBytes(Path.Combine(orig, $"terreno-{n}.png"), Imagen.Png(w, h, rgba));
				var mmp = Entrada(Climas[n] + ".mmp");
				var col = new byte[256 * 4];
				for (var k = 0; k < 256; k++)
				{
					col[4 * k] = mmp[3 * k]; col[4 * k + 1] = mmp[3 * k + 1]; col[4 * k + 2] = mmp[3 * k + 2]; col[4 * k + 3] = 255;
				}

				File.WriteAllBytes(Path.Combine(orig, $"minimapa-{n}.png"), Imagen.Png(256, 1, col));
			}

			var pal = Entrada("gamepal.pcx");
			var colores = new byte[256 * 4];
			for (var k = 0; k < 256; k++)
			{
				colores[4 * k] = pal[pal.Length - 768 + 3 * k]; colores[4 * k + 1] = pal[pal.Length - 768 + 3 * k + 1]; colores[4 * k + 2] = pal[pal.Length - 768 + 3 * k + 2]; colores[4 * k + 3] = 255;
			}

			File.WriteAllBytes(Path.Combine(orig, "paleta-juego.png"), Imagen.Png(256, 1, colores));

			// FUN_0046f6cb (InitializeMenuGraphics): las paletas campspal y whitepal (Paletas) y los bancos menus, medals, personae y de sprites por clima
			// FUN_00446c1a junta mouse + mouse01 (en el frame 0x175 = 373, Versiones) y FUN_0046f621 menus + menus01 (en el 0x11a = 282) y carga medals y personae
			var bancos = new List<(string nombre, string[] rgb)>
			{
				("sprites", new[] { "sprites.rgb", "sprites01.rgb" }), ("mouse", new[] { "mouse.rgb", "mouse01.rgb" }), ("menus", new[] { "menus.rgb", "menus01.rgb" }),
				("medals", new[] { "medals.rgb" }), ("personae", new[] { "personae.rgb" }), ("intro", new[] { "intro.rgb" }),
			};
			bancos.AddRange(Climas.Select(c => (c, new[] { c + ".rgb" })));
			for (var i = 0; i < bancos.Count; i++)
			{
				progreso($"Sprites {bancos[i].nombre}", 0.45 + 0.5 * i / bancos.Count);
				var (png, json) = Bancos.Atlas(bancos[i].rgb.Select(n => Versiones.Opcionales.Contains(n) ? Opcional(n) : Entrada(n)).Where(d => d != null));
				File.WriteAllBytes(Path.Combine(orig, $"banco-{bancos[i].nombre}.png"), png);
				File.WriteAllText(Path.Combine(orig, $"banco-{bancos[i].nombre}.json"), json);
			}

			progreso("Unidades y fuentes", 0.95);
			var sprites = Bancos.Frames(Entrada("sprites.rgb")).Concat(Opcional("sprites01.rgb") is { } s01 ? Bancos.Frames(s01) : new()).ToList();
			Directory.CreateDirectory(Path.Combine(orig, "unidades"));
			foreach (var (nombre, ini) in Unidades)
				for (var k = 0; k < 16; k++)
				{
					if (ini + k >= sprites.Count)
						continue;   // una versión sin ese frame: se omite
					var (f, d) = sprites[ini + k];
					File.WriteAllBytes(Path.Combine(orig, "unidades", $"{nombre}_{k:00}.png"), Imagen.Png(f.W, f.H, Bancos.DecodificarRgb(f.W, f.H, d, (40, 100, 220))));
				}

			Directory.CreateDirectory(Path.Combine(orig, "fuentes"));
			foreach (var (nombre, ttf) in Fuentes.Todas(Entrada("arsfonts.pcx")))
				File.WriteAllBytes(Path.Combine(orig, "fuentes", nombre), ttf);

			for (var n = 0; n < Campanias.Length; n++)
			{
				if (Opcional(Campanias[n] + ".pcx") is not { } tarjeta)
					continue;   // la V2.0H no trae las tarjetas de campaña: el selector las deja sin imagen
				var (w, h, rgba) = Imagen.LeerPcx(tarjeta);
				for (var k = 0; k < rgba.Length; k += 4)   // el magenta es el color transparente de la imagen
					if (rgba[k] >= 252 && rgba[k + 1] == 0 && rgba[k + 2] == 255)
						rgba[k + 3] = 0;
				File.WriteAllBytes(Path.Combine(orig, $"campania-{n}.png"), Imagen.Png(w, h, rgba));
			}

			File.WriteAllBytes(Path.Combine(temporal, "arsenal2.adf"), copia.Adf);   // la rocola lee de él las canciones de alexel
			File.WriteAllText(Path.Combine(temporal, Marca), $"{Version} {copia.Sha256}\n");
			if (Directory.Exists(destino))
				Directory.Delete(destino, true);
			Directory.Move(temporal, destino);
			progreso("Listo", 1);
		}

		/// <summary>La carpeta de recursos/V2 de una entrada del adf, o null si el juego no la lee.</summary>
		static string Carpeta(string nombre)
		{
			var ext = Path.GetExtension(nombre).ToLowerInvariant();
			return ext switch
			{
				".agf" or ".asf" or ".acf" or ".mmc" or ".mmp" or ".gam" => "mapas",
				".jpg" => Path.Combine("graficos", "fondos"),
				".nam" => Path.Combine("datos", "nombres"),
				".eng" => Path.Combine("datos", "textos", "eng"),
				".tab" => Path.Combine("datos", "tablas"),
				".ash" => Path.Combine("datos", "ayuda"),
				".sbk" when Sonidos.Contains(nombre) => Path.Combine("audio", "source-audios"),
				".pcx" when nombre == "arsfonts.pcx" => Path.Combine("graficos", "fuentes"),
				".pcx" when Paletas.Contains(Path.GetFileNameWithoutExtension(nombre)) => Path.Combine("graficos", "paletas"),
				_ => null,
			};
		}
	}
}
