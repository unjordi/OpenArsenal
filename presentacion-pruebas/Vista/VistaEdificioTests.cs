using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Presentacion.Vista;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Vista
{
	// Edificio en la vista contra el exe: datos/edificio.json lo genera `herramientas/vista-capas.py <exe> edificio` (cada tipo 0–14 con su
	// fábrica, frame, color, banderas, partes y opciones al azar; su vslot 0x14 y el cuadro FUN_004690b8 con el dibujo anotado en orden).
	// La proyección del arnés trae la cámara sin sembrar: se comparan posiciones relativas al dibujo del frame base (en el ancla).
	// El astillero (3, FUN_0040d640) y el HQ (10, FUN_0046159a) tienen su propia vslot 0x14 y quedan fuera; 13 y 14 no se dibujan.
	public class VistaEdificioTests
	{
		sealed record Caso(int tipo, int[] celda, int frame, int color, uint banderas, int contaminado, int aviso, int[][] partes, JsonElement[][] dibujados);

		static readonly byte[] Lado = { 3, 4, 3, 4, 5, 3, 2, 3, 3, 4, 5, 2, 3, 1, 1 };   // vslot 0xa4 por tipo (la huella; 13 y 14 = 1)

		[Fact]
		public void ElEdificioDibujaBaseTechoPartesYAvisosComoElExe()
		{
			var casos = JsonSerializer.Deserialize<Caso[]>(File.ReadAllText(Path.Combine(System.AppContext.BaseDirectory, "Vista", "datos", "edificio.json")));
			Assert.NotEmpty(casos);
			Assert.True(casos.Count(c => c.tipo is not (3 or 10 or 13 or 14)) >= 40);
			Assert.Contains(casos, c => c.dibujados.Any(d => d[0].ToString() == $"{VistaEdificio.Contaminado}"));
			Assert.Contains(casos, c => c.dibujados.Any(d => d[0].ToString() == $"{VistaEdificio.Aviso}"));
			Assert.Contains(casos, c => c.aviso != 0 && (c.banderas >> 16 & 0x40) == 0);
			foreach (var c in casos.Where(c => c.tipo is not (3 or 10 or 13 or 14)))
			{
				var n = Lado[c.tipo];
				// ancla envuelta al mundo del arnés (256 celdas, FUN_0047ae16/FUN_0047ae37); la esquina de los avisos no se envuelve
				int ax = (c.celda[0] * 24 + n * 12) % (256 * 24), ay = (c.celda[1] * 24 + n * 12) % (256 * 24);
				var piezas = VistaEdificio.Piezas(ax, ay, c.celda[0] * 24, c.celda[1] * 24, c.frame, c.color, c.banderas,
					c.partes.Select(p => new ParteVista(p[0], p[1], p[2], p[3], p[4])).ToArray(), c.contaminado != 0, c.aviso != 0);
				var orden = OrdenDeDibujo.Ordenar(piezas.Select(p => (p.Capa, p.Y)).ToArray());
				var remake = orden.Select(i => piezas[i]).Select(p => $"{p.Frame},{p.X - ax},{p.Y - ay},{p.Color}");
				var exe = c.dibujados.Select(d => d.Select(e => e.GetInt32()).ToArray()).ToArray();
				var b = exe.First(d => d[0] == c.frame);   // el frame base, dibujado en el ancla
				Assert.Equal(exe.Select(d => $"{d[0]},{d[1] - b[1]},{d[2] - b[2]},{d[3]}"), remake);
			}
		}

		sealed record CasoRecorte(int tipo, int[] celda, int frame, int color, uint banderas, int contaminado, int aviso, int[][] partes,
			JsonElement[][] dibujados, int[][] cabeceras, int[] limites, int[] punto);

		/// <summary>Con la vista acotada, la base y el techo entran solo si su cuadro toca la vista (FUN_0046f992 con el punto proyectado) y,
		/// si ninguno de los dos se ve, el edificio no deja ni partes ni avisos; lo dibujado (frame, posición relativa al punto, color) en el
		/// orden del exe.</summary>
		[Fact]
		public void ElEdificioFueraDeLaVistaNoSeEncolaComoEnElExe()
		{
			// datos/edificio-recorte.json: `vista-capas.py <exe> edificio-recorte --casos 300 --semilla 7` (cabeceras de la base y del techo
			// y bordes de la vista al azar alrededor del punto proyectado)
			var casos = JsonSerializer.Deserialize<CasoRecorte[]>(File.ReadAllText(Path.Combine(System.AppContext.BaseDirectory, "Vista", "datos", "edificio-recorte.json")));
			var visto = new Dictionary<string, int>();
			foreach (var c in casos.Where(c => c.tipo is not (3 or 10 or 13 or 14)))
			{
				var n = Lado[c.tipo];
				int ax = (c.celda[0] * 24 + n * 12) % (256 * 24), ay = (c.celda[1] * 24 + n * 12) % (256 * 24);
				// el punto de cada pieza en pantalla = el del ancla + su desplazamiento (la proyección del arnés no envuelve); las cabeceras
				// del frame y del techo son las del caso, las demás las del arnés (10×10, ancla en la esquina)
				bool EnVista(int f, int x, int y)
				{
					var h = f == c.frame || f == c.frame + 1 ? c.cabeceras[f - c.frame] : new[] { 10, 10, 0, 0 };
					return VistaEdificio.EnVista((short)h[0], (short)h[1], (short)h[2], (short)h[3], (short)(c.punto[0] + x - ax), (short)(c.punto[1] + y - ay),
						(short)c.limites[0], (short)c.limites[1], (short)c.limites[2], (short)c.limites[3]);
				}
				var piezas = VistaEdificio.Piezas(ax, ay, c.celda[0] * 24, c.celda[1] * 24, c.frame, c.color, c.banderas,
					c.partes.Select(p => new ParteVista(p[0], p[1], p[2], p[3], p[4])).ToArray(), c.contaminado != 0, c.aviso != 0, EnVista);
				var orden = OrdenDeDibujo.Ordenar(piezas.Select(p => (p.Capa, p.Y)).ToArray());
				var remake = orden.Select(i => piezas[i]).Select(p => $"{p.Frame},{p.X - ax},{p.Y - ay},{p.Color}");
				var exe = c.dibujados.Select(d => d.Select(e => e.GetInt32()).ToArray()).Select(d => $"{d[0]},{d[1] - c.punto[0]},{d[2] - c.punto[1]},{d[3]}");
				Assert.Equal(exe, remake);
				var clave = (EnVista(c.frame, ax, ay), EnVista(c.frame + 1, ax, ay)) switch { (true, true) => "los dos", (true, false) => "solo la base", (false, true) => "solo el techo", _ => "ninguno" };
				if (clave == "ninguno" && (c.partes.Length > 0 || c.contaminado != 0 || c.aviso != 0)) clave = "ninguno con partes o avisos";
				visto[clave] = visto.GetValueOrDefault(clave) + 1;
				var todas = VistaEdificio.Piezas(ax, ay, c.celda[0] * 24, c.celda[1] * 24, c.frame, c.color, c.banderas,
					c.partes.Select(p => new ParteVista(p[0], p[1], p[2], p[3], p[4])).ToArray(), c.contaminado != 0, c.aviso != 0).Count;
				if (clave == "los dos" && piezas.Count < todas)   // una parte o un aviso fuera de la vista con el edificio visible
					visto["pieza recortada"] = visto.GetValueOrDefault("pieza recortada") + 1;
			}
			Assert.True(new[] { "los dos", "solo la base", "solo el techo", "ninguno con partes o avisos", "pieza recortada" }.All(v => visto.GetValueOrDefault(v) > 10),
				$"sin ejercer: {string.Join(", ", visto)}");
		}

		sealed record CasoPropio(int tipo, int[] celda, int frame, int color, int variante, int encargo, int en60, int var9, int var10,
			int b33, int original, JsonElement[][] dibujados, int[] rampas);

		[Fact]
		public void ElAstilleroDibujaSuBarcoEnGradaYElHQSuCiudadComoElExe()
		{
			// datos/edificio-propio.json: `vista-capas.py <exe> edificio-propio --casos 200 --semilla 13` (astillero con el trabajo 0x60 y las variables 9/10 por
			// ganchos, encargo y variante al azar; HQ con nación, dueño original y ciudades sembradas). Base, barco, techo, texto en el
			// orden del cuadro; relativos al frame base.
			var casos = JsonSerializer.Deserialize<CasoPropio[]>(File.ReadAllText(Path.Combine(System.AppContext.BaseDirectory, "Vista", "datos", "edificio-propio.json")));
			Assert.NotEmpty(casos);
			Assert.Contains(casos, c => c.tipo == 3 && c.dibujados.Length == 3);
			Assert.Contains(casos, c => c.tipo == 3 && c.dibujados.Length == 2 && c.en60 == 0);
			Assert.Contains(casos, c => c.tipo == 3 && c.dibujados.Length == 3 && c.b33 == 1);   // +0x33 con otro bit: la etapa no cambia
			foreach (var e in new[] { 0x13, 0x15, 0x16, 0x17, 0x18, 0x19, 0x1a })   // cada barco del astillero en su grada
				Assert.Contains(casos, c => c.tipo == 3 && c.encargo == e && c.dibujados.Length == 3);
			foreach (var c in casos)
			{
				var n = c.tipo == 3 ? 4 : 5;
				int ax = c.celda[0] * 24 + n * 12, ay = c.celda[1] * 24 + n * 12;
				var piezas = new System.Collections.Generic.List<(int Capa, int Y, string Linea)>
				{
					(1, ay, $"{c.frame},0,0,{c.color}"),
				};
				if (c.tipo == 3 && VistaEdificio.BarcoEnGrada(c.celda[0], c.celda[1], c.variante, c.encargo, c.en60 != 0, c.var9, c.var10, c.b33, c.color) is { } b)
					piezas.Add((b.Capa, b.Y, $"{b.Frame},{b.X - ax},{b.Y - ay},{b.Color}"));
				piezas.Add((3, ay, $"{c.frame + 1},0,0,{c.color}"));
				if (c.tipo == 10)
				{
					var t = VistaEdificio.NombreHQ(ax, ay, n, c.variante, $"Ciudad {c.original}", c.color);
					piezas.Add((t.Capa, t.Y, $"texto,{t.X - ax},{t.Y - ay},{t.Texto},{c.rampas[t.Color] + t.Tono},13,{t.Fuente}"));
				}
				var orden = OrdenDeDibujo.Ordenar(piezas.Select(p => (p.Capa, p.Y)).ToArray());
				var b0 = c.dibujados[0];
				int bx = b0[1].GetInt32(), by = b0[2].GetInt32();
				var exe = c.dibujados.Select(d => d[0].ToString() == "texto"
					? $"texto,{d[1].GetInt32() - bx},{d[2].GetInt32() - by},{d[3].GetString()},{d[4]},{d[5]},{d[6]}"
					: $"{d[0]},{d[1].GetInt32() - bx},{d[2].GetInt32() - by},{d[3]}");
				Assert.Equal(exe, orden.Select(i => piezas[i].Linea));
			}
		}

		sealed record CasoPropioRecorte(int tipo, int[] celda, int frame, int color, int variante, int encargo, int en60, int var9, int var10,
			int b33, int original, JsonElement[][] dibujados, int[] rampas, Dictionary<string, int[]> cabeceras, int[] limites, int[] punto);

		/// <summary>Astillero y HQ al borde de la vista: el barco en grada y el nombre de la ciudad solo salen si la base o el techo del
		/// edificio tocan la vista (FUN_00409e45), y el barco además si su propio cuadro la toca (FUN_0046fc77); lo dibujado, igual al exe.</summary>
		[Fact]
		public void ElBarcoYElNombreDelHQSoloSalenSiElEdificioSeVeComoEnElExe()
		{
			// datos/edificio-propio-recorte.json: `vista-capas.py <exe> edificio-propio-recorte --casos 400 --semilla 11` (cabeceras de la
			// base, el techo y los barcos y bordes de la vista al azar alrededor del punto proyectado)
			var casos = JsonSerializer.Deserialize<CasoPropioRecorte[]>(File.ReadAllText(Path.Combine(System.AppContext.BaseDirectory, "Vista", "datos", "edificio-propio-recorte.json")));
			var visto = new Dictionary<string, int>();
			foreach (var c in casos)
			{
				var n = c.tipo == 3 ? 4 : 5;
				int ax = c.celda[0] * 24 + n * 12, ay = c.celda[1] * 24 + n * 12;
				bool EnVista(int f, int x, int y)
				{
					var h = c.cabeceras.TryGetValue(f.ToString(), out var v) ? v : new[] { 10, 10, 0, 0 };
					return VistaEdificio.EnVista((short)h[0], (short)h[1], (short)h[2], (short)h[3], (short)(c.punto[0] + x - ax), (short)(c.punto[1] + y - ay),
						(short)c.limites[0], (short)c.limites[1], (short)c.limites[2], (short)c.limites[3]);
				}
				var piezas = VistaEdificio.Piezas(ax, ay, c.celda[0] * 24, c.celda[1] * 24, c.frame, c.color, 0, System.Array.Empty<ParteVista>(),
					false, false, EnVista).Select(p => (p.Capa, p.Y, Linea: $"{p.Frame},{p.X - ax},{p.Y - ay},{p.Color}")).ToList();
				var seVe = VistaEdificio.SeVe(c.frame, ax, ay, EnVista);
				var barcoSinRecorte = c.tipo == 3 && VistaEdificio.BarcoEnGrada(c.celda[0], c.celda[1], c.variante, c.encargo, c.en60 != 0, c.var9, c.var10, c.b33, c.color) != null;
				if (seVe && c.tipo == 3 && VistaEdificio.BarcoEnGrada(c.celda[0], c.celda[1], c.variante, c.encargo, c.en60 != 0, c.var9, c.var10, c.b33, c.color, EnVista) is { } b)
					piezas.Add((b.Capa, b.Y, $"{b.Frame},{b.X - ax},{b.Y - ay},{b.Color}"));
				else if (seVe && barcoSinRecorte)
					visto["barco fuera de la vista"] = visto.GetValueOrDefault("barco fuera de la vista") + 1;
				else if (!seVe && barcoSinRecorte)
					visto["astillero fuera con barco"] = visto.GetValueOrDefault("astillero fuera con barco") + 1;
				if (c.tipo == 10)
				{
					if (seVe)
					{
						var t = VistaEdificio.NombreHQ(ax, ay, n, c.variante, $"Ciudad {c.original}", c.color);
						piezas.Add((t.Capa, t.Y, $"texto,{t.X - ax},{t.Y - ay},{t.Texto},{c.rampas[t.Color] + t.Tono},13,{t.Fuente}"));
					}
					visto[seVe ? "HQ con nombre" : "HQ fuera"] = visto.GetValueOrDefault(seVe ? "HQ con nombre" : "HQ fuera") + 1;
				}
				var orden = OrdenDeDibujo.Ordenar(piezas.Select(p => (p.Capa, p.Y)).ToArray());
				var exe = c.dibujados.Select(d => d[0].ToString() == "texto"
					? $"texto,{d[1].GetInt32() - c.punto[0]},{d[2].GetInt32() - c.punto[1]},{d[3].GetString()},{d[4]},{d[5]},{d[6]}"
					: $"{d[0]},{d[1].GetInt32() - c.punto[0]},{d[2].GetInt32() - c.punto[1]},{d[3]}");
				Assert.Equal(exe, orden.Select(i => piezas[i].Linea));
			}
			Assert.True(new[] { "barco fuera de la vista", "astillero fuera con barco", "HQ con nombre", "HQ fuera" }.All(v => visto.GetValueOrDefault(v) > 10),
				$"sin ejercer: {string.Join(", ", visto)}");
		}
		sealed record CasoAncla(int tipo, int lado, int[] celda, int[] px, int[] @base);

		// datos/edificio-ancla.json: `vista-capas.py <exe> edificio-ancla --casos 66 --semilla 5`: la base de cada tipo cae en esquina·24 + lado·12 (x) y en el
		// mismo valor menos 0x8001 (y proyectada por el arnés), con el +0x10/+0x12 del objeto en otro punto
		[Fact]
		public void LaBaseSeDibujaEnElCentroDeLaHuellaYNoEnElPxDelObjeto()
		{
			var casos = JsonSerializer.Deserialize<CasoAncla[]>(File.ReadAllText(Path.Combine(System.AppContext.BaseDirectory, "Vista", "datos", "edificio-ancla.json")));
			Assert.True(casos.Select(c => c.tipo).Distinct().Count() >= 10);
			Assert.All(casos, c =>
			{
				Assert.Equal(c.@base[1], VistaEdificio.Ancla(c.celda[0], c.lado));
				Assert.Equal(c.@base[2] + 0x8001, VistaEdificio.Ancla(c.celda[1], c.lado));
			});
		}
	}
}