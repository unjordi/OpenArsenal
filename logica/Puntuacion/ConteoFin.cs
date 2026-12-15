using System;
using System.Collections.Generic;
using OpenArsenal.Logica.Interfaz;

namespace OpenArsenal.Logica.Puntuacion
{
	// CONTEO ANIMADO de la pantalla de fin (FUN_00463f16, uno por jugador al elegir su ficha — FUN_004639c8). Fases (+0x61):
	//  1 · cada paso agrega UNA entrada del registro (FUN_00463d31): se funde con la ÚLTIMA fila si es la misma categoría y subtipo
	//      (FUN_0046340f; las categorías 8 y 9 ignoran el subtipo y ponen `subtipo` marcas), y dentro de ella con la ÚLTIMA sub-línea si
	//      es la misma víctima (FUN_00462fa9); cuenta unidades (cat 2) y edificios (cat 4) destruidos / perdidos (víctima = el jugador)
	//      y suma el total. Sin entradas, pasa de fase.
	//  2 · bono: al ganador FUN_004627d4(territorios, nivel); al humano local que abortó, −pendiente (DAT_004c9144); si no, nada.
	//  3 · el bono pasa al total con el suavizado de la tabla 0x4c3f90 (FUN_00463ed1); al vaciarse, pasa de fase.
	//  4 · fin (DAT_004d4290 = 1).
	// Cada cambio de fase espera 100 ticks (FUN_00463ec3); cada paso, 1 (el temporizador +0x104, ~FUN_0047174e). Saltar = hacer todo de un
	// tirón (DAT_004d4290). El paso también espera a que la ventana llegue a su lugar (slot 0x70, ~FUN_0047c89d).
	public sealed class ConteoFin
	{
		public readonly struct Entrada
		{
			public readonly int Cat, Sub, Victima, Puntos, Nivel;
			public Entrada(int cat, int sub, int victima, int puntos, int nivel) { Cat = cat; Sub = sub; Victima = victima; Puntos = puntos; Nivel = nivel; }
		}

		public sealed class SubLinea
		{
			public int Victima, Puntos;
			public readonly List<int> Marcas = new List<int>();  // el nivel de cada evento (su nombre corto va junto, salvo el nivel 3)
		}

		public sealed class Fila
		{
			public int Cat, Sub;
			public readonly List<SubLinea> Lineas = new List<SubLinea>();
		}

		readonly List<Entrada> entradas;
		readonly int jugador;
		readonly Func<int> bono;
		int siguiente;

		public readonly List<Fila> Filas = new List<Fila>();
		public int UnidadesDestruidas, UnidadesPerdidas, EdificiosDestruidos, EdificiosPerdidos;
		public int Total;       // +0xf4
		public int Bono;        // +0xfc (baja al pasar al total)
		public int PasoBono;    // +0x100
		public int Fase = 1;    // +0x61 (0 = terminado)
		public int Espera = 1;  // +0x104
		public bool Saltar;     // DAT_004d4290

		// el adaptador de la ventana: cada entrada ya fundida en las filas (FUN_00463d31 pone la fila y la sub-línea en el panel)
		public Action<Entrada> AlAgregar;

		// bono: lo que vale la fase 2 (el adaptador decide ganador / abortado / nada)
		public ConteoFin(IEnumerable<Entrada> entradas, int jugador, Func<int> bono)
		{
			this.entradas = new List<Entrada>(entradas);
			this.jugador = jugador;
			this.bono = bono;
		}

		// íconos de menus.rgb de la pantalla de fin: (grande, mini-marca) de cada tipo de unidad (registro 0x4b91e2 + tipo·0x54, +0x30/+0x32)
		// y de edificio (0x4b7cd6 + tipo·0x40, +0x0c/+0x0e), leídos del exe
		public static readonly (int Icono, int Marca)[] PiezasUnidad =
		{
			(148, 112), (150, 111), (149, 111), (152, 111), (151, 113), (146, 104), (144, 104), (142, 104), (137, 105), (138, 105),
			(139, 105), (140, 105), (141, 105), (143, 118), (147, 118), (153, 117), (154, 117), (155, 117), (0, 136), (165, 114),
			(156, 114), (157, 108), (166, 119), (167, 106), (168, 120), (164, 114), (169, 121), (159, 119), (158, 114), (190, 107),
			(187, 107), (189, 107), (186, 107), (184, 107), (183, 107), (182, 107), (181, 107), (188, 107), (185, 107), (160, 110),
			(161, 110), (162, 110), (145, 110), (163, 110)
		};

		public static readonly (int Icono, int Marca)[] PiezasEdificio =
		{
			(172, 115), (173, 109), (171, 122), (176, 109), (174, 123), (175, 126), (178, 125), (170, 124), (179, 125), (177, 109), (180, 131), (0, 0), (0, 0),
			(0, 0), (0, 0)
		};

		// FUN_004631be + FUN_00462808: ícono grande (0 = ninguno), mini-marca y id del rótulo (messages.eng) de la fila (cat, subtipo)
		public static (int Icono, int Marca, int Texto) Pieza(int cat, int sub)
		{
			switch (cat)
			{
				case 2: return sub >= 0 && sub < PiezasUnidad.Length ? (PiezasUnidad[sub].Icono, PiezasUnidad[sub].Marca, 0x75 + sub) : (0, 0x88, 0x75 + sub);
				case 4: return sub >= 0 && sub < PiezasEdificio.Length ? (PiezasEdificio[sub].Icono, PiezasEdificio[sub].Marca, 0xac + sub) : (0, 0x88, 0xac + sub);
				case 8: return (0xac, 0x74, 0x270);
				case 9: return (0xc0, 0x74, 0x271);
				case 0xb: return (0xbf, 0x7f, 0x272);
				case 0xc: return (199, 0x80, 0x274);
				case 0xd: return (200, 0x81, 0x275);
				case 0xe: return (0xc9, 0x82, 0x276);
				case 0xf: return (0xc6, 0x84, 0x277);
				case 0x10: return (0xc1, 0x85, 0x278);
				case 0x11: return (0xc5, 0x85, 0x279);
				case 0x12: return (0xc3, 0x87, 0x27a);
				case 0x13: return (0xc4, 0x85, 0x27b);
				case 0x14: return (0xc2, 0x86, 0x27c);
				case 0x15: return (0x119, 0x86, 0x27d);
				default: return (0, 0x88, 0);
			}
		}

		// FUN_0041830c: subtipo de unidad para la fila (> 0x2b: 0x2c → 0x15, el resto − 0x10)
		public static int SubUnidad(int sub) => sub <= 0x2b ? sub : sub == 0x2c ? 0x15 : sub - 0x10;

		// FUN_00463ad6: cada evento con puntos se INSERTA, buscando desde el final, tras el último "menor" (categoría, subtipo, víctima
		// ascendentes; entre iguales el más viejo queda primero); el conteo los toma desde el principio. Categorías remapeadas 5→2, 6→4, 7→8, 10→11 (PantallaFin.Remapear); víctima > 7 = el propio jugador.
		public static List<Entrada> Ordenar(IEnumerable<Entrada> eventos, int jugador)
		{
			var l = new List<Entrada>();
			foreach (var e0 in eventos)
			{
				if (e0.Puntos == 0)
					continue;
				var cat = PantallaFin.Remapear(e0.Cat);
				var e = new Entrada(cat, e0.Cat == 2 || e0.Cat == 5 ? SubUnidad(e0.Sub) : e0.Sub, e0.Victima > 7 || e0.Victima < 0 ? jugador : e0.Victima, e0.Puntos, e0.Nivel);
				var i = l.Count - 1;
				for (; i >= 0; i--)
				{
					var p = l[i];
					if (p.Cat < e.Cat || (p.Cat == e.Cat && (p.Sub < e.Sub || (p.Sub == e.Sub && p.Victima <= e.Victima))))
						break;
				}

				l.Insert(i + 1, e);
			}

			return l;
		}

		// DAT_004c8758 (FUN_00463ad6): nivel medio de la partida = promedio redondeado de los niveles de los eventos de categoría 5 con
		// nivel < 7 (si no hay, 0); con la bandera de entrenador del jugador local, 7
		public static int NivelMedio(IEnumerable<Entrada> eventos, bool entrenador)
		{
			if (entrenador)
				return 7;
			int suma = 0, n = 0;
			foreach (var e in eventos)
				if (e.Cat == 5 && e.Puntos != 0 && e.Nivel < 7)
				{
					suma += e.Nivel;
					n++;
				}

			if (n == 0)
				n = 1;
			var m = suma / n;
			return n / 2 < suma - m * n ? m + 1 : m;
		}

		public bool Terminado => Fase == 0;

		// un tick; llego = la ventana está en su lugar
		public void Tick(bool llego = true)
		{
			if (Espera > 0)
				Espera--;
			if (Fase == 0 || Espera != 0 || !llego)
				return;
			Espera = 1;
			do
			{
				switch (Fase)
				{
					case 1:
						Agregar();
						if (siguiente >= entradas.Count)
							Avanzar();
						break;
					case 2:
						Bono = bono();
						Avanzar();
						break;
					case 3:
						if (Bono == 0)
						{
							PasoBono = 0;
							Avanzar();
						}
						else
						{
							PasoBono = Suavizado.Paso(Suavizado.Conteo, Bono, PasoBono);
							Total += PasoBono;
							Bono -= PasoBono;
						}

						break;
					default:
						Saltar = true;
						Fase = 0;
						break;
				}
			}
			while (Saltar && Fase != 0);
		}

		void Avanzar()
		{
			Fase++;
			Espera = 100;
		}

		void Agregar()
		{
			if (siguiente >= entradas.Count)
				return;
			var e = entradas[siguiente++];
			var fila = Filas.Count > 0 ? Filas[^1] : null;
			if (fila == null || fila.Cat != e.Cat || (fila.Sub != e.Sub && e.Cat != 8 && e.Cat != 9))
			{
				fila = new Fila { Cat = e.Cat, Sub = e.Cat == 8 || e.Cat == 9 ? 0 : e.Sub };
				Filas.Add(fila);
			}

			var marcas = e.Cat == 8 || e.Cat == 9 ? e.Sub : 1;
			var linea = fila.Lineas.Count > 0 ? fila.Lineas[^1] : null;
			if (linea == null || linea.Victima != e.Victima)
			{
				linea = new SubLinea { Victima = e.Victima };
				fila.Lineas.Add(linea);
			}

			for (var k = 0; k < marcas; k++)
				linea.Marcas.Add(e.Nivel);
			linea.Puntos += e.Puntos;

			if (e.Cat == 2)
			{
				if (e.Victima == jugador) UnidadesPerdidas++;
				else UnidadesDestruidas++;
			}
			else if (e.Cat == 4)
			{
				if (e.Victima == jugador) EdificiosPerdidos++;
				else EdificiosDestruidos++;
			}

			Total += e.Puntos;
			AlAgregar?.Invoke(e);
		}
	}
}
