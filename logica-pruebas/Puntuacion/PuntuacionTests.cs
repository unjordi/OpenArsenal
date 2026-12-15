using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using System;
using M = OpenArsenal.Logica.Puntuacion.MaquetaDocumento;
using OpenArsenal.Logica.Interfaz;
using OpenArsenal.Logica.Puntuacion;
using Xunit;

namespace OpenArsenal.Logica.Tests
{
	// Banco «Puntuación» (módulo de reglas logica/Puntuacion): carrera, conteo de fin, dificultad, flujo de fin, libro de récords, documentos, perfil .apf, prisión, rangos y zlib. Oráculos: prueba_carrera.py, prueba_conteo_fin.py, prueba_flujo_fin.py, prueba_documento.py, prueba_adf.py (herramientas/cierre-pasos.py --banco modulo-reglas/puntuacion).
	public class PuntuacionTests
	{
		[Fact]
		public void TituloPorReputacion()
		{
			Assert.Equal(0, Carrera.Titulo(-50000));   // Monster (338)
			Assert.Equal(0, Carrera.Titulo(-20000));   // el umbral 0 no se mira: bajo −19999 siempre es 0
			Assert.Equal(1, Carrera.Titulo(-19999));
			Assert.Equal(5, Carrera.Titulo(0));        // Unknown (343)
			Assert.Equal(5, Carrera.Titulo(999));
			Assert.Equal(6, Carrera.Titulo(1000));
			Assert.Equal(10, Carrera.Titulo(50000));   // Hero (348)
		}

		[Fact]
		public void GradoYEstrellas()
		{
			Assert.Equal(0, Carrera.Grado(-30000));
			Assert.Equal(3, Carrera.Grado(0));         // sin grado (texto 0)
			Assert.Equal(4, Carrera.Grado(2000));      // the Scout Pin
			Assert.Equal(667, Carrera.Grados[Carrera.Grado(4999)].Texto);
			Assert.Equal(0, Carrera.Estrellas(1500));  // grados < 4 no dan estrellas
			Assert.Equal(0, Carrera.Estrellas(2000));
			Assert.Equal(2, Carrera.Estrellas(3500));  // (3500 − 2000)·4 / 3000 = 2
			Assert.Equal(3, Carrera.Estrellas(4999));  // 2999·4/3000 = 3 (entero)
			Assert.Equal(11, Carrera.Grado(700000));
			Assert.Equal(1, Carrera.Estrellas(700000)); // (700000 − 500000)·4 / 500000 = 1
		}

		[Fact]
		public void FinDePartida()
		{
			Assert.Equal((4000, 1000, 14000), Carrera.Fin(4000, 600, 0, 10000, false));   // rep 0 + 4000/4
			Assert.Equal((0, -250, 10000), Carrera.Fin(70000, 600, -333, 10000, false));   // 116 pts/s > 100 → 0; −333 + 333/4 = −250 (trunca)
			Assert.Equal(49999, Carrera.Fin(5000, 600, 0, 48000, true).Total);            // tope 49999 con la bandera
			Assert.Equal(-50000, Carrera.Fin(-500000, 0, -50000, 0, false).Reputacion);    // límite; sin tiempo no se anula
			Assert.Equal(10000, Carrera.Fin(-4000, 600, 0, 10000, false).Total);          // negativa no toca el total
		}

		[Fact]
		public void DocumentosDeFinDePartida()
		{
			var e = new Carrera.Estado { Total = 1500, Rango = 0 };
			// 6000 pts en 600 s: grado 5 → citación; total 7500 ≥ 5000 → rango 2 → promoción
			Assert.Equal(new[] { "citation", "promotion" }, Carrera.FinDePartida(e, 6000, 600, "Bastogne", false));
			Assert.Single(e.Citaciones);
			Assert.Equal(2, e.Rango);
			// −6000: grado 1 (Degrade) — amonestación NO suma (solo el grado 2); se anulan 2 citaciones; baja 1 rango (total = umbral 1)
			var docs = Carrera.FinDePartida(e, -6000, 600, "Normo", false);
			Assert.Equal(new[] { "blame", "degrade" }, docs);
			Assert.Empty(e.Citaciones);
			Assert.Equal(1, e.Degradaciones);
			Assert.Equal(1, e.Rango);
			Assert.Equal(Tablas.Umbrales[1], e.Total);
			// grado 3 (0 puntos): ningún documento
			Assert.Empty(Carrera.FinDePartida(new Carrera.Estado(), 0, 600, "x", false));
		}

		[Fact]
		public void TresAmonestacionesDegradanYTresDegradacionesEncarcelan()
		{
			var e = new Carrera.Estado { Total = 20000, Rango = Tablas.RangoDe(20000) };
			Assert.Equal(new[] { "blame" }, Carrera.FinDePartida(e, -3000, 600, "a", false));   // grado 2: amonestación 1
			Assert.Equal(new[] { "blame" }, Carrera.FinDePartida(e, -3000, 600, "a", false));   // 2
			var r = e.Rango;
			var docs = Carrera.FinDePartida(e, -3000, 600, "a", false);                           // 3 → pasa a Degrade: baja 1 rango
			Assert.Equal(new[] { "blame", "degrade" }, docs);
			Assert.Equal(r - 1, e.Rango);
			Assert.Equal(1, e.Degradaciones);
			e.Degradaciones = 2;
			docs = Carrera.FinDePartida(e, -6000, 600, "a", false);                              // grado 1 → degradación 3 → prisión
			Assert.Contains("prison", docs);
			Assert.Equal(1, e.Prisiones);
			// grado 0 (Prison directo) baja 2 rangos y encarcela
			var p = new Carrera.Estado { Total = 20000, Rango = Tablas.RangoDe(20000) };
			Assert.Equal(new[] { "blame", "degrade", "prison" }, Carrera.FinDePartida(p, -30000, 600, "a", false));
			Assert.Equal(Tablas.RangoDe(20000) - 2, p.Rango);
		}

		[Fact]
		public void FechaLiberacionComoFUN_004651b3()
		{
			// tm_mday, tm_mon (0–11) y tm_year − 1900 de la hora local + días
			Assert.Equal(((byte)10, (byte)9, (byte)126), Carrera.FechaLiberacion(new DateTime(2026, 10, 7, 17, 0, 0), 3, TimeSpan.Zero));
			Assert.Equal(((byte)2, (byte)0, (byte)127), Carrera.FechaLiberacion(new DateTime(2026, 12, 30, 23, 59, 0), 3, TimeSpan.Zero));
			Assert.Equal(((byte)1, (byte)2, (byte)124), Carrera.FechaLiberacion(new DateTime(2024, 2, 27, 8, 0, 0), 3, TimeSpan.Zero));  // bisiesto
			// FUN_00471844: tope en 0x7ffffffe s (año 2038)
			Assert.Equal(((byte)19, (byte)0, (byte)138), Carrera.FechaLiberacion(new DateTime(2038, 1, 18, 0, 0, 0), 3, TimeSpan.Zero));
			// el tope vale sobre el instante: en UTC−6 el 18 a las 21:14 locales
			Assert.Equal(((byte)18, (byte)0, (byte)138), Carrera.FechaLiberacion(new DateTime(2038, 1, 18, 0, 0, 0), 3, TimeSpan.FromHours(-6)));
		}

		[Fact]
		public void PrisionAnotaLaFechaDeSalidaYViajaEnElPerfil()
		{
			var e = new Carrera.Estado { Total = 20000, Rango = Tablas.RangoDe(20000) };
			Carrera.FinDePartida(e, -30000, 600, "a", false, new DateTime(2026, 10, 7, 12, 0, 0));
			Assert.Equal(((byte)10, (byte)9, (byte)126), e.Liberacion);
			var sin = new Carrera.Estado { Total = 20000, Rango = Tablas.RangoDe(20000) };
			Carrera.FinDePartida(sin, 6000, 600, "a", false, new DateTime(2026, 10, 7, 12, 0, 0));
			Assert.Equal(default, sin.Liberacion);   // sin prisión no se toca
			var apf = new PerfilApf();
			apf.DesdeEstado(e);
			Assert.Equal(new byte[] { 0, 0, 0, 10, 9, 126 }, apf.DiploFecha);
			Assert.Equal(e.Liberacion, PerfilApf.Leer(apf.Escribir()).AEstado().Liberacion);
		}

		[Fact]
		public void EtiquetasComoLaTabla0x4c3fb8()
		{
			Assert.Equal(0, Documento.Id(""));                         // {} = fin del documento
			Assert.Equal(Documento.Desconocida, Documento.Id("x"));
			Assert.Equal(7, Documento.Id("txt"));
			Assert.Equal(13, Documento.Id("name"));
			Assert.Equal(17, Documento.Id("citation"));
			Assert.Equal(31, Documento.Id("blup"));
		}

		// FUN_0045d6ed: anota el premio SOLO si no hay ya una citación del mismo grado y el mismo texto.
		[Fact]
		public void Anotar_InsertaAlFrenteConElUmbralDelGrado()
		{
			var e = new Carrera.Estado();
			e.Citaciones.Add((999, 10, "vieja"));

			Assert.True(Carrera.Anotar(e, 5, 0, "Berlin"));
			Assert.Equal(2, e.Citaciones.Count);
			Assert.Equal((Carrera.Grados[5].Umbral, 0, "Berlin"), e.Citaciones[0]);  // al FRENTE
			Assert.Equal(5, Carrera.Grado(e.Citaciones[0].Puntos));                   // su grado se relee igual
		}

		[Fact]
		public void Anotar_NoDuplicaElMismoGradoYTexto()
		{
			var e = new Carrera.Estado();
			Assert.True(Carrera.Anotar(e, 6, 0, "Paris"));
			Assert.False(Carrera.Anotar(e, 6, 0, "Paris"));   // mismo grado y mismo texto → no se repite
			Assert.Single(e.Citaciones);

			Assert.True(Carrera.Anotar(e, 6, 0, "Roma"));     // mismo grado, OTRO texto → sí entra
			Assert.True(Carrera.Anotar(e, 7, 0, "Paris"));    // otro grado, mismo texto → sí entra
			Assert.Equal(3, e.Citaciones.Count);
		}

		[Fact]
		public void Anotar_RechazaGradoFueraDeLaTabla()
		{
			var e = new Carrera.Estado();
			Assert.False(Carrera.Anotar(e, -1, 0, "x"));
			Assert.False(Carrera.Anotar(e, Carrera.Grados.Length, 0, "x"));
			Assert.Empty(e.Citaciones);
		}

		// FUN_0045dffe: el formato de fecha depende del idioma (tabla 0x4c2804 del exe: 0 eng · 1 fra · 2 ger).
		[Theory]
		[InlineData(Carrera.Idioma.Frances, "%i %s %i")]
		[InlineData(Carrera.Idioma.Aleman, "%i. %s %i")]
		[InlineData(Carrera.Idioma.Ingles, "%s %i, %i")]
		public void FormatoFecha_PorIdioma(Carrera.Idioma idioma, string esperado)
			=> Assert.Equal(esperado, Carrera.FormatoFecha(idioma));

		[Fact]
		public void Fecha_RespetaElOrdenDeCadaIdioma()
		{
			Assert.Equal("October 3, 1944", Carrera.Fecha(Carrera.Idioma.Ingles, 3, "October", 1944));
			Assert.Equal("3 octobre 1944", Carrera.Fecha(Carrera.Idioma.Frances, 3, "octobre", 1944));
			Assert.Equal("3. Oktober 1944", Carrera.Fecha(Carrera.Idioma.Aleman, 3, "Oktober", 1944));
		}

		// Tabla 0x4c3e68 del exe V2.0D (12 registros de 8 bytes: umbral int32, ícono u16, texto u16).
		[Fact]
		public void TablaDeGradosComoElExe()
		{
			var exe = new (int, int, int)[]
			{
				(-20000, 50, 757), (-9999, 51, 756), (-4999, 52, 755), (-1999, 0, 0), (2000, 54, 667), (5000, 55, 668),
				(10000, 56, 669), (20000, 57, 670), (50000, 58, 671), (100000, 59, 898), (200000, 60, 899), (500000, 61, 900),
			};
			Assert.Equal(exe, Carrera.Grados);
		}
	

		[Fact]
		public void SuavizadoAceleraYFrena()
		{
			// desde 0 con mucho por recorrer: 1, 2, 4, 6, 8…
			var v = 0; var r = 5000;
			var pasos = new System.Collections.Generic.List<int>();
			while (r != 0 && pasos.Count < 200) { v = Suavizado.Paso(Suavizado.Conteo, r, v); r -= v; pasos.Add(v); }
			Assert.Equal(new[] { 1, 2, 4, 6, 8 }, pasos.Take(5));
			Assert.Equal(0, r);                      // llega exacto
			Assert.True(pasos.Max() <= 500);
			Assert.Equal(1, Suavizado.Paso(Suavizado.Conteo, 1, 0));
			Assert.Equal(-1, Suavizado.Paso(Suavizado.Conteo, -3, 0));
			Assert.Equal(4, Suavizado.Frenar(Suavizado.Conteo, 6));  // sin distancia: baja un escalón
		}

		// datos/conteo-fin.json lo vuelca `VOLCAR=logica-pruebas/datos/conteo-fin.json diferencial/prueba_conteo_fin.py <exe> 30 3`: el
		// ScorePanel del exe con eventos al azar del campamento j (cat, subtipo, nivel, víctima y el valor de la tabla del exe que lee
		// FUN_00462683), su resumen FUN_00463ad6 (orden y nivel medio) y el estado de cada tick FUN_00463f16 en que cambia (fase, espera,
		// total, bono, paso, contadores, saltar y las filas con sus sub-líneas). Aquí se arma igual que Partida.Conteo: puntos con
		// Tablas.Escalar(nivel, Tablas.Puntos(cat, valor)), bono del ganador (PantallaFin.CuentaComoGanador) o −pendiente al local.
		[Fact]
		public void ElConteoDeFinEsComoElDelExe()
		{
			using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(System.AppContext.BaseDirectory, "datos", "conteo-fin.json")));
			var casos = doc.RootElement.EnumerateArray().ToList();
			Assert.NotEmpty(casos);
			int fundidas = 0, ganador = 0, abortado = 0, saltar = 0, entrenador = 0, bono = 0, ticks = 0;
			foreach (var c in casos)
			{
				int j = c.GetProperty("j").GetInt32(), pend = c.GetProperty("pendiente").GetInt32(), terr = c.GetProperty("territorios").GetInt32();
				bool esLocal = c.GetProperty("esLocal").GetBoolean(), ent = c.GetProperty("entrenador").GetBoolean();
				var ev = c.GetProperty("eventos").EnumerateArray().Select(e => e.EnumerateArray().Select(x => x.GetInt32()).ToArray())
					.Select(e => new ConteoFin.Entrada(e[0], e[1], e[3], Tablas.Escalar(e[2], Tablas.Puntos(e[0], e[4])), e[2])).ToList();
				var orden = ConteoFin.Ordenar(ev, j);
				Assert.Equal(Enteros(c.GetProperty("resumen")), orden.Select(e => new[] { e.Cat, e.Sub, e.Victima, e.Puntos, e.Nivel }).ToList());
				var nivel = ConteoFin.NivelMedio(ev, ent && esLocal);
				Assert.Equal(c.GetProperty("nivel").GetInt32(), nivel);
				var cuenta = PantallaFin.CuentaComoGanador(c.GetProperty("gano").GetBoolean(), esLocal, c.GetProperty("opcion").GetBoolean());
				var b = cuenta ? Tablas.Escalar(nivel, terr) : esLocal ? -pend : 0;
				var conteo = new ConteoFin(orden, j, () => b);
				var cambios = c.GetProperty("cambios").EnumerateArray().ToDictionary(x => x[0].GetInt32());
				int salto = c.GetProperty("saltar").GetInt32(), n = c.GetProperty("ticks").GetInt32();
				JsonElement ultimo = default;
				for (var t = 0; t < n; t++)
				{
					if (t == salto)
						conteo.Saltar = true;
					conteo.Tick();
					if (cambios.TryGetValue(t, out var e))
						ultimo = e;
					var esperado = Enumerable.Range(1, 10).Select(i => ultimo[i].GetInt32()).ToArray();
					Assert.Equal(esperado, new[] { conteo.Fase, conteo.Espera, conteo.Total, conteo.Bono, conteo.PasoBono, conteo.UnidadesDestruidas,
						conteo.UnidadesPerdidas, conteo.EdificiosDestruidos, conteo.EdificiosPerdidos, conteo.Saltar ? 1 : 0 });
					Assert.Equal(Filas(ultimo[11]), conteo.Filas.Select(f => $"{f.Cat},{f.Sub}:" + string.Join(";", f.Lineas.Select(l =>
						$"{l.Victima},{l.Puntos},{string.Join(".", l.Marcas)}"))).ToList());
					ticks++;
				}

				fundidas += conteo.Filas.Any(f => f.Lineas.Any(l => l.Marcas.Count > 1)) ? 1 : 0;
				ganador += cuenta ? 1 : 0;
				abortado += !cuenta && esLocal && pend != 0 ? 1 : 0;
				saltar += salto >= 0 ? 1 : 0;
				entrenador += ent && esLocal ? 1 : 0;
				bono += b != 0 && conteo.Terminado ? 1 : 0;
			}

			// cada rama del conteo tiene casos: filas fundidas, bono del ganador, −pendiente del local, saltar, nivel del entrenador
			Assert.True(fundidas > 5 && ganador > 5 && abortado > 0 && saltar > 5 && entrenador > 0 && bono > 0 && ticks > 1000,
				$"{fundidas} {ganador} {abortado} {saltar} {entrenador} {bono} {ticks}");
		}

		static List<int[]> Enteros(JsonElement e) => e.EnumerateArray().Select(x => x.EnumerateArray().Select(y => y.GetInt32()).ToArray()).ToList();

		static List<string> Filas(JsonElement filas) => filas.EnumerateArray().Select(f => $"{f[0].GetInt32()},{f[1].GetInt32()}:" +
			string.Join(";", f[2].EnumerateArray().Select(l => $"{l[0].GetInt32()},{l[1].GetInt32()},{string.Join(".", l[2].EnumerateArray().Select(m => m.GetInt32()))}"))).ToList();
	

		[Fact]
		public void NivelesPorFuerzaContraLosEnemigos()
		{
			// 0 y 1 en guerra; 2 en paz con todos
			bool Guerra(int a, int b) => (a == 0 && b == 1) || (a == 1 && b == 0);
			var n = Dificultad.Niveles(new[] { 100, 400, 50 }, Guerra);
			// razón: 0 → 101·100/401 = 25 · 1 → 401·100/101 = 397 · 2 → 51·100/1 = 5100
			// índice: 0 → (1+397)·100/26 = 1530 → 6 · 1 → (1+25)·100/398 = 6 → 0 · 2 → 1·100/5101 = 0 → 0
			Assert.Equal(new[] { 6, 0, 0 }, n);
			Assert.Equal(new[] { 0, 0 }, Dificultad.Niveles(new[] { 0, 0 }, (a, b) => false));
		}
	

		// FUN_004655e1: el total suma en 32 bits con signo y FUN_00471e20 toma el mínimo con el tope: desborda a negativo
		[Fact]
		public void ElTotalDeLaCarreraDesbordaComoElExe()
		{
			Assert.Equal(-2147478719, Carrera.Fin(4945, 0, 755, 0x7ffffff0, false).Total);
			Assert.Equal(49999, Carrera.Fin(4945, 0, 755, 49000, true).Total);
		}

		static byte[] Contenido(string firma, params (byte Grado, uint Puntos)[] citas)
		{
			var ms = new MemoryStream();
			var w = new BinaryWriter(ms);
			w.Write((ushort)0x77);                                   // la marca no se mira
			w.Write(PerfilApf.Campo(firma, 12));
			w.Write(new byte[30 + 20 + 20 + 30 + 6 + 4 + 4 + 6 + 6 + 4]);
			w.Write((ushort)0); w.Write((ushort)citas.Length);
			foreach (var (g, p) in citas)
			{
				w.Write(g); w.Write((byte)0); w.Write(p); w.Write(new byte[18]);
			}
			w.Write((ushort)0); w.Write((ushort)0);
			return ms.ToArray();
		}

		// FUN_0045d321: firma anterior a "ARSENAL 2.6" = citaciones (grado, ·, puntos): con grado > 8 los puntos son el umbral del grado y los
		// segundos 0; FUN_0045cfe8 escribe siempre la firma "ARSENAL2.D"
		[Fact]
		public void ElPerfilViejoLeeSusCitacionesPorGrado()
		{
			var p = PerfilApf.Leer(PerfilApf.Envolver("x.apf", 0, Contenido("ARSENAL 2.5", (10, 777), (8, 777))));
			Assert.Equal(new uint[] { 200000, 777 }, p.Citaciones.Select(c => c.Puntos));
			Assert.All(p.Citaciones, c => Assert.Equal(0u, c.Segundos));
			Assert.Equal("ARSENAL2.D", PerfilApf.Texto(p.Contenido().Skip(2).Take(12).ToArray()));
			var nueva = PerfilApf.Leer(PerfilApf.Envolver("x.apf", 0, Contenido("ARSENAL 2.6")));
			Assert.Empty(nueva.Citaciones);
		}

		// FUN_00464449: cada valor se topa en 99 y se copia hasta lo que quede del tope; un literal sin lugar corta
		[Fact]
		public void LaSustitucionRespetaElTopeComoElExe()
		{
			var d = new MaquetaDocumento.Datos { Rango = new string('x', 120) };
			Assert.Equal("ab" + new string('x', 47) + "c", MaquetaDocumento.Sustituir("ab{rank}cd", d, 50));
			Assert.Equal("ab" + new string('x', 99) + "cd", MaquetaDocumento.Sustituir("ab{rank}cd", d, 500));
			Assert.Equal("{bld0}x{bld0}", MaquetaDocumento.Sustituir("{bld}x}", d, 500));
		}

		// FUN_0045d777 al cargar un perfil: las citaciones de más de 100 puntos por segundo se quitan, su suma (32 bits sin signo, envuelve)
		// se resta del total y el perfil se graba solo si esa suma no es 0; sin nada que quitar, ni resta ni graba
		[Fact]
		public void LaPurgaSumaEnTreintaYDosBits()
		{
			var e = new Carrera.Estado { Total = 0x7fffffff, Rango = 20 };
			for (var k = 0; k < 3; k++)
				e.Citaciones.Add((0x7f000000, 1, "x"));
			var q = e.Purgar(Tablas.RangoDe);
			Assert.Equal(3, q.Count);
			Assert.Equal(0x7fffffff - 0x7d000000, e.Total);
			Assert.True(Carrera.Estado.Graba(q));

			var f = new Carrera.Estado { Total = 1000, Rango = 3 };   // 0x7fffffff + 0x7fffff00 + 0x101 = 2³²: suma 0, quita pero no graba
			f.Citaciones.Add((0x7fffffff, 1, "a"));
			f.Citaciones.Add((0x7fffff00, 1, "b"));
			f.Citaciones.Add((0x101, 1, "d"));
			f.Citaciones.Add((50, 1, "c"));
			var r = f.Purgar(Tablas.RangoDe);
			Assert.Equal(0, f.Citaciones.Count(c => c.Ciudad != "c"));
			Assert.False(Carrera.Estado.Graba(r));
			Assert.Equal(1000, f.Total);

			var g = new Carrera.Estado { Total = 1000, Rango = 3 };
			g.Citaciones.Add((50, 1, "c"));
			Assert.False(Carrera.Estado.Graba(g.Purgar(Tablas.RangoDe)));
			Assert.Single(g.Citaciones);
		}
	

		[Fact]
		public void DestinoYPantallasDelFin()
		{
			Assert.Equal(DestinoFin.SalirDelJuego, FlujoFin.Destino(true, true, true));      // FUN_0046542b: salir manda
			Assert.Equal(DestinoFin.SalaDeRed, FlujoFin.Destino(false, true, true));
			Assert.Equal(DestinoFin.Campania, FlujoFin.Destino(false, false, true));
			Assert.Equal(DestinoFin.MenuPrincipal, FlujoFin.Destino(false, false, false));
			Assert.False(FlujoFin.AbreLibro(-1));                                           // DAT_004c3b40 = −1: sin libro
			Assert.True(FlujoFin.AbreLibro(0));
			Assert.True(FlujoFin.OfreceReiniciar(false, false, true));                       // FUN_0040872d
			Assert.False(FlujoFin.OfreceReiniciar(true, false, true));
			Assert.False(FlujoFin.OfreceReiniciar(false, true, true));
			Assert.False(FlujoFin.OfreceReiniciar(false, false, false));
			Assert.True(PantallaFin.CuentaComoGanador(true, true, false));    // FUN_0046399c
			Assert.False(PantallaFin.CuentaComoGanador(true, true, true));    // local con la opción DAT_004ca120 & 8
			Assert.True(PantallaFin.CuentaComoGanador(true, false, true));
			Assert.False(PantallaFin.CuentaComoGanador(false, false, false));
		}

		// pasos medidos en el exe (diferencial/prueba_flujo_fin.py); códigos en FlujoFin
		[Fact]
		public void PasosDelFinComoElExe()
		{
			Assert.Equal(new[] { 1 }, FlujoFin.Inicio(new[] { 0, -236, 0, 0, 0, 0, 0, 0 }));   // FUN_00465757: también con puntos negativos
			Assert.Equal(new[] { 2 }, FlujoFin.Inicio(new int[8]));
			Assert.Equal(new[] { 3, 4, 9 }, FlujoFin.Salida(true, true, false, false, 0));       // FUN_0046542b: con puesto, el libro antes del destino
			Assert.Equal(new[] { 4, 6 }, FlujoFin.Salida(false, false, true, true, -1));
			Assert.Equal(new[] { 17, 18, 4 }, FlujoFin.Campania(true, false, 3, false, false, false));   // FUN_004410fc: sin .asf no copia
			Assert.Equal(new[] { 14, 15 }, FlujoFin.Campania(true, false, 1, true, false, true));       // sin siguiente: a la sala sin grabar
			Assert.Equal(new[] { 13 }, FlujoFin.Campania(false, true, 0, false, false, false));
			Assert.Empty(FlujoFin.Tecla(0x105, true, 0xf));                                     // FUN_004414b6
			Assert.Equal(new[] { 27 }, FlujoFin.Tecla(0x104, false, 4));
			Assert.Equal(new[] { 20, 4, 21, 22, 23 }, FlujoFin.EmpezarDeCampania(false));          // FUN_004410d8
		}
	

		static LibroRecords.Entrada E(uint puntos, byte marca = 0) => new LibroRecords.Entrada { Puntos = puntos, B1 = marca };

		[Fact]
		public void Alta_DescendenteYElNuevoDelanteDeLosEmpates()
		{
			var l = new LibroRecords();
			Assert.Equal(0, l.Alta(E(50)));
			Assert.Equal(1, l.Alta(E(30)));
			Assert.Equal(0, l.Alta(E(80)));
			Assert.Equal(1, l.Alta(E(50, marca: 9)));   // empata con el 50 viejo: queda delante
			Assert.Equal(new uint[] { 80, 50, 50, 30 }, l.Entradas.Select(x => x.Puntos).ToArray());
			Assert.Equal(9, l.Entradas[1].B1);
		}

		[Fact]
		public void Alta_PuestoMayorA99EsMenosUno()
		{
			var l = new LibroRecords();
			for (var k = 0; k < 100; k++) l.Alta(E(1000));
			Assert.Equal(-1, l.Alta(E(5)));   // 100 lo superan → puesto 100 > 99
			Assert.Equal(99, new LibroRecords { }.Pipe(x => { for (var k = 0; k < 99; k++) x.Alta(E(1000)); return x.Alta(E(5)); }));
		}

		[Fact]
		public void Formato_IdaYVuelta_YTopeDeCienAlEscribir()
		{
			var l = new LibroRecords();
			var a = E(7, 1); a.Nombre[0] = (byte)'A'; a.Nombre[19] = 0x55; a.Ciudad[17] = 0x66; a.B2 = 2; a.B3 = 3; a.B4 = 4;
			l.Alta(a);
			var b = l.Escribir();
			Assert.Equal(2 + 46, b.Length);
			var q = LibroRecords.Leer(b);
			var x = q.Entradas.Single();
			Assert.Equal((7u, 1, 2, 3, 4, (byte)'A', 0x55, 0x66), (x.Puntos, (int)x.B1, (int)x.B2, (int)x.B3, (int)x.B4, x.Nombre[0], (int)x.Nombre[19], (int)x.Ciudad[17]));
			for (var k = 0; k < 120; k++) l.Alta(E(1));
			Assert.Equal(100, LibroRecords.Leer(l.Escribir()).Entradas.Count);
			Assert.Empty(LibroRecords.Leer(null).Entradas);
		}

		// FUN_00465a84 compara los puntajes con signo: en el libro por defecto (que trae negativos) un −100 entra en el puesto 7, debajo del
		// 2250 y encima del −15447
		[Fact]
		public void AltaConPuntajeNegativoComparaConSigno()
		{
			var l = LibroRecords.Predeterminado();
			Assert.Equal(7, l.Alta(E(unchecked((uint)-100))));
			Assert.Equal(new[] { 2250, -100, -15447 }, l.Entradas.Skip(6).Take(3).Select(x => (int)x.Puntos).ToArray());
		}

		[Fact]
		public void EntradaDelAlta()
		{
			var e = LibroRecords.Crear("Joe Hazar", 7, 3, "Dallas", 9, 2, 12345);
			Assert.Equal((7, 3, 9, 2, 12345u), ((int)e.B1, (int)e.B2, (int)e.B3, (int)e.B4, e.Puntos));
			Assert.Equal("Joe Hazar", System.Text.Encoding.Latin1.GetString(e.Nombre).TrimEnd('\0'));
			Assert.Equal("Dallas", System.Text.Encoding.Latin1.GetString(e.Ciudad).TrimEnd('\0'));
			Assert.Equal(19, LibroRecords.Crear(new string('x', 40), 0, 0, null, 0, 0, 0).Nombre.Count(b => b == (byte)'x'));
		}
	

		sealed class Fijas : M.IMedidas
		{
			public int Ancho(int fuente, string p) => p.Length * (fuente == 10 ? 6 : 5);
			public int Alto(int fuente) => fuente == 10 ? 12 : 10;
			public int Espacio(int fuente) => 5;
		}

		static readonly M.Datos D = new M.Datos { Rango = "Captain", Nombre = "Tomas", Nacion = "Normo", Fecha = "1/1/2026", Citacion = "Hero Star" };

		static M.Resultado Todo(string s, int ancho = 100) => M.Maquetar(s, 0, 0, ancho, int.MaxValue, new Fijas(), D);

		[Fact]
		public void SustituyeTextoYReemiteLasDemas()
		{
			Assert.Equal("Promotion: {bld0}Captain{txt0} x {signature3}", M.Sustituir("Promotion: {bld}{rank}{txt} x {signature3}", D));
			Assert.Equal("a Normo b", M.Sustituir("a {align} b{}resto", D));  // {} corta
		}

		[Fact]
		public void PalabrasEspaciosYAjusteDeLinea()
		{
			// "aaaa" 20 + espacio 5; "bbbbbbbbbbbbbbbbbb" (90) no cabe en 100 desde x = 25 → baja de renglón
			var r = Todo("aaaa bbbbbbbbbbbbbbbbbb cc");
			var t = r.Ops.Where(o => o.Tipo == M.Tipo.Texto).ToList();
			Assert.Equal((0, 0), (t[0].X, t[0].Y));
			Assert.Equal((0, 10), (t[1].X, t[1].Y));
			Assert.Equal((0, 20), (t[2].X, t[2].Y));   // x = 90 + 5 y "cc" no cabe → otro renglón (la palabra larga no se corta)
			Assert.False(r.Corto);
		}

		[Fact]
		public void CrTabOffsetYFuentes()
		{
			var r = Todo("{offset20}uno\r\ndos\t{bld}tres{txt}", 200);
			var t = r.Ops.Where(o => o.Tipo == M.Tipo.Texto).ToList();
			Assert.Equal((20, 0, 0xb), (t[0].X, t[0].Y, t[0].Fuente));
			Assert.Equal((20, 10), (t[1].X, t[1].Y));         // CR vuelve al margen del offset; el LF solo separa
			Assert.Equal((20 + 15 + 5 + 40, 10, 10), (t[2].X, t[2].Y, t[2].Fuente));  // tab = +40, bld = fuente 10
			var b = Todo("{offset20}uno\r\ndos\t{bld}tres{txt}").Ops[2];
			Assert.Equal((20, 22), (b.X, b.Y));  // sin lugar: baja el alto de la fuente ACTUAL (bld = 12)
		}

		[Fact]
		public void CentraElRestoDelRenglon()
		{
			var r = Todo("{center}abcd\r\nx");
			Assert.Equal((100 - 25) / 2, r.Ops[0].X);  // lo que ocupa "abcd" + su espacio
			Assert.Equal(0, r.Ops[1].X);
		}

		[Fact]
		public void MaquinaDeEscribirConPausa()
		{
			var r = M.Maquetar("ab cd", 0, 0, 100, 3, new Fijas(), D);
			Assert.True(r.Corto);
			Assert.Equal(new[] { "ab", "c" }, r.Ops.Select(o => o.Texto));
			var p = M.Maquetar("ab{pause}cd", 0, 0, 100, 2, new Fijas(), D);
			Assert.True(p.PidePausa);
			var q = new M.Maquina { Visibles = 2 };
			q.Tick(true);
			Assert.Equal(M.Pausa - 1, q.Espera);
			for (var k = 0; k < M.Pausa - 2; k++) q.Tick(false);
			Assert.Equal(2, q.Visibles);
			q.Tick(false);
			Assert.Equal(3, q.Visibles);  // pasa la pausa (que cuenta como un carácter)
			var s = M.Maquetar("ab{pause}cd", 0, 0, 100, 3, new Fijas(), D);
			Assert.False(s.PidePausa);
			Assert.Equal(new[] { "ab" }, s.Ops.Select(o => o.Texto));
		}

		[Fact]
		public void ImagenesEnLaPluma()
		{
			var d = new M.Datos { Cinta = 5, Estrellas = 2, Grado = 7, NacionIndice = 1 };
			var r = M.Maquetar("ab {stamp}{signature3}{medal}", 0, 0, 100, int.MaxValue, new Fijas(), d);
			var im = r.Ops.Where(o => o.Tipo == M.Tipo.Imagen).ToList();
			Assert.Equal(new[] { 75, 206, 5, 70, 57 }, im.Select(o => o.Frame));
			Assert.All(im, o => Assert.Equal(15, o.X));
		}
	
		[Fact]
		public void CintaYGalon()
		{
			Assert.Equal(('o' * 2 + 'n' * 3 + 't' * 4) % 50, M.Cinta("Mont"));
			Assert.Equal(0, M.Cinta("M"));
			Assert.Equal(72, M.Galon(0));
			Assert.Equal(72 + 17, M.Galon(20));
		}

		// El opcode "award" de la plantilla anota el premio en el estado de carrera y reemite su etiqueta para la pasada 2.
		[Fact]
		public void Sustituir_AwardAnotaElPremioYReemiteLaEtiqueta()
		{
			var e = new Carrera.Estado();
			var d = new M.Datos { Nombre = "Ernesto", Ciudad = "Paris", Grado = 9, Carrera = e };
			var salida = M.Sustituir("A{award5}B", d);

			Assert.Equal("A{award5}B", salida);                                  // la etiqueta se reemite tal cual
			Assert.Single(e.Citaciones);
			// FUN_00464449 → FUN_0045d6ed(número de la etiqueta, 0, ciudad del local)
			Assert.Equal((Carrera.Grados[5].Umbral, 0, "Paris"), e.Citaciones[0]);

			M.Sustituir("A{award5}B", d);                                        // segunda vez: mismo grado y texto → no duplica
			Assert.Single(e.Citaciones);
		}

		[Fact]
		public void Sustituir_SinEstadoDeCarreraNoAnota()
		{
			var d = new M.Datos { Nombre = "Ernesto", Grado = 5 };               // Carrera = null
			Assert.Equal("A{award1}B", M.Sustituir("A{award1}B", d));            // no truena ni anota
		}
	

		// perfiles reales del original (datos personales → submódulo privado recursos/V2/perfiles). Se buscan subiendo desde el binario:
		// un worktree vive dentro del repo principal, así que también los encuentra.
		static string Perfiles()
		{
			for (var d = new DirectoryInfo(System.AppContext.BaseDirectory); d != null; d = d.Parent)
			{
				var p = Path.Combine(d.FullName, "recursos", "V2", "perfiles");
				if (Directory.Exists(p) && Directory.GetFiles(p, "*.apf").Length > 0)
					return p;
			}

			return null;
		}

		// sin los perfiles reales (submódulo privado) la prueba sale como omitida, no en rojo
		sealed class ConPerfilesFact : FactAttribute
		{
			public ConPerfilesFact()
			{
				if (Perfiles() == null)
					Skip = "sin los perfiles reales de recursos/V2/perfiles (submódulo privado)";
			}
		}

		[ConPerfilesFact]
		public void PerfilesRealesIdaYVueltaByteAByte()
		{
			var dir = Perfiles();
			var n = 0;
			foreach (var f in Directory.GetFiles(dir, "*.apf"))
			{
				var d = File.ReadAllBytes(f);
				var p = PerfilApf.Leer(d);
				Assert.Equal(Path.GetFileName(f), PerfilApf.Texto(p.Archivo));
				Assert.Equal(PerfilApf.Desenvolver(d).Contenido, p.Contenido());   // contenido exacto
				Assert.Equal(d, p.Escribir());                                      // archivo exacto (zlib nivel 6)
				// pasar por el estado del remake y volver tampoco pierde nada
				var q = PerfilApf.Leer(d);
				q.DesdeEstado(q.AEstado());
				Assert.Equal(d, q.Escribir());
				n++;
			}

			Assert.Equal(3, n);
		}

		[ConPerfilesFact]
		public void PerfilDeErnest()
		{
			var dir = Perfiles();
			var p = PerfilApf.Leer(File.ReadAllBytes(Path.Combine(dir, "ernest00.apf")));
			Assert.Equal("ARSENAL2.D", PerfilApf.Texto(p.Firma));
			Assert.InRange(p.Rango, 0, 20);
			var e = p.AEstado();
			Assert.Equal(p.Rango, e.Rango);
			Assert.Equal((int)p.Total, e.Total);
			Assert.Equal(p.Citaciones.Count, e.Citaciones.Count);
		}

		[Fact]
		public void PerfilNuevoSinArchivos()
		{
			var p = new PerfilApf { Archivo = PerfilApf.Campo("ana00.apf", 30), Jugador = PerfilApf.Campo("ana", 20) };
			var e = new Carrera.Estado { Rango = 3, Total = 1234, Reputacion = -50, Amonestaciones = 1, Prisiones = 2 };
			e.Citaciones.Add((500, 60, "Arnhem"));
			p.DesdeEstado(e);
			p.Veteranos.Add((9, 2, 1, 77));
			var bytes = p.Escribir();
			var (nombre, _, _) = PerfilApf.Desenvolver(bytes);
			Assert.Equal("ana00.apf", nombre);
			var q = PerfilApf.Leer(bytes);
			var f = q.AEstado();
			Assert.Equal((3, 1234, -50, 1, 0, 2), (f.Rango, f.Total, f.Reputacion, f.Amonestaciones, f.Degradaciones, f.Prisiones));
			Assert.Equal((500, 60, "Arnhem"), f.Citaciones.Single());
			Assert.Equal((9, 2, 1, 77), ((int)q.Veteranos[0].Tipo, (int)q.Veteranos[0].NivelOf, (int)q.Veteranos[0].NivelDef, (int)q.Veteranos[0].Nombre));
			Assert.Equal(bytes, q.Escribir());
		}

		[Fact]
		public void Veteranos_ElLectorLosApilaAlFinalEnElOrdenDelArchivo()
		{
			// FUN_004651f3: al leer el perfil, cada veterano se enlaza al FINAL de la lista DAT_004d40cc, así que la lista
			// queda en el ORDEN DEL ARCHIVO. Se prueba por el lector (Leer) y no sobre un List suelto: si Leer los
			// insertara al principio, el viaje Escribir → Leer los devolvería invertidos y esta prueba fallaría.
			var p = new PerfilApf();
			p.Veteranos.Add((1, 10, 20, 0x0001));
			p.Veteranos.Add((2, 30, 40, 0x0002));
			p.Veteranos.Add((3, 50, 60, 0x0003));

			var q = PerfilApf.Leer(p.Escribir());

			Assert.Equal(new (byte, byte, byte, ushort)[] { (1, 10, 20, 1), (2, 30, 40, 2), (3, 50, 60, 3) }, q.Veteranos);
		}

		[Fact]
		public void NombreDePerfilNuevo()
		{
			// FUN_0045d2a1 (diferencial/prueba_documento.py, sección perfil nuevo): el número es la cuenta de "<jugador>??.apf"
			Assert.Equal("ana02.apf", PerfilApf.NombreNuevo("ana", p => p == "ana??.apf" ? 2 : -1));
			Assert.Equal("abcdefghijklmnopqrstuvw00.apf", PerfilApf.NombreNuevo("abcdefghijklmnopqrstuvwxyz", p => p == "abcdefghijklmnopqrstuvw??.apf" ? 100 : -1));
			Assert.Equal("ana99.apf", PerfilApf.NombreNuevo("ana", _ => 99));
		}

		[Fact]
		public void RechazaLoQueNoEsPerfil()
		{
			Assert.Throws<InvalidDataException>(() => PerfilApf.Leer(new byte[] { 1, 2, 3 }));
		}
	

		static PerfilApf ConFecha(byte dia, byte mes, byte anio)
		{
			var p = PerfilApf.Inicial();
			p.DiploFecha[3] = dia; p.DiploFecha[4] = mes; p.DiploFecha[5] = anio;
			return p;
		}

		static void Con(int ahora, int zona, Action prueba)
		{
			var (a, z) = (Prision.Ahora, Prision.Zona);
			Prision.Ahora = () => ahora; Prision.Zona = () => zona;
			try { prueba(); }
			finally { (Prision.Ahora, Prision.Zona) = (a, z); }
		}

		[Fact]
		public void ElPerfilSigueEnPrisionHastaSuFechaDeLiberacion()
		{
			// instante 1577836800 s (año 2020, 00:00 UTC); el huso es el de UTC
			Con(1577836800, 0, () =>
			{
				Assert.True(Prision.EnPrision(ConFecha(1, 0, 121)), "liberación el 1-ene-2021: aún preso");
				Assert.False(Prision.EnPrision(ConFecha(1, 0, 119)), "liberación el 1-ene-2019: ya libre");
			});
		}

		[Fact]
		public void UnPerfilSinFechaDeLiberacionNoEstaEnPrision()
		{
			Con(1577836800, 0, () => Assert.False(Prision.EnPrision(PerfilApf.Inicial())));
		}

		[Fact]
		public void LaHoraLocalDependeDelHuso()
		{
			// liberación a las 00:00 locales del primer día de 2020: en UTC−6 (zona = 21600 s al oeste) son las 06:00 UTC
			var p = ConFecha(1, 0, 120);
			Con(1577836800 + 5 * 3600, 21600, () => Assert.True(Prision.EnPrision(p), "las 05:00 UTC aún son 31-dic en UTC−6"));
			Con(1577836800 + 7 * 3600, 21600, () => Assert.False(Prision.EnPrision(p), "las 07:00 UTC ya son 1-ene en UTC−6"));
		}
	

		[Fact]
		public void PuntosEscalaYRango()
		{
			Assert.Equal(-40, Tablas.Puntos(2, 40));
			Assert.Equal(2000, Tablas.Puntos(10, 0));
			Assert.Equal(-500, Tablas.Puntos(9, 50));
			Assert.Equal(200, Tablas.Escalar(4, 100));
			Assert.Equal(-50, Tablas.Escalar(4, -100));   // pérdida invertida
			Assert.Equal(-10, Tablas.Escalar(7, -100));   // entrenador no invierte
			Assert.Equal(0, Tablas.RangoDe(1999));
			Assert.Equal(1, Tablas.RangoDe(2000));
			Assert.Equal(20, Tablas.RangoDe(int.MaxValue));
		}
	

		[Fact]
		public void PuestoUnoEsElMasFuerteYEmpataGanaElDeIndiceMenor()
		{
			var p = Dificultad.Puestos(new[] { 50, 200, 50, 0, 0, 0, 0, 10 });   // FUN_00410ff6
			Assert.Equal(1, p[1]);                                                 // 200
			Assert.Equal(2, p[0]);                                                 // 50, índice menor que el 2
			Assert.Equal(3, p[2]);
			Assert.Equal(4, p[7]);
			Assert.Equal(5, p[3]);                                                 // los tres en 0: 3 < 4 < 5
			Assert.Equal(8, p[6]);
		}

		[Fact]
		public void PurgarQuitaLasTramposasYRestaDelTotal()
		{
			var e = new Carrera.Estado { Total = 50000, Rango = 9 };
			e.Citaciones.Add((30000, 100, "Normo"));      // 300 pts/s → trampa (FUN_0045d75b: > 100)
			e.Citaciones.Add((5000, 100, "Bastogne"));    // 50 pts/s → se queda
			e.Citaciones.Add((10000, 0, "X"));            // sin tiempo: no se juzga
			var q = e.Purgar(t => t / 10000);
			Assert.Single(q);
			Assert.Equal(20000, e.Total);
			Assert.Equal(2, e.Rango);                      // recalculado con el total nuevo
			Assert.Equal(2, e.Citaciones.Count);

			var f = new Carrera.Estado { Total = 1000, Rango = 7 };
			f.Citaciones.Add((30000, 10, "Y"));
			f.Purgar(t => t);
			Assert.Equal(0, f.Total);                      // no baja de 0
			Assert.Equal(0, f.Rango);

			var g = new Carrera.Estado { Total = 1000, Rango = 7 };
			g.Citaciones.Add((500, 100, "Z"));
			g.Purgar(t => 99);
			Assert.Equal(7, g.Rango);                      // nada que quitar: el rango no se toca
		}
	

		static byte[] Generar(int n, int tipo, int semilla)
		{
			var o = new byte[n];
			long x = semilla;
			for (var i = 0; i < n; i++)
			{
				x = (x * 1103515245 + 12345) & 0x7fffffff;
				var r = (int)(x >> 16) & 0xff;
				o[i] = tipo switch { 0 => (byte)r, 1 => (byte)"ARSENL \n"[r & 7], _ => (byte)(r > 16 ? i % 37 : r) };
			}

			return o;
		}

		[Theory]
		[InlineData(0, 0, "aca503def43dc086a5aaa5c3d6f86bcbbc2aa6a80007ddea4a81bce2b376fceb")]
		[InlineData(1, 0, "a16cdc0f333c461ed5feb669a828a847cff00ed16378d255caa2eabcf4575cca")]
		[InlineData(1, 1, "c43c4cb2b9e6ceb7a0fb8306623b910cc62fe5d765dc46f0eda79446baac4903")]
		[InlineData(1, 2, "bfd38e0d4937d7dcdabca6cd1bd39052f1ec3de43a06922920053d44e6234cef")]
		[InlineData(2, 0, "589e5d3b8ecc008d2cd2271d3e5d0f04e4b0414ba3fbe815df8a6732c0743a71")]
		[InlineData(2, 1, "8bec2549d04dc0cfdb146c0c8e504640544efed6ef59f3b6d4b95c06f8d362d8")]
		[InlineData(2, 2, "dc6b74951d6764359839e8a0b736ee39c69f0e39601ac42feb868994e2f5965e")]
		[InlineData(3, 0, "85f57dc4932869a3e16c53ad3a6825a2f6547a21930dd4d2b8543cb114f7ad09")]
		[InlineData(3, 1, "ec2be91a80b29c1a1c7093bad7285395aea1afbd6951c5883c1c7e3a1a5703b4")]
		[InlineData(3, 2, "4b7057ad87dcf4f72964e277c68777491c488e5a1aa4157a714ead4475cb23c6")]
		[InlineData(10, 0, "296b704cf00ca41dea6de9ff9b32d3d7801965b23de3029465401b3a7b5721d2")]
		[InlineData(10, 1, "55da9742a3a25c061916d605f56bcfdde428cc1af1db8e8699801b2784dc3055")]
		[InlineData(10, 2, "5907d5fd851647c52b3b8d18c483c5ba5e4b632f78a37cd9b6a282cbad34f253")]
		[InlineData(100, 0, "e78f925159e5a52e6963d4aa814a28c3d66d1d54576af3f5868bf5a0f418a694")]
		[InlineData(100, 1, "d72640ea9881a1bf20123a8a56375b3b007ead5577fbfd6897f2cd42cd1acc23")]
		[InlineData(100, 2, "d464ded97c5a4622852e65729feb1ae023fc66b9d603e7adec6df6b76fac5fc0")]
		[InlineData(1000, 0, "774671c13b391b5904d5a48c2068082f8cbc5e0d2352812cd5d1534c40c1c07d")]
		[InlineData(1000, 1, "cd433332cc16682b79c802d2bfaef27f6af73ca4b2376fa5bf09da6bb52fab7d")]
		[InlineData(1000, 2, "a2d467cba860c536b466286645ae280a08158e7919df9d975883100eda3975ed")]
		[InlineData(5000, 0, "771044d8d6726b18732338015296bce39a98bb80d619e48532c7e25ebbd35650")]
		[InlineData(5000, 1, "0d50781de4d1832d7715fb36e8ac52a9939ccc549ae86429a72c62a6b257661f")]
		[InlineData(5000, 2, "08c486314751fc5f4151bd653e48fd461bff0b1e504ce01a303855eff611a00a")]
		[InlineData(20000, 0, "a85d7905e03375946d43626182ada38dfa1a724c1ebf46e48d2e803f117dc57e")]
		[InlineData(20000, 1, "39d7c9a4e0271d3df05ef8aa9d19a841f6b962f91ff7695d8b921f47e994e4e5")]
		[InlineData(20000, 2, "69b79bf3eca2780ccd80272fe121bb75e7739a5d68bf1363d8bfc216c71a2d5e")]
		[InlineData(60000, 0, "b95a4e27e3e240f50ce9b343c28752cf2062cbc6ebf4f62caf0cab58cbb959a3")]
		[InlineData(60000, 1, "7fb2b68396c66737559428e82b9070a017d43f1a54a48ab26edd46473585bde4")]
		[InlineData(60000, 2, "6194b1f7cbf9ed81228197540193ead73e7b9e982df6fabde62c4759c3160d33")]
		public void ComprimeComoLaZlibClasica(int n, int tipo, string sha256)
		{
			var z = ZlibClasico.Comprimir(Generar(n, tipo, n * 7 + tipo));
			Assert.Equal(sha256, System.Convert.ToHexString(SHA256.HashData(z)).ToLowerInvariant());
		}
	
	}

	static class PipeExt { public static R Pipe<T, R>(this T x, System.Func<T, R> f) => f(x); }
}
