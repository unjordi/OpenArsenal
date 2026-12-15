using System;
using System.Collections.Generic;
using System.Text;

namespace OpenArsenal.Logica.Puntuacion
{
	// DOCUMENTOS DE CARRERA (y los demás papeles del juego): dos pasadas sobre la plantilla .eng.
	//  1 · Sustituir (FUN_00464449): date / rank / name / city / align / citation → su TEXTO; award ANOTA el premio (Carrera.Anotar) y, como
	//      toda otra etiqueta, se reemite "{nombreN}" (formato "{%s%i}") para la pasada 2; una etiqueta vacía corta.
	//  2 · Maquetar (FUN_00464805, tokenizador FUN_004645f1): palabra = caracteres > 0x20 hasta un blanco o '{' (tras cada palabra va un
	//      espacio = ancho del glifo 0 + separación); tab = +40 (DAT_004ba93a); CR = renglón nuevo (alto de línea de la fuente actual), vuelve a
	//      izquierda + desplazamiento; LF y demás blancos separan. La palabra que no cabe baja de renglón ANTES de dibujarse. Fuentes: txt 0xb ·
	//      bld 10 · arial 6 · arialbld 7 · micro 1. Imágenes en la pluma (x, y). center = x += (ancho − lo que ocupa el resto del renglón)/2
	//      (FUN_004646d1); offset N = x = izquierda + N y fija el margen de los renglones siguientes; device = centrado en el ancho.
	//      MÁQUINA DE ESCRIBIR: se dibujan solo los primeros `visibles` caracteres (el conteo corta la pasada entera); pause = cuenta como uno
	//      y al alcanzarlo espera 0x28; blup = sonido al alcanzarlo.
	public static class MaquetaDocumento
	{
		public const int Tab = 40, Pausa = 0x28;

		public interface IMedidas
		{
			int Ancho(int fuente, string palabra);  // Σ (ancho del glifo + separación)
			int Alto(int fuente);                   // alto del glifo 0
			int Espacio(int fuente);                // ancho del glifo 0 + separación
		}

		public enum Tipo { Texto, Imagen, Sonido }

		public enum Paquete { Menus, Medallas, Retratos }

		public readonly struct Op
		{
			public readonly Tipo Tipo;
			public readonly int X, Y, Fuente, Frame, Escala;
			public readonly string Texto;
			public readonly Paquete Paquete;
			public Op(Tipo tipo, int x, int y, int fuente, string texto, Paquete paquete = Paquete.Menus, int frame = 0, int escala = 100)
			{
				Tipo = tipo; X = x; Y = y; Fuente = fuente; Texto = texto; Paquete = paquete; Frame = frame; Escala = escala;
			}
		}

		/// <summary>La lámina del tipo de unidad (el u16 de 0x4b9216 + tipo·0x54 de la tabla de unidades): la pone quien tenga los datos del exe.</summary>
		public static Func<int, int> Lamina = t => 0;

		// lo que los papeles necesitan del jugador (valores de FUN_00464449 y de las imágenes de la pasada 2)
		public sealed class Datos
		{
			public string Fecha = "", Rango = "", Nombre = "", Ciudad = "", Nacion = "", Citacion = "";
			public int Cinta, Estrellas, Grado, NacionIndice, RangoIndice;
			public Func<int, int> ImagenDeUnidad = t => Lamina(t);  // menus[u16 en 0x4b9216 + tipo·0x54] (la lámina de la enciclopedia del tipo)

			// Estado de carrera sobre el que "award" anota el premio (FUN_0045d6ed desde el opcode 0x1a de FUN_00464449).
			// Nulo = no se anota (p. ej. al maquetar solo para medir).
			public Carrera.Estado Carrera;
		}

		// FUN_0045d9e8: la CINTA de la ciudad = Σ ciudad[k]·(k + 1) desde k = 1, mod 50 (frame de medals)
		public static int Cinta(string ciudad)
		{
			var suma = 0;
			for (var k = 1; k < ciudad.Length && ciudad[k] != '\0'; k++)
				suma += (byte)ciudad[k] * (k + 1);
			return suma % 50;
		}

		// FUN_0045d8e5: la insignia (galón) del rango = medals[72 + rango], tope 17
		public static int Galon(int rango) => 72 + Math.Min(rango, 0x11);

		// FUN_00464449(plantilla, salida, tope): tope = lugar de la salida (el llamador da el largo de la plantilla + 200). Cada valor se topa en
		// 99 caracteres (FUN_00471a41 con 100) y se copia hasta lo que quede; un carácter literal sin lugar corta. '}' cierra la última
		// etiqueta abierta aunque ya se haya cerrado (se reemite igual); los dígitos dentro de las llaves forman su número. award anota el
		// premio con ese número de grado y la ciudad del local (FUN_0045d6ed(número, 0, ciudad)).
		public static string Sustituir(string plantilla, Datos d, int tope = int.MaxValue)
		{
			var sb = new StringBuilder();
			var nombre = new StringBuilder();
			var numero = 0;
			var dentro = false;
			var resto = tope;
			void Copiar(string v)
			{
				var n = resto >= 1 ? Math.Min(v.Length, resto - 1) : v.Length;   // FUN_00471a41 con tope ≤ 0 copia todo
				sb.Append(v, 0, n);
				resto -= n;
			}

			foreach (var c in plantilla + "\0")
			{
				if (c == '{') { dentro = true; nombre.Clear(); numero = 0; }
				else if (c == '}')
				{
					dentro = false;
					var n = nombre.ToString();
					var id = Documento.Id(n);
					if (id == 0)
						return sb.ToString();
					string v = id switch { 11 => d.Fecha, 12 => d.Rango, 13 => d.Nombre, 14 => d.Ciudad, 15 => d.Nacion, 17 => d.Citacion, _ => null };
					if (id == 26 && d.Carrera != null)
						Carrera.Anotar(d.Carrera, numero & 0xff, 0, d.Ciudad);
					Copiar(v != null ? (v.Length > 99 ? v[..99] : v) : "{" + n + numero + "}");
				}
				else if (!dentro)
				{
					if (resto == 0 || c == '\0')
						return sb.ToString();
					sb.Append(c);
					resto--;
				}
				else if (c >= '0' && c <= '9') numero = numero * 10 + (c - '0');
				else if (c == '\0') return sb.ToString();
				else nombre.Append(c);
			}

			return sb.ToString();
		}

		// FUN_004645f1: siguiente pieza desde i → (id, palabra, número); id 1 = palabra, 3 = tab, 4 = CR, 0 = fin, ≥ 7 etiqueta
		public static (int Id, string Palabra, int Numero) Siguiente(string s, ref int i)
		{
			var palabra = new StringBuilder();
			var digitos = new StringBuilder();
			var dentro = false;
			while (true)
			{
				var c = i < s.Length ? s[i] : '\0';
				i++;
				if (c <= 0x20)
				{
					if (palabra.Length > 0)
					{
						if (c != ' ') i--;
						return (1, palabra.ToString(), 0);
					}

					if (c == '\0') return (0, null, 0);
					if (c == '\t') return (3, null, 0);
					if (c == '\r') return (4, null, 0);
					continue;
				}

				if (c < '0' || c > '9')
				{
					if (c == '{')
					{
						if (palabra.Length > 0) { i--; return (1, palabra.ToString(), 0); }
						dentro = true;
						continue;
					}

					if (c == '}' && dentro)
					{
						if (i < s.Length && s[i] == ' ') i++;
						var num = digitos.Length == 0 ? 0 : int.Parse(digitos.ToString());
						return (Documento.Id(palabra.ToString()) is var id && id == 0 ? 0 : id, palabra.ToString(), num);
					}
				}
				else if (dentro)
				{
					digitos.Append(c);
					continue;
				}

				palabra.Append(c);
			}
		}

		// FUN_004646d1: (ancho − lo que ocupa el resto del renglón) / 2; cambia la fuente como lo haría el renglón
		public static int Centrar(string s, int i, int ancho, ref int fuente, IMedidas m)
		{
			var acc = 0;
			while (true)
			{
				var (id, p, _) = Siguiente(s, ref i);
				switch (id)
				{
					case 1:
						var w = m.Ancho(fuente, p);
						if (ancho < w + acc) return (ancho - acc) / 2;
						acc += m.Espacio(fuente) + w;
						break;
					case 3: acc += Tab; break;
					case 7: fuente = 0xb; break;
					case 8: fuente = 10; break;
					case 9: fuente = 6; break;
					case 10: fuente = 7; break;
					case 27: fuente = 1; break;
					case >= 18 and <= 23: case 25: case 26: case 31: break;
					default: return (ancho - acc) / 2;
				}
			}
		}

		public sealed class Resultado
		{
			public readonly List<Op> Ops = new List<Op>();
			public int Alto, CursorX, CursorY, CursorAlto;
			public bool Corto;       // el conteo cortó la pasada (la máquina de escribir no ha terminado)
			public bool PideSonido;  // blup alcanzado
			public bool PidePausa;   // pause alcanzado
		}

		// una pasada de dibujo; visibles = caracteres a mostrar (int.MaxValue = todo)
		public static Resultado Maquetar(string texto, int izquierda, int arriba, int ancho, int visibles, IMedidas m, Datos d)
		{
			var r = new Resultado();
			int x = izquierda, y = arriba, derecha = izquierda + ancho, margen = 0, cuenta = 0, fuente = 0xb, i = 0;
			while (true)
			{
				var (id, p, n) = Siguiente(texto, ref i);
				switch (id)
				{
					case 1:
						if (x + m.Ancho(fuente, p) > derecha)
						{
							y += m.Alto(fuente);
							x = margen + izquierda;
						}

						var vis = new StringBuilder();
						var corto = false;
						foreach (var c in p)
						{
							if (cuenta >= visibles) { corto = true; break; }
							cuenta++;
							vis.Append(c);
						}

						if (vis.Length > 0)
							r.Ops.Add(new Op(Tipo.Texto, x, y, fuente, vis.ToString()));
						x += m.Ancho(fuente, vis.ToString());
						if (corto)
							return Fin(r, x, y, m.Alto(fuente), arriba, true);
						x += m.Espacio(fuente);
						break;
					case 3: x += Tab; break;
					case 4:
						y += m.Alto(fuente);
						x = margen + izquierda;
						break;
					case 7: fuente = 0xb; break;
					case 8: fuente = 10; break;
					case 9: fuente = 6; break;
					case 10: fuente = 7; break;
					case 27: fuente = 1; break;
					case 16: r.Ops.Add(new Op(Tipo.Imagen, x, y, 0, null, Paquete.Retratos, 0x30 + n, 50)); break;          // ia
					case 29: r.Ops.Add(new Op(Tipo.Imagen, x, y, 0, null, Paquete.Retratos, 7, 50)); break;                 // jail
					case 30: r.Ops.Add(new Op(Tipo.Imagen, x, y, 0, null, Paquete.Retratos, 8 + n, 0x22)); break;           // ip
					case 18:  // medal: cinta de la nación + estrellas + medalla del grado
						r.Ops.Add(new Op(Tipo.Imagen, x, y, 0, null, Paquete.Medallas, d.Cinta));
						r.Ops.Add(new Op(Tipo.Imagen, x, y, 0, null, Paquete.Medallas, 68 + d.Estrellas));
						r.Ops.Add(new Op(Tipo.Imagen, x, y, 0, null, Paquete.Medallas, 50 + d.Grado));
						break;
					case 19: r.Ops.Add(new Op(Tipo.Imagen, x, y, 0, null, Paquete.Medallas, 50 + n)); break;                // icon
					case 20: r.Ops.Add(new Op(Tipo.Imagen, x, y, 0, null, Paquete.Menus, 74 + d.NacionIndice, -1)); break; // stamp (color del jugador)
					case 21: r.Ops.Add(new Op(Tipo.Imagen, x, y, 0, null, Paquete.Menus, 203 + n)); break;                  // signatureN
					case 22: r.Ops.Add(new Op(Tipo.Imagen, x, y, 0, null, Paquete.Medallas, Galon(d.RangoIndice))); break; // galon
					case 23: x += Centrar(texto, i, ancho, ref fuente, m); break;                                              // center
					case 24: x = n + izquierda; margen = n; break;                                                            // offset
					case 25: r.Ops.Add(new Op(Tipo.Imagen, (derecha + izquierda) / 2, y, 0, null, Paquete.Menus, d.ImagenDeUnidad(n))); break; // device
					case 26:  // award: cinta + medalla n
						r.Ops.Add(new Op(Tipo.Imagen, x, y, 0, null, Paquete.Medallas, d.Cinta));
						r.Ops.Add(new Op(Tipo.Imagen, x, y, 0, null, Paquete.Medallas, 50 + n));
						break;
					case 28:
						if (cuenta == visibles)
						{
							r.PidePausa = true;
							return Fin(r, x, y, m.Alto(fuente), arriba, true);
						}

						cuenta++;
						break;
					case 31:
						if (cuenta == visibles) r.PideSonido = true;
						break;
					case 0:
						return Fin(r, x, y, m.Alto(fuente), arriba, false);
				}
			}
		}

		static Resultado Fin(Resultado r, int x, int y, int alto, int arriba, bool corto)
		{
			r.Corto = corto;
			r.CursorX = x;
			r.CursorY = y;
			r.CursorAlto = alto;
			r.Alto = y - arriba;
			return r;
		}

		// el contador de la máquina de escribir (fin de FUN_00464805): +1 carácter por cuadro salvo durante una pausa
		public sealed class Maquina
		{
			public int Visibles, Espera;
			public void Tick(bool pidePausa, bool animar = true)
			{
				if (pidePausa && Espera == 0) Espera = Pausa;
				if (Visibles >= 0x7fff || !animar) return;   // el contador avanza solo en los cuadros con animación (DAT_004d4b6c)
				if (Espera < 2) { Espera = 0; Visibles++; }
				else Espera--;
			}
		}
	}
}
