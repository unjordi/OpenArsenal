using System;
using System.IO;
using System.Linq;

namespace OpenArsenal.Motor.Infra
{
	/// <summary>Los bancos de sprites del exe: de un <c>.pak</c> (256 colores, 1 byte por píxel) al <c>.rgb</c> (color de 24 bits) con una paleta.</summary>
	public static class Sprites
	{
		/// <summary>FUN_0046f0e4(nombre, paleta) (el guardado .a2f del editor): si «nombre.rgb» no está en el .adf ni suelto, abre «nombre.pak» (fatal «Missing file» si falta),
		/// escribe en un temporal el número de sprites y, por cada uno, su largo convertido y los bytes (<see cref="PakARgb"/> con <paramref name="paleta"/>, 768 bytes), y lo
		/// mete al .adf como «nombre.rgb» (<see cref="Paquetes.ActualizarEntrada"/>). FUN_0046f240 es la misma función con la paleta de la pantalla (FUN_0045a5ec, DirectDraw),
		/// que aquí es el argumento.</summary>
		public static void ConvertirBanco(ISistemaArchivosEscritura fs, EstadoArchivos estado, string nombre, byte[] paleta, string carpeta = "")
		{
			const string adf = "arsenal2.adf";
			var rgb = nombre + ".rgb";
			var bytesAdf = fs.Leer(adf);
			if ((bytesAdf != null && Adf.EstaEnAdf(bytesAdf, rgb)) || fs.Leer(rgb) != null)
				return;
			var pak = ArchivoAdf.Abrir(nombre + ".pak", carpeta, fs.Leer, bytesAdf) ?? throw new InvalidDataException($"[Sprites] Missing file : {nombre}.pak");
			var temporal = estado.NombreTemporal();
			var e = new EscritorAdf(fs, temporal);
			var cuenta = pak.LeerU32();
			e.U32(cuenta);
			for (; cuenta != 0; cuenta--)
			{
				var largo = (int)pak.LeerU32();
				var convertido = PakARgb(pak.Mirar(largo), largo, paleta);
				e.U32((uint)convertido.Length);
				e.Escribir(convertido, convertido.Length);
				pak.Saltar(largo);
			}

			e.Cerrar();
			Paquetes.ActualizarEntrada(fs, temporal, rgb, adf, carpeta);
		}

		/// <summary>FUN_0045a5ec(archivo, destino, desplazamiento, n): abre el archivo (fatal «Missing file»), se pone a 0x300 bytes del final y lee <paramref name="n"/> bytes (la
		/// paleta de 256 colores que cierra un .pcx). NOTA DEL REMAKE: con un archivo de menos de 0x300 bytes el exe lee antes del búfer (indefinido); aquí se lanza error.</summary>
		public static byte[] PaletaDeArchivo(ISistemaArchivosEscritura fs, string archivo, int n, string carpeta = "")
		{
			var a = ArchivoAdf.Abrir(archivo, carpeta, fs.Leer, fs.Leer("arsenal2.adf")) ?? throw new InvalidDataException($"[Sprites] Missing file : {archivo}");
			a.DesdeElFin(-0x300);
			var paleta = new byte[n];
			if (!a.Leer(paleta, n))
				throw new ArchivoAdf.Desborde();
			return paleta;
		}

		/// <summary>FUN_0046f240(banco, archivo de paleta): <see cref="ConvertirBanco"/> con la paleta que cierra el archivo (<see cref="PaletaDeArchivo"/>, 0x300 bytes).</summary>
		public static void ConvertirBancoConPaleta(ISistemaArchivosEscritura fs, EstadoArchivos estado, string banco, string archivoPaleta, string carpeta = "") =>
			ConvertirBanco(fs, estado, banco, PaletaDeArchivo(fs, archivoPaleta, 0x300, carpeta), carpeta);

		/// <summary>FUN_0046f008(destino, origen, largo, paleta): copia los 8 bytes de la cabecera del sprite y recorre el resto por su byte de control (los dos bits altos
		/// son la opción, los seis bajos el largo − 1): 0 corrida transparente (solo el byte), 1 un píxel (el índice se vuelve su color de la paleta: 3 bytes), 2 sombras
		/// (cada byte × 6, sin paleta) y 3 píxeles (cada índice a su color de la paleta). Devuelve lo que ocupa el sprite convertido. <paramref name="largo"/> = bytes del
		/// origen (cabecera incluida).</summary>
		public static byte[] PakARgb(byte[] origen, int largo, byte[] paleta)
		{
			var salida = new System.Collections.Generic.List<byte>(largo * 3);
			for (var i = 0; i < 8; i++)
				salida.Add(origen[i]);
			var p = 8;
			var restante = largo - 8;
			while (restante > 0)
			{
				var control = origen[p++];
				salida.Add(control);
				var n = (control & 0x3f) + 1;
				switch (control >> 6)
				{
					case 1:
						var c = origen[p++] * 3;
						salida.Add(paleta[c]);
						salida.Add(paleta[c + 1]);
						salida.Add(paleta[c + 2]);
						restante -= 2;
						break;
					case 2:
						for (var k = 0; k < n; k++)
							salida.Add((byte)(origen[p++] * 6));
						restante -= 1 + n;
						break;
					case 3:
						for (var k = 0; k < n; k++)
						{
							var q = origen[p++] * 3;
							salida.Add(paleta[q]);
							salida.Add(paleta[q + 1]);
							salida.Add(paleta[q + 2]);
						}

						restante -= 1 + n;
						break;
					default:
						restante -= 1;
						break;
				}
			}

			return salida.ToArray();
		}
	}
}
