using System.Collections.Generic;
using System.Linq;
using OpenArsenal.Motor.Unidades;

namespace OpenArsenal.Motor
{
	public sealed partial class Partida
	{
		/// <summary>0x284 de la plataforma y la mina (FUN_0040a55c): partes, huella ocupada, regalo, territorio y máscara (como al crearse).</summary>
		void Activar(Edificio ed)
		{
			int n = ed.Huella;
			if (ed.Objeto is Quieto qo)
				edificioDeObjeto[qo] = ed;   // el ocupante de sus celdas lo encuentra FUN_0040aa46 aunque aún no esté en la lista de edificios (el exe lo inserta después de la 0x284)
			ed.CrearPartes();          // 0x298
			OcuparHuella(ed);          // 0x288
			Regalo(ed);                // 0x29c
			ReinundarTerritorio(ed);   // 0x2a4
			var mascara = Datos.Edificios.Mascara(ed.Tipo, ed.Variante);
			for (var j = 0; j < n; j++)
				for (var i = 0; i < n; i++)
					if (mascara[j * n + i] != 0)
						Mundo.PonerCelda(ed.X + i, ed.Y + j, Mundo.Celda(ed.X + i, ed.Y + j) | 0x100);
			MarcarHuella(ed, false);
		}

		/// <summary>La plataforma o la mina en FUN_0043d5f3: se desmonta (0x32c) y, si cabe (0x2c4), se activa (0x284); si no, sale del juego (0x248).</summary>
		public void DesmontarYActivar(Edificio b)
		{
			Desmontar(b);
			if (CabeEn(Mundo, b.Tipo, b.X, b.Y))
				Activar(b);
			else
			{
				b.Banderas |= 4;   // 0x248 = FUN_00455ff5
				if (!Cola.Contains(b))
					Cola.Add(b);
			}
		}

		/// <summary>Solo el primer recorrido de FUN_0043d5f3 sobre las plataformas y minas, para las pruebas diferenciales.</summary>
		public void DesmontarYActivarTodos()
		{
			foreach (var b in Edificios.Where(e => e.Tipo is 11 or 12).ToList())
				DesmontarYActivar(b);
		}

		/// <summary>Cuatro pasadas de FUN_004329fc sobre todo el mapa (la parte de FUN_0043d5f3 tras la foto).</summary>
		public void BajarTodo()
		{
			for (var pasada = 0; pasada < 4; pasada++)
				for (var y = 0; y < Mundo.Alto; y++)
					for (var x = 0; x < Mundo.Ancho; x++)
						BajarTerreno(x, y);
		}

		/// <summary>FUN_0043d32f: el bit erosionable de cada celda del mapa (FUN_00432823).</summary>
		public void MarcarErosion()
		{
			terreno ??= new Logica.Terreno.TerrenoMutable(new MapaMundo(Mundo));
			for (var y = 0; y < Mundo.Alto; y++)
				for (var x = 0; x < Mundo.Ancho; x++)
					terreno.Marcar(x, y);
		}

		/// <summary>FUN_0043d5f3: el cierre del generador sobre el mapa entero. Los edificios con 0x60 verdadero (tipos 0–12): los territoriales
		/// liberan su huella; la plataforma y la mina se desmontan (0x32c) y si caben (0x2c4) se activan (0x284), si no salen del juego (0x248).
		/// Luego la erosión de todo el mapa, la foto de los bits 0x5ff, cuatro pasadas de bajar el terreno, el bit 0x800 en los tiles 0x8f y
		/// limpio en el resto, la foto repuesta y, de los que quedaron, los que caben ocupan su huella y los demás se destruyen sin explotar.</summary>
		public void RestaurarMapa()
		{
			terreno ??= new Logica.Terreno.TerrenoMutable(new MapaMundo(Mundo));
			int w = Mundo.Ancho, h = Mundo.Alto;
			var resto = new List<Edificio>();
			foreach (var b in Edificios.Where(e => e.Tipo <= 12).ToList())
			{
				if (b.Tipo <= 10)
				{
					MarcarHuella(b, true);
					resto.Add(b);
					continue;
				}

				DesmontarYActivar(b);
			}

			MarcarErosion();
			var foto = new ushort[w * h];
			for (var i = 0; i < foto.Length; i++)
				foto[i] = (ushort)(Mundo.Celda(i % w, i / w) & 0x5ff);   // FUN_00430f6a sobre una rejilla en 0
			BajarTodo();
			for (var y = 0; y < h; y++)
				for (var x = 0; x < w; x++)
				{
					var c = Mundo.Celda(x, y);
					Mundo.PonerCelda(x, y, (c & 0xff) == 0x8f ? c | 0x800 : c & 0xf7ff);
				}

			for (var i = 0; i < foto.Length; i++)
			{
				var c = Mundo.Celda(i % w, i / w);
				Mundo.PonerCelda(i % w, i / w, foto[i] | c & ~0x5ff);
			}

			foreach (var b in resto)
				if (Cabe(b))
					MarcarHuella(b, false);
				else
					Destruir(b, false);
		}

		/// <summary>FUN_004373b0 y FUN_004371de sobre el mapa de la partida: las costas a costa recta y el muelle de cada astillero (tipo 3, de
		/// atrás hacia adelante en la lista de edificios, como los reúne FUN_00435dbe).</summary>
		public void MuellesDeAstilleros()
		{
			var r = new Generador.RejillasMundo(Mundo);
			Generador.Muelles.ConvertirCostas(r);
			Generador.Muelles.MuellesDeAstilleros(r, Edificios.Where(e => e.Tipo == 3).Reverse().Select(e => (e.PuntoAgua(Mundo), e.Entrada(Mundo))).ToList());   // FUN_00435dbe arma su lista con FUN_0045c8a3 (inserta antes del cursor): queda al revés
		}

		bool[] muelleZona;   // el byte +4 del elemento de cada zona (FUN_00436fef): índice = número de zona, 0 = el elemento de relleno

		/// <summary>FUN_0043716d con la capa de zonas de la partida; guarda el resultado de cada zona para FUN_00431f56.</summary>
		public void AsignarMuellesDeZonas() =>
			muelleZona = Generador.Muelles.AsignarMuelles(new Generador.RejillasMundo(Mundo), Mundo.Zonas.Lista);

		/// <summary>FUN_00431f56: la zona de la celda ya tiene muelle o mide al menos 0x191 (el elemento de la zona 0 no cumple ninguna).</summary>
		bool ZonaAceptaRefineria(int x, int y)
		{
			var id = Mundo.Zonas.De(x, y);
			if (id == 0 || id > Mundo.Zonas.Lista.Count)
				return false;
			return (muelleZona != null && muelleZona[id]) || Mundo.Zonas.Lista[id - 1].Tamano >= 0x191;
		}

		/// <summary>FUN_0043642b(cuántas, plataforma, radio): refinerías junto a una plataforma. Recorre por capas (hasta radio − 1) las celdas de agua de
		/// barco o costa desde su punto de agua sin atravesar la costa; en cada una prueba una refinería de sonda en la celda o dos más arriba y a la
		/// izquierda (0x2c4) y que su zona la acepte (FUN_00431f56); salta la celda si una de la misma zona ya colocada tiene ruta hasta ella (costo &lt; 0x28);
		/// si no la coloca (0x284, bit 0x4000 de zonas, al final de la lista de edificios). Si la primera vuelta no coloca ninguna repite una vez con
		/// el radio doble y una colocada de menos por hacer.</summary>
		public void RefineriasCerca(Edificio plataforma, int cuantas, int radio)
		{
			int w = Mundo.Ancho, h = Mundo.Alto;
			Edificio anterior = null;
			var colocadas = 0;
			while (true)
			{
				var c0 = plataforma.PuntoAgua(Mundo);
				var visto = new bool[256 * 256];
				var cola = new List<(int X, int Y)> { (c0 & 0xff, c0 >> 8) };
				visto[(c0 >> 8) * 256 + (c0 & 0xff)] = true;
				var sig = 0;
				for (var capa = 1; capa < radio; capa++)
				{
					var limite = cola.Count;
					while (sig < limite)
					{
						var (x, y) = cola[sig++];
						var padreCosta = Generador.Muelles.EsCosta(Mundo.Celda(x, y) & 0xff);
						foreach (var (dx, dy) in new[] { (0, -1), (1, 0), (0, 1), (-1, 0), (1, -1), (1, 1), (-1, 1), (-1, -1) })
						{
							int nx = (x + dx + w) % w, ny = (y + dy + h) % h;
							if (visto[ny * 256 + nx]) continue;
							var t = Mundo.Celda(nx, ny) & 0xff;
							if (!padreCosta && (Mundo.PasableTile(0x13, t) || Generador.Muelles.EsCosta(t)))
							{
								visto[ny * 256 + nx] = true;
								cola.Add((nx, ny));
							}
						}

						var (sx, sy) = Mundo.Envolver(x, y);
						var cabe = Cabe(5, sx, sy);
						if (!cabe)
						{
							(sx, sy) = Mundo.Envolver(x - 2, y - 2);
							cabe = Cabe(5, sx, sy);   // la 0x2c4 envuelve la esquina (FUN_00431164) también en la segunda prueba
						}

						if (!cabe || !ZonaAceptaRefineria(sx, sy))
							continue;
						var variante = Logica.Construccion.Colocacion.Variante(new MapaColocacion(Mundo), sx, sy, Datos.Edificios.Huella[5]);
						var sonda = new Edificio(5, sx, sy) { Variante = variante, Dueno = 255, DuenoOriginal = 255 };
						if (anterior != null && Mundo.Zonas.Misma(sx, sy, anterior.X, anterior.Y)
							&& Mundo.CostoRuta(0, sonda.Entrada(Mundo), anterior.Entrada(Mundo), 0x28, out _))
							continue;
						sonda.Objeto = new Quieto { Id = 0, EsUnidad = false, Dueno = 255, Tipo = 5 };
						Activar(sonda);
						sonda.MarcarZonas(Mundo, 0x4000);
						Edificios.Add(sonda);
						anterior = sonda;
						colocadas++;
						if (colocadas >= cuantas)
							return;
					}
				}

				if (colocadas != 0)
					return;
				colocadas = 1;
				radio <<= 1;
			}
		}

		/// <summary>FUN_004373b0: las costas a costa recta (el generador la corre antes de FUN_004372fb en el botón de rehacer; FUN_004372fb no la incluye).</summary>
		public void ConvertirCostas() => Generador.Muelles.ConvertirCostas(new Generador.RejillasMundo(Mundo));

		/// <summary>La parte de FUN_004372fb sobre las plataformas: FUN_0043716d y FUN_0043642b(2, plataforma, 0x10) en cada una (tipo 0xb, de atrás
		/// hacia adelante en la lista).</summary>
		public void RefineriasDePlataformas()
		{
			AsignarMuellesDeZonas();
			foreach (var p in Edificios.Where(e => e.Tipo == 11).Reverse().ToList())
				RefineriasCerca(p, 2, 0x10);
		}

		/// <summary>FUN_00435c1e(celda, radio, FUN_00435cb8): cuántas celdas de agua de barco (DAT_004c8c58) alcanza el relleno desde la celda (ella
		/// incluida, vecinos 1–8) en <paramref name="radio"/> capas.</summary>
		int CeldasDeAgua(int celda, int radio)
		{
			int w = Mundo.Ancho, h = Mundo.Alto;
			var visto = new bool[256 * 256];
			var cola = new List<(int X, int Y)> { (celda & 0xff, celda >> 8) };
			visto[(celda >> 8) * 256 + (celda & 0xff)] = true;
			var sig = 0;
			for (var capa = 1; capa <= radio; capa++)
			{
				var limite = cola.Count;
				while (sig < limite)
				{
					var (x, y) = cola[sig++];
					foreach (var (dx, dy) in new[] { (0, -1), (1, 0), (0, 1), (-1, 0), (1, -1), (1, 1), (-1, 1), (-1, -1) })
					{
						int nx = (x + dx + w) % w, ny = (y + dy + h) % h;
						if (!visto[ny * 256 + nx] && Mundo.PasableTile(0x13, Mundo.Celda(nx, ny) & 0xff))
						{
							visto[ny * 256 + nx] = true;
							cola.Add((nx, ny));
						}
					}
				}
			}

			return cola.Count;
		}

		/// <summary>FUN_00436751(refinería, radio, cercanía): el astillero de una refinería. Recorre por capas (hasta radio − 1) las celdas por donde pasa el
		/// bulldozer desde su entrada; en cada una prueba un astillero de sonda en la celda o tres más arriba y a la izquierda (0x2c4) con los alrededores
		/// libres (0x338), ruta de barco desde su punto de agua al de la refinería (costo &lt; 2·radio) y ningún astillero sin dueño con ruta de barco a
		/// menos de <paramref name="cercania"/>. Se queda con la de menos celdas de agua a 4 pasos (y más de 4 a 1 paso) y ahí crea el astillero real
		/// (FUN_00409c73(3, 0xff, 0xff)) con el bit 0x2000 en zonas.</summary>
		public void AstilleroCerca(Edificio refineria, int radio, int cercania)
		{
			int w = Mundo.Ancho, h = Mundo.Alto;
			var entrada = refineria.Entrada(Mundo);
			var visto = new bool[256 * 256];
			var cola = new List<(int X, int Y)> { (entrada & 0xff, entrada >> 8) };
			visto[(entrada >> 8) * 256 + (entrada & 0xff)] = true;
			var sig = 0;
			var mejor = 0x7fff;
			(int X, int Y) donde = (0, 0);
			for (var capa = 1; capa < radio; capa++)
			{
				var limite = cola.Count;
				while (sig < limite)
				{
					var (x, y) = cola[sig++];
					foreach (var (dx, dy) in new[] { (0, -1), (1, 0), (0, 1), (-1, 0), (1, -1), (1, 1), (-1, 1), (-1, -1) })
					{
						int nx = (x + dx + w) % w, ny = (y + dy + h) % h;
						if (!visto[ny * 256 + nx] && Mundo.PasableTile(0, Mundo.Celda(nx, ny) & 0xff))
						{
							visto[ny * 256 + nx] = true;
							cola.Add((nx, ny));
						}
					}

					var (sx, sy) = Mundo.Envolver(x, y);
					var cabe = Cabe(3, sx, sy);
					if (!cabe)
					{
						(sx, sy) = Mundo.Envolver(x - 3, y - 3);
						cabe = Cabe(3, sx, sy);
					}

					if (!cabe)
						continue;
					var sonda = new Edificio(3, sx, sy) { Variante = Logica.Construccion.Colocacion.Variante(new MapaColocacion(Mundo), sx, sy, Datos.Edificios.Huella[3]) };
					if (!sonda.AlrededoresLibres(Mundo))
						continue;
					var agua = sonda.PuntoAgua(Mundo);
					if (!Mundo.CostoRuta(0x13, agua, refineria.PuntoAgua(Mundo), radio << 1, out _))
						continue;
					if (Edificios.Any(e => e.Tipo == 3 && e.Dueno == 255 && Mundo.CostoRuta(0x13, agua, e.PuntoAgua(Mundo), cercania, out _)))
						continue;
					var d = CeldasDeAgua(agua, 4);
					if (d < mejor && CeldasDeAgua(agua, 1) > 4)
					{
						mejor = d;
						donde = (sx, sy);
					}
				}
			}

			if (mejor < 0x7fff)
				CrearEdificio(3, 0xff, 0xff, donde.X, donde.Y).MarcarZonas(Mundo, 0x2000);
		}

		/// <summary>FUN_0043597f: limpia la partida al terminar el generador: cada unidad de la lista de tierra muere sin explotar (0x244(0)), se vacía la cola de bajas, cada
		/// objeto de la lista de edificios con 0x58 falso (los tipos 0–10 y los campamentos y grupos de la IA, 13 y 14; la plataforma y la mina, 11 y 12, no) se destruye
		/// sin explotar (0x244(0)) y se vacía la cola otra vez.</summary>
		public void LimpiarGenerador()
		{
			foreach (var o in Tierra.Distinct().ToArray())   // DAT_004c8d0c recorre la lista de TIERRA (DAT_004c8d08), no las de vuelo ni sumergidos
			{
				var u = o is Quieto q ? CuerpoDe(q) : UnidadDe(o);
				if (u != null)
					Morir(u, false, o is not Quieto);   // la reserva de una unidad del archivo que no corre (+0x5c del exe) queda marcada: solo las que corren la sueltan
			}

			ProcesarCola();
			foreach (var e in Edificios.Where(e => e.Tipo <= 10 || e.Tipo is 13 or 14).ToArray())
				DestruirSinExplotar(e);   // 13 y 14: FUN_0042674c → 0x248 (salen del juego)
			ProcesarCola();
		}

		/// <summary>FUN_004393f4: el generador de campamentos de la pantalla del generador sobre esta partida (<see cref="Generador.PlanificadorCampamento.GenerarCampamentos"/>):
		/// costas (<see cref="RefineriasYAstilleros"/>), capas de costes y zonas, territorio (FUN_0040a9d0 con 6 anillos), cuatro pasadas de búsqueda, extensiones y cierre.
		/// <paramref name="puntos"/> = DAT_004ca26c (el punto de cada campamento, celda x | y &lt;&lt; 8); <paramref name="radio"/> = DAT_004c9860 (24 al empezar);
		/// <paramref name="nivel"/> = DAT_004bbe70 (2). Devuelve los campamentos hallados (DAT_004ca11c).</summary>
		public int GenerarCampamentosDelGenerador(int nivel, int radio, int[] puntos)
		{
			var n = Mundo.Ancho * Mundo.Alto;
			var coste = new byte[n];
			var sitios = new Generador.SitiosEdificio(Mundo, (x, y) => Territorio.Capa(x, y) & 0xff, coste) { Coste2 = new sbyte[n] };
			sitios.UsarLista(ListaGlobal);
			for (var k = 0; k < 8; k++)
			{
				sitios.PuntosCampamento[k] = puntos[k];
				sitios.EntradaBase[k] = -1;
			}

			try
			{
				var hallados = Generador.PlanificadorCampamento.GenerarCampamentos(Mundo, sitios, nivel, radio, RefineriasYAstilleros, () => RepartirTerritorio(6),
				pp =>
				{
					pp.ActivarEdificio = ActivarEdificio;
					pp.ActivarEdificioIdPrimero = e_ => ActivarEdificio(e_, true);
					pp.ActivarSinId = ActivarSinId;
					pp.DesmontarEdificio = DesmontarEdificio;
				}, _ => { });
				AsignarCiudades(Mundo.Clima, hallados);   // FUN_004113df al empezar las pasadas y FUN_00411482 por campamento: el exe sortea la lista de ciudades y una por campamento con el rand() del CRT
				return hallados;
			}
			finally
			{
				(CosteGenerador, Coste2Generador) = (coste, sitios.Coste2);   // DAT_004ca1cc / DAT_004ca1d0 quedan para FUN_00434567
			}
		}

		/// <summary>FUN_004372fb: refinerías junto a las plataformas, astillero junto a cada refinería (tipo 5, de atrás
		/// hacia adelante, las nuevas incluidas) y el muelle de cada astillero.</summary>
		public void RefineriasYAstilleros()
		{
			RefineriasDePlataformas();
			foreach (var r in Edificios.Where(e => e.Tipo == 5).Reverse().ToList())
				AstilleroCerca(r, 0x19, 0x14);
			Generador.Muelles.MuellesDeAstilleros(new Generador.RejillasMundo(Mundo),
				Edificios.Where(e => e.Tipo == 3).Reverse().Select(e => (e.PuntoAgua(Mundo), e.Entrada(Mundo))).ToList());
			MarcarZonasMinas();
			LimpiarGenerador();
		}

		/// <summary>FUN_00435ecd: hasta 16 minas sin dueño (FUN_00409c73(12, 0xff, 0xff)). En cada vuelta (umbral 0x30, que baja de 8 en 8 hasta 0x20 cuando no
		/// hay candidata) recorre las esquinas de la mina (x −4…, y +4…): la mina cabe (0x2c4 de su sonda, que fija la esquina de la sonda aunque no quepa), una
		/// fundición cabría en alguna de las cuatro esquinas de al lado, ninguna otra mina sin dueño con ruta de costo menor que el umbral desde su entrada
		/// (FUN_00435b41), y puntúa con las celdas de mina que alcanza el relleno de 4 anillos desde la entrada (FUN_00435c1e con FUN_00435d0b); se queda con la
		/// de mayor puntuación (la primera en el recorrido de filas).</summary>
		public void MinasDelGenerador()
		{
			int w = Mundo.Ancho, h = Mundo.Alto, umbral = 0x30, quedan = 0x10;
			while (umbral >= 0x20)
			{
				var mejor = 0;
				int mx = 0, my = 0;
				if (h >= 1)
				{
					for (var y = -4; ; y++)
					{
						if (w >= 1)
							for (var x = 4; ; x++)
							{
								var (sx, sy) = Mundo.Envolver(x - 4, y + 4);
								var sonda = new Edificio(12, sx, sy);
								var cabe = CabeEn(Mundo, 12, x - 4, y + 4)
									&& (CabeEn(Mundo, 2, x - 8, y) || CabeEn(Mundo, 2, x, y + 8) || CabeEn(Mundo, 2, x - 8, y + 8) || CabeEn(Mundo, 2, x, y));
								if (cabe)
								{
									var entrada = sonda.Entrada(Mundo);
									var puntos = Generador.RellenoExe.Contar(w, h, entrada & 0xff, entrada >> 8, 4, (cx, cy) => Generador.Capas.TileDeMina(Mundo, cx, cy));
									if (mejor < (short)puntos
										&& !Edificios.Any(e => e.Tipo == 12 && e.Dueno == 0xff && Mundo.CostoRuta(0, entrada, e.Entrada(Mundo), umbral, out _)))
									{
										mx = x - 4;
										my = y + 4;
										mejor = puntos;
									}
								}

								if (!(x - 3 < w))
									break;
							}

						if (!(y + 5 < h))
							break;
					}
				}

				if (mejor < 1)
				{
					umbral -= 8;
				}
				else
				{
					CrearEdificio(12, 0xff, 0xff, mx, my);
					quedan--;
				}

				if (quedan == 0)
					return;
			}
		}

		/// <summary>FUN_0040a9d0(anillos): cada edificio territorial (tipos 0–10, en el orden de la lista global) reclama su huella y el reparto se extiende
		/// <paramref name="anillos"/> anillos SOBRE el territorio que ya hay (medido contra el exe: no se reinicia).</summary>
		public void RepartirTerritorio(int anillos)
		{
			Territorio.Reinundar(Edificios.Where(e => e.Tipo <= 10).Select(e => (e.Dueno, e.X, e.Y, e.Huella)), anillos,
				(x, y) => Logica.Terreno.TerrenoMutable.Banda(Mundo.Celda(x, y) & 0xff));
		}

		/// <summary>vslot 0x284 del edificio sin asignarle id (FUN_0040a55c; crea su objeto y la 0x284 con el territorio propio), para el planificador.</summary>
		public void ActivarSinId(Edificio e) => ActivarEdificio(e, false, true);

		/// <summary>vslot 0x32c del edificio (FUN_0040ba61), para el planificador y las sondas.</summary>
		public void DesmontarEdificio(Edificio e) => Desmontar(e);

		/// <summary>vslot 0x334 del HQ = FUN_00461d42: con otra variante, se desmonta (0x32c), toma la variante y se vuelve a activar (0x284).</summary>
		public void CambiarVarianteHq(Edificio hq, int variante)
		{
			if (hq.Variante == variante)
				return;
			Desmontar(hq);
			hq.Variante = variante;
			Activar(hq);
			// 0x284 (FUN_0040a55c) termina con la 0x190(1) = FUN_0041b0c3: aliado del jugador local, explora alrededor de su centro (0xbc)
			if (hq.Dueno < 8 && JugadorLocalEfectivo is >= 0 and < 8 && (diplomacia[hq.Dueno * 8 + JugadorLocalEfectivo] & 1) != 0)
			{
				var c = hq.Centro(Mundo);
				Explorar(c & 0xff, c >> 8, 6);
			}
		}

		/// <summary>0x2bc = FUN_0040acc7 sobre un edificio (para las sondas): cada dueño ajeno &lt; 8 con territorio bajo su huella le suma un agravio.</summary>
		public void AgraviosDeHuellaEn(Edificio e) => AgraviosDeHuella(e);

		/// <summary>El objeto River del generador (DAT_004ca294, FUN_0043cca5): su lista de nodos es la que dibuja la pantalla.</summary>
		public Generador.TrazoRio Rio { get; private set; }

		/// <summary>FUN_0043cca5: crea el objeto River (lista vacía).</summary>
		public void CrearRio() => Rio = new Generador.TrazoRio(Mundo.Ancho, Mundo.Alto);

		/// <summary>FUN_0043d05d: los ríos del generador. Recorre el mapa por filas; en cada celda de banda mayor de 5 sin bits 0xf000 sube por el relieve
		/// (radio 10, FUN_0043cda2) hasta una cima, empieza ahí un trazo, lo alarga con FUN_0043c59f y, si llega al agua, lo cierra (FUN_0043c76d); el trazo se
		/// vacía en cada celda. Al final revela el mapa (FUN_00431008), tilea lo generado (FUN_00434ffc) y re-tilea (FUN_004320d1(0, 0)); <paramref name="conCierre"/>
		/// = falso omite esos tres (cada uno tiene su diferencial).</summary>
		public void TrazarRios(bool conCierre = true)
		{
			var r = new Generador.RejillasMundo(Mundo);
			var trazo = Rio ??= new Generador.TrazoRio(Mundo.Ancho, Mundo.Alto);
			for (var y = 0; y < Mundo.Alto; y++)
				for (var x = 0; x < Mundo.Ancho; x++)
					if (r.Banda(x, y) > 5 && (Mundo.Celda(x, y) & 0xf000) == 0)
					{
						var (cx, cy) = Generador.Rio.Subir(r, x, y, 10);
						trazo.ExtenderHasta(cx, cy);
						if (trazo.Avanzar(Mundo, Crt.Siguiente))
							trazo.Cerrar(Mundo);
						trazo.Nodos.Clear();
					}

			if (!conCierre)
				return;
			Revelar();
			TilearGenerado();
			ReTilear(false, false);
		}
	}
}
