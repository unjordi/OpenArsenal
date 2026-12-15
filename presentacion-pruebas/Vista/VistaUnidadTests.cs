using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Presentacion.Vista;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Vista
{
	// Unidad sin seleccionar contra el exe: datos/unidad.json (las 20 clases de FUN_0042ca27 / FUN_00471049 / FUN_0041838a) y
	// datos/unidad-propia.json (5, 14, 15–18, 42, 43, con desplazamientos girados por FUN_00405028) los genera `herramientas/vista-capas.py
	// <exe> unidad|unidad-propia`: creadas con su fábrica, con base, rumbos, color, banderas, grupo de control y la opción del contaminado al
	// azar; su vslot 0x14 y el cuadro FUN_004690b8, sprites y textos anotados en orden. Posiciones relativas al primer cuadro del cuerpo
	// (la cámara del arnés no está sembrada); el color del texto es el índice de paleta de 8 bits = rampa + tono.
	public class VistaUnidadTests
	{
		sealed record Caso(int tipo, int @base, int rumbo, int torreta, int torreta2, int recarga, int b6e, int altura, int color,
			uint banderas, int grupo, int contaminado, JsonElement[][] dibujados, int[] rampas, bool enfocada = false, int vida = 0,
			int combustible = 0, int rango = 0, int marcas = 0, int umbral = 0, int[][] partes = null,
			Dictionary<string, int[]> cabeceras = null, int[] limites = null, int[] punto = null, int rumbo_meta = 0, int local = -1, int a_bordo = 0, string nombre = null, int nac = -1, int idx = 0, string[][] listas = null,
			int[] blanco = null, int[] ruta = null, int celda = 0, int[] mundo = null, int[] px = null);

		static Caso[] Casos(string archivo) =>
			JsonSerializer.Deserialize<Caso[]>(File.ReadAllText(Path.Combine(System.AppContext.BaseDirectory, "Vista", "datos", archivo)));

		static void ComoElExe(Caso c, System.Func<int, int, int, bool> enVista = null)
		{
			var capa = OrdenDeDibujo.CapaUnidad(c.tipo);
			var seleccion = (c.banderas & 1) == 0 ? 0 : c.enfocada ? 2 : 1;
			var (sprites, textos) = VistaUnidad.Piezas(c.tipo, capa, 0, 0, c.@base, c.rumbo, c.torreta, c.color, c.banderas, c.grupo,
				c.contaminado != 0, c.torreta2, c.recarga, c.b6e, c.altura, seleccion, null, enVista, c.rumbo_meta, c.nombre);
			// las partes +0x44: Piezas las pone tras el cuerpo; cada una es un objeto aparte de la lista de dibujo (en su capa, por su y)
			var partesVista = (c.partes ?? System.Array.Empty<int[]>()).Select(p => new ParteVista(p[0], p[2], p[3], p[1], p[4])).ToList();
			var conPartes = VistaUnidad.Piezas(c.tipo, capa, 0, 0, c.@base, c.rumbo, c.torreta, c.color, c.banderas, c.grupo,
				c.contaminado != 0, c.torreta2, c.recarga, c.b6e, c.altura, seleccion, partesVista, enVista, c.rumbo_meta, c.nombre).Sprites;
			var i0 = sprites.Count - sprites.Count(s => s.Frame == VistaEdificio.Contaminado && s.Capa != capa);
			var partes = conPartes.Skip(i0).Take(conPartes.Count - sprites.Count)   // las que quedan tras el recorte
				.Select(s => (s.Capa, Linea: (Texto: false, s.Frame.ToString(), s.X, s.Y, Resto: $"{s.Color}"))).ToArray();
			// el cuerpo (capa de la unidad) es UN objeto de la lista; el contaminado y el texto entran después en sus capas
			var cuerpo = sprites.Where(s => s.Capa == capa).Select(s => (Texto: false, s.Frame.ToString(), s.X, s.Y, Resto: $"{s.Color}")).ToArray();
			var extras = sprites.Where(s => s.Capa != capa).Select(s => (s.Capa, Linea: s.Sombra
					? (Texto: false, $"sombra,{s.Frame}", s.X, s.Y, Resto: "")
					: (Texto: false, s.Frame.ToString(), s.X, s.Y, Resto: $"{s.Color}")))
				.Concat(textos.Select(t => (t.Capa, Linea: (Texto: true, t.Texto, t.X, t.Y, Resto: $"{Minimapa.Rampas[Math.Min(t.Color, 8)] + t.Tono},15,{t.Fuente}"))))
				// transporte, aerodeslizador y portaaviones: tras la genérica, el rótulo de los de a bordo (FUN_004669bb), blanco = 0x3988
				.Concat(c.local >= 0 && c.tipo is 25 or 26 or 28 && VistaUnidad.RotuloPortaaviones(0, 0, c.color, c.local, c.banderas, c.a_bordo) is { } r
					? new[] { (Capa: VistaUnidad.RotuloCapa, Linea: (Texto: true, r.Texto, r.X, r.Y, Resto: $"{0x3988},{VistaUnidad.RotuloAlineacion},{VistaUnidad.RotuloFuente}")) }
					: System.Array.Empty<(int Capa, (bool Texto, string, int X, int Y, string Resto) Linea)>()).ToArray();
			// el indicador de selección (DeviceFocus) entra a la capa 5 con la y de la unidad, antes de la etiqueta; con la vida, el combustible y
			// sus máximos de la tabla de unidades (Datos de la unidad: el caso trae los que sembró el generador)
			var foco = new List<(bool Texto, string Q, int X, int Y, string Resto)>();
			if (seleccion != 0)
				Seleccion.Dibujar(new Enfoque(0, 0, c.vida, c.combustible, Motor.Datos.Unidades.VidaMax[c.tipo], Motor.Datos.Unidades.CostoCombustible[c.tipo],
						c.color, c.rango, c.marcas), seleccion == 2, c.contaminado != 0, c.umbral,
					(f, x, y, col) => foco.Add((false, f.ToString(), x, y, $"{col}")),
					(x0, y0, x1, y1, col) => foco.Add((false, "r", x0, y0, $"{x1},{y1},{MarcaSeleccion[col]}")));
			// el cuerpo, las partes y el contaminado entran ordenados por y (FUN_0046fada); el DeviceFocus y los textos con la alta genérica
			// FUN_00468e5d, detrás del último que entró a su lista
			var piezas = new[] { (capa, 0, false) }.Concat(partes.Select(p => (p.Capa, p.Linea.Y, false)))
				.Concat(foco.Count > 0 ? new[] { (Seleccion.Capa, 0, true) } : System.Array.Empty<(int, int, bool)>())
				.Concat(extras.Select(e => (e.Capa, e.Linea.Y, e.Linea.Texto))).ToArray();
			var orden = OrdenDeDibujo.Ordenar(piezas);
			int np = partes.Length, deFoco = foco.Count > 0 ? 1 : 0;
			var remake = orden.SelectMany(i => i == 0 ? cuerpo : i <= np ? new[] { partes[i - 1].Linea }
				: i <= np + deFoco ? foco.ToArray() : new[] { extras[i - 1 - np - deFoco].Linea }).ToArray();
			// los efectos de escape del reactor (FUN_004465bc, con el azar del exe) son del Motor: fuera de la vista
			var exe = c.dibujados.Where(d => d[0].ToString() != "efecto").Select(d => d[0].ToString() switch
			{
				"texto" => (Texto: true, d[3].GetString(), d[1].GetInt32(), d[2].GetInt32(), Resto: $"{d[4]},{d[5]},{d[6]}"),
				"sombra" => (Texto: false, $"sombra,{d[1]}", d[2].GetInt32(), d[3].GetInt32(), Resto: ""),
				"r" => (Texto: false, "r", d[1].GetInt32(), d[2].GetInt32(), Resto: $"{d[3]},{d[4]},{d[5]}"),
				_ => (Texto: false, d[0].ToString(), d[1].GetInt32(), d[2].GetInt32(), Resto: $"{d[3]}"),
			}).ToArray();
			// posiciones relativas al primer dibujo de cada lado (la cámara del arnés no está sembrada)
			string Rel((bool Texto, string Q, int X, int Y, string Resto) d, int x0, int y0)
			{
				var resto = d.Resto;
				if (d.Q == "r")   // rectángulo: la esquina final también es relativa
				{
					var p = resto.Split(',');
					resto = $"{int.Parse(p[0]) - x0},{int.Parse(p[1]) - y0},{p[2]}";
				}

				return $"{(d.Texto ? "texto," : "")}{d.Q},{d.X - x0},{d.Y - y0},{resto}";
			}
			if (c.punto != null)   // con recorte puede faltar el primer dibujo: relativas al punto proyectado de la unidad (el remake la pone en 0, 0)
				Assert.Equal(exe.Select(d => Rel(d, c.punto[0], c.punto[1])), remake.Select(d => Rel(d, 0, 0)));
			else
				Assert.Equal(exe.Select(d => Rel(d, exe[0].Item3, exe[0].Item4)), remake.Select(d => Rel(d, remake[0].X, remake[0].Y)));
		}

		// datos/unidad-recorte.json: `vista-capas.py <exe> unidad-recorte … --casos 300 --semilla 9` (cuerpo, sombra y partes con la vista
		// acotada y cabeceras al azar del cuadro +0x14 y del de la sombra; las demás, las del arnés: 10×10 con el ancla en la esquina)
		/// <summary>Con la vista acotada, la unidad cuyo cuadro no la toca no deja nada (ni partes, ni contaminado, ni etiqueta) salvo su
		/// sombra si esta sí la toca; con el cuerpo visible, cada parte y el aviso entran solo si tocan la vista; igual que el exe.</summary>
		[Fact]
		public void LaUnidadFueraDeLaVistaNoSeEncolaComoEnElExe()
		{
			var casos = Casos("unidad-recorte.json");
			var visto = new Dictionary<string, int>();
			foreach (var c in casos)
			{
				bool EnVista(int f, int x, int y)
				{
					var h = c.cabeceras.TryGetValue(f.ToString(), out var v) ? v : new[] { 10, 10, 0, 0 };
					return VistaEdificio.EnVista((short)h[0], (short)h[1], (short)h[2], (short)h[3], (short)(c.punto[0] + x), (short)(c.punto[1] + y),
						(short)c.limites[0], (short)c.limites[1], (short)c.limites[2], (short)c.limites[3]);
				}
				ComoElExe(c, EnVista);
				var clave = EnVista(c.@base, 0, 0) ? "cuerpo visible" : "cuerpo fuera";
				if (!EnVista(c.@base, 0, 0) && (c.grupo != -1 || c.partes?.Length > 0)) clave = "cuerpo fuera con partes o etiqueta";
				visto[clave] = visto.GetValueOrDefault(clave) + 1;
				if (c.tipo >= 45 && !EnVista(c.@base, 0, 0) && c.dibujados.Any(d => d[0].ToString() == "sombra")) visto["solo la sombra"] = visto.GetValueOrDefault("solo la sombra") + 1;
				var todas = VistaUnidad.Piezas(c.tipo, OrdenDeDibujo.CapaUnidad(c.tipo), 0, 0, c.@base, c.rumbo, c.torreta, c.color, c.banderas, c.grupo,
					c.contaminado != 0, c.torreta2, c.recarga, c.b6e, c.altura, 0, (c.partes ?? System.Array.Empty<int[]>()).Select(p => new ParteVista(p[0], p[2], p[3], p[1], p[4])).ToList()).Sprites.Count;
				var quedan = VistaUnidad.Piezas(c.tipo, OrdenDeDibujo.CapaUnidad(c.tipo), 0, 0, c.@base, c.rumbo, c.torreta, c.color, c.banderas, c.grupo,
					c.contaminado != 0, c.torreta2, c.recarga, c.b6e, c.altura, 0, (c.partes ?? System.Array.Empty<int[]>()).Select(p => new ParteVista(p[0], p[2], p[3], p[1], p[4])).ToList(), EnVista).Sprites.Count;
				if (EnVista(c.@base, 0, 0) && quedan < todas) visto["pieza recortada"] = visto.GetValueOrDefault("pieza recortada") + 1;
			}
			Assert.True(new[] { "cuerpo visible", "cuerpo fuera con partes o etiqueta", "solo la sombra", "pieza recortada" }.All(v => visto.GetValueOrDefault(v) > 5),
				$"sin ejercer: {string.Join(", ", visto)}");
		}

		/// <summary>La unidad seleccionada dibuja la línea roja a su blanco (si no da media vuelta al mundo en pantalla) y su ruta desde su
		/// celda con rellenos y números, en las clases que lo hacen en el exe; la no seleccionada, nada.</summary>
		[Fact]
		public void LaUnidadSeleccionadaDibujaSuLineaAlBlancoYSuRutaComoElExe()
		{
			// datos/unidad-linea.json: `vista-capas.py <exe> unidad-linea --casos 810 --semilla 19` (seleccionadas, todas las clases salvo la
			// V1 Ramp 43, cuyo dibujo lee el objeto enlazado; blanco cercano, lejano o ninguno; ruta de 0–5 celdas; mundo de 64–256 celdas)
			var casos = Casos("unidad-linea.json");
			var cam = new CamaraVista(256 * 24, 256 * 24, 0x7fff, 0x7fff, 0, 0, 0, 0, 0, 0, 0x7fff, 456);
			(int, int) Proyectar(int x, int y)
			{
				var (a, b, _) = Perspectiva.Proyectar(null, false, (short)x, (short)y, cam);
				return (a, b);
			}
			int conLinea = 0, sinLineaPorLejos = 0, conRuta = 0;
			foreach (var c in casos)
			{
				var (ux, uy) = Proyectar(c.px[0], c.px[1]);
				var prims = VistaUnidad.LineaYRuta(c.tipo, true, ux, uy, c.blanco is { } b ? (b[0], b[1]) : null, c.celda, c.ruta, c.color,
					c.mundo[0], c.mundo[1], Proyectar);
				var remake = prims.Select(p => p.Trazo switch
				{
					Trazo.Horizontal => $"h,{p.A},{p.B},{p.C},{c.rampas[p.Color] + p.Tono}",
					Trazo.Vertical => $"v,{p.A},{p.B},{p.C},{c.rampas[p.Color] + p.Tono}",
					Trazo.Linea => $"l,{p.A},{p.B},{p.C},{p.D},{(p.Color == -2 ? 0xc8 : c.rampas[p.Color] + p.Tono)}",
					Trazo.Relleno => $"r,{p.A},{p.B},{p.C},{p.D},{c.rampas[p.Color] + p.Tono}",
					_ => $"t,{p.A},{p.B},{p.Texto}",
				});
				var exe = c.dibujados.Where(d => d[0].ValueKind == JsonValueKind.String && d[0].GetString() is "h" or "v" or "l" or "t"
						|| d[0].ValueKind == JsonValueKind.String && d[0].GetString() == "r" && d[5].GetInt64() < 256)
					.Select(d => string.Join(",", d.Select(e => e.ToString())));
				Assert.Equal(exe, remake);
				if (prims.Any(p => p.Color == -2)) conLinea++;
				else if (c.blanco != null && VistaUnidad.ConLinea(c.tipo)) sinLineaPorLejos++;
				if (prims.Any(p => p.Trazo == Trazo.Relleno)) conRuta++;
			}
			Assert.True(conLinea > 20 && sinLineaPorLejos > 10 && conRuta > 20, $"línea {conLinea}, lejos {sinLineaPorLejos}, ruta {conRuta}");
			// cada clase con su línea y su ruta al alcance: las que la dibujan y las que no (sin ellas, ConRuta/ConLinea no se prueban)
			var ejercidas = casos.Where(c => c.blanco != null && c.ruta.Length > 0).Select(c => c.tipo).ToHashSet();
			Assert.True(Enumerable.Range(0, 55).Where(t => t != 43).All(ejercidas.Contains), $"sin ejercer: {string.Join(",", Enumerable.Range(0, 55).Where(t => t != 43 && !ejercidas.Contains(t)))}");
		}

		/// <summary>La unidad con nombre propio (+0x31 &amp; 0x20) lo lleva en su etiqueta ("nombre " y, con grupo, "nombre  n"), y sin él la
		/// etiqueta es solo el grupo o nada, como en el exe.</summary>
		[Fact]
		public void LaUnidadConNombrePropioLoLlevaEnSuEtiquetaComoElExe()
		{
			// datos/unidad-nombre.json: `vista-capas.py <exe> unidad-nombre --casos 200 --semilla 17` (la mitad con +0x31 & 0x20 y la vslot
			// 0xd0 real, FUN_00454afb, sobre listas sembradas: base del dueño "nac" e índice +0x28 "idx"; grupo de control al azar). El
			// nombre lo da Logica.Unidades.Nombres.Nombre con las mismas listas.
			var casos = Casos("unidad-nombre.json")
				.Select(c => c.listas == null ? c : c with { nombre = new OpenArsenal.Logica.Unidades.Nombres(c.listas.Select(l => ("", l))).Nombre(c.nac, c.idx) })
				.ToArray();
			Assert.True(casos.Count(c => c.nombre != null && c.grupo != -1) > 10 && casos.Count(c => c.nombre != null && c.grupo == -1) > 10
				&& casos.Count(c => c.nombre == null && c.grupo != -1) > 10 && casos.Count(c => c.idx == 0 && c.nombre != null) > 0);
			foreach (var c in casos)
				ComoElExe(c);
		}

		[Fact]
		public void LasClasesComunesDibujanCascoTorretaContaminadoYEtiquetaComoElExe()
		{
			var casos = Casos("unidad.json");
			Assert.NotEmpty(casos);
			Assert.Contains(casos, c => c.dibujados.Any(d => d[0].ToString() == "texto"));
			Assert.Contains(casos, c => c.dibujados.Any(d => d[0].ToString() == $"{VistaEdificio.Contaminado}"));
			Assert.Contains(casos, c => VistaUnidad.ConTorreta(c.tipo) && (c.banderas & 0x8000) != 0);
			foreach (var c in casos)
				ComoElExe(c);
		}

		static readonly Dictionary<ColorSeleccion, int> MarcaSeleccion = new()
		{
			[ColorSeleccion.Verde] = 0x39ac, [ColorSeleccion.Rojo] = 0x3fc8, [ColorSeleccion.Azul] = 0x3cb8,
			[ColorSeleccion.Amarillo] = 0x3990, [ColorSeleccion.Blanco] = 0x3988,
		};

		// datos/unidad-seleccionada.json: `vista-capas.py <exe> unidad-seleccionada … --casos 80 --semilla 9` (las 20 clases comunes
		// seleccionadas, enfocadas la mitad, con vida, combustible, rango, marcas y umbral al azar; sin ruta)
		[Fact]
		public void LaUnidadSeleccionadaLlevaSuIndicadorYBajaLaEtiquetaComoElExe()
		{
			var casos = Casos("unidad-seleccionada.json");
			Assert.NotEmpty(casos);
			Assert.Contains(casos, c => c.enfocada && c.grupo != -1);
			Assert.Contains(casos, c => !c.enfocada && c.grupo != -1);
			Assert.Contains(casos, c => c.dibujados.Any(d => d[0].ToString() == $"{Seleccion.SpriteSecundario}"));
			foreach (var c in casos)
				ComoElExe(c);
		}

		// datos/unidad-partes.json: `vista-capas.py <exe> unidad-partes … --casos 60 --semilla 14` (las 20 clases comunes con 1–3 efectos
		// relativos en su lista +0x44, creados con FUN_00446558)
		[Fact]
		public void LasPartesDeLaUnidadSeDibujanTrasElCuerpoComoElExe()
		{
			var casos = Casos("unidad-partes.json");
			Assert.NotEmpty(casos);
			Assert.Contains(casos, c => c.partes.Any(p => p[0] == OrdenDeDibujo.CapaUnidad(c.tipo) && p[3] < 0));   // misma capa, por encima
			foreach (var c in casos)
				ComoElExe(c);
		}

		// datos/unidad-transporte.json: `vista-capas.py <exe> unidad-transporte … --casos 90 --semilla 15` (25, 26 y 28 con la meta +0x4c en
		// 0/4/8/12, rampa abierta al azar, jugador local al azar y la cuenta de a bordo por gancho)
		/// <summary>El transporte y el aerodeslizador con la rampa abierta la dibujan (cuadro +0x70 sobre base + rumbo + 1) antes del casco, y
		/// los tres llevan el rótulo de los de a bordo si son del jugador local; igual que el exe.</summary>
		[Fact]
		public void ElTransporteDibujaSuRampaYSuRotuloComoElExe()
		{
			var casos = Casos("unidad-transporte.json");
			Assert.NotEmpty(casos);
			Assert.Contains(casos, c => c.tipo is 25 or 28 && (c.banderas >> 24 & 0x40) != 0);
			Assert.Contains(casos, c => c.tipo is 25 or 28 && (c.banderas >> 24 & 0x40) == 0);
			Assert.Contains(casos, c => c.dibujados.Any(d => d[0].ToString() == "texto" && d[3].GetString() == $"{c.a_bordo}"));
			Assert.Contains(casos, c => c.tipo == 26 && c.color != c.local);
			foreach (var c in casos)
				ComoElExe(c);
		}

		[Fact]
		public void LosBarcosYLaKatuchaDibujanComoElExe()
		{
			// cañones en sus tablas por rumbo, el orden invertido con rumbo ≥ 9, el crucero mejorado, y la Katucha con 0 a 3 cohetes según
			// la recarga
			// datos/unidad-barcos.json: `vista-capas.py <exe> unidad-barcos … --casos 64 --semilla 13` (la mitad seleccionados)
			var casos = Casos("unidad-barcos.json");
			Assert.NotEmpty(casos);
			Assert.Contains(casos, c => c.tipo == 23 && (c.banderas & 0x8000) != 0);
			Assert.Contains(casos, c => c.tipo == 23 && (c.banderas & 0x8000) == 0 && (c.banderas & 1) != 0);   // seleccionado sin mejorar
			Assert.Contains(casos, c => c.tipo is >= 22 and <= 24 && c.rumbo >= 9);
			Assert.Contains(casos, c => c.tipo == 41 && c.recarga == 0);
			Assert.Contains(casos, c => c.tipo == 41 && c.recarga is > 85 and < 100);
			foreach (var c in casos)
				ComoElExe(c);
		}

		[Fact]
		public void LosAvionesPosadosDibujanCuerpoYHelicesComoElExe()
		{
			// hélices en cada boca girada antes del cuerpo con rumbo < 8 y después si no; sin hélice el 38; las marcas de la bomba de la
			// Fortress 36 con +0x32 & 8
			var casos = Casos("aviones-posados.json");
			Assert.NotEmpty(casos);
			Assert.Contains(casos, c => c.tipo == 36 && (c.banderas >> 16 & 8) != 0);
			Assert.Contains(casos, c => c.tipo is >= 29 and <= 37 && c.rumbo < 8);
			Assert.Contains(casos, c => c.tipo is >= 29 and <= 37 && c.rumbo >= 8);
			foreach (var c in casos)
				ComoElExe(c);
		}

		[Fact]
		public void LosAvionesEnVueloDibujanSombraCuerpoYMotorComoElExe()
		{
			// sombra en la capa 4 desplazada por la altura, motor (hélice o reactor del jet 54) con alabeo o etapa de despegue, cayendo
			// sin motor, marcas de la Fortress 52
			var casos = Casos("aviones-vuelo.json");
			Assert.NotEmpty(casos);
			Assert.Contains(casos, c => (c.banderas & 0x20000) != 0 && (c.banderas & 0x40000000) == 0);
			Assert.Contains(casos, c => (c.banderas & 0x20000) == 0 && (c.banderas & 0x78000000) != 0 && (c.banderas & 0x40000000) == 0
				&& c.@base - OpenArsenal.Motor.Datos.Unidades.Sprite[c.tipo] >= 0x40);
			Assert.Contains(casos, c => c.tipo == 54 && (c.banderas & 0x40000000) == 0);
			Assert.Contains(casos, c => c.tipo == 52 && (c.banderas >> 16 & 8) != 0);
			Assert.All(casos.Where(c => c.tipo != 54), c => Assert.DoesNotContain(c.dibujados, d => d[0].ToString() == "efecto"));
			foreach (var c in casos)
				ComoElExe(c);
		}

		sealed record Tablas(System.Collections.Generic.Dictionary<string, int[][]> barcos, int[] katucha, int recarga,
			System.Collections.Generic.Dictionary<string, int[]> helices);

		[Fact]
		public void LasTablasDeLosBarcosSonLasDelExe()
		{
			// datos/tablas.json: `vista-capas.py <exe> tablas`
			var t = JsonSerializer.Deserialize<Tablas[]>(File.ReadAllText(Path.Combine(System.AppContext.BaseDirectory, "Vista", "datos", "tablas.json")))[0];
			var exe = t.barcos.OrderBy(k => System.Convert.ToInt32(k.Key, 16)).Select(k => string.Join(";", k.Value.Select(p => $"{p[0]},{p[1]}")));
			Assert.Equal(exe, VistaUnidad.TablasBarcos.Select(tb => string.Join(";", tb.Select(p => $"{p.X},{p.Y}"))));
			Assert.Equal(VistaUnidad.RecargaCompleta, t.recarga);
			Assert.Equal(Enumerable.Range(29, 10).Select(k => string.Join(",", t.helices[$"{k}"])),
				VistaUnidad.Helices.Select(h => string.Join(",", h)));
		}

		[Fact]
		public void LasClasesConBocaGiradaDibujanComoElExe()
		{
			// la DCA con su torreta en la boca, el Toxic con el misil listo, los carros con su carga (el 18 sin ella), la Super Gun y la V1
			// Ramp con su pie y el carro cargado
			var casos = Casos("unidad-propia.json");
			Assert.NotEmpty(casos);
			Assert.Contains(casos, c => c.tipo == 14 && (c.banderas >> 16 & 8) != 0);
			Assert.Contains(casos, c => c.tipo == 43 && (c.banderas >> 16 & 8) != 0);
			Assert.Contains(casos, c => c.tipo == 43 && (c.banderas >> 16 & 8) == 0);
			foreach (var c in casos)
				ComoElExe(c);
		}
	}
}
