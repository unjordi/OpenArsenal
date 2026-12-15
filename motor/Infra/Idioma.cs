using System;
using System.IO;
using System.Linq;

namespace OpenArsenal.Motor.Infra
{
	/// <summary>Idioma, versión del .adf y origen (lo que el exe revisa en arsenal2.adf al arrancar).</summary>
	public static class Idioma
	{
		const string Adf = "arsenal2.adf";

		/// <summary>FUN_0045427d: el sufijo de la lengua (eng/fra/ger; fuera de rango, eng).</summary>
		public static string Sufijo(int lengua) => DatosInfra.Lenguas[lengua is >= 0 and < 3 ? lengua : 0];

		/// <summary>FUN_0045933b: ¿está «init.&lt;lengua&gt;» en el .adf? (lo abre como AdfObj, vslot 0x1c).</summary>
		public static bool Hay(byte[] adf, int lengua) => adf != null && new ArchivoAdf().AbrirEnAdf(DatosInfra.PrefijoInit + Sufijo(lengua), adf);

		/// <summary>FUN_00459389: la primera lengua (0–2) que está (DAT_004d3600); si ninguna, error fatal «NO LANGUAGE FOUND».</summary>
		public static int Elegir(byte[] adf)
		{
			for (var i = 0; i < 3; i++)
				if (Hay(adf, i))
					return i;
			throw new InvalidDataException("[Idioma] NO LANGUAGE FOUND");
		}

		/// <summary>FUN_004593be (lenguas 0–2): si la lengua no está, instala su paquete suelto «arsen2.&lt;lengua&gt;» (FUN_00402e8d con
		/// valor 0). Falso si no está ni se pudo instalar (el exe muestra un aviso, FUN_0047583d: interfaz, fuera de aquí).</summary>
		public static bool Cargar(ISistemaArchivosEscritura fs, int lengua, uint hora, string carpeta, ListaArchivos lista)
		{
			if (Hay(fs.Leer(Adf), lengua))
				return true;
			var paquete = DatosInfra.PaquetesIdioma[lengua];
			return new ArchivoAdf().AbrirSuelto(paquete, carpeta, fs.Leer) && Paquetes.InstalarPaquete(fs, paquete, 0, hora, carpeta, lista);
		}

		/// <summary>FUN_004594ed: lee el registro «versions» (dos campos de 12 bytes); si el primero es ARSENAL2.Ca o .Cb borra del .adf los
		/// .pak viejos; si no es ARSENAL2.D, lo pone (strcpy: el resto de sus 12 bytes queda) y reescribe «versions» (FUN_0045945f: archivo
		/// temporal arsen%03i.tmp con la prueba de escritura, y FUN_00402d92 con el nombre «versions»).</summary>
		public static void Versiones(ISistemaArchivosEscritura fs, EstadoArchivos estado, string carpeta)
		{
			var v1 = new byte[12];
			var v2 = new byte[12];
			var a = new ArchivoAdf();
			var adf = fs.Leer(Adf);
			if (adf != null && a.AbrirEnAdf(DatosInfra.Versiones, adf))
			{
				a.Leer(v1, 12);
				a.Leer(v2, 12);
			}

			var actual = Cadena(v1, v2);
			if (DatosInfra.VersionesViejas.Contains(actual) && adf != null)
			{
				foreach (var p in DatosInfra.PaksViejos)
					global::OpenArsenal.Motor.Infra.Adf.Borrar(adf, p);
				fs.Escribir(Adf, adf);
			}

			if (actual == DatosInfra.VersionActual)
				return;
			var nueva = System.Text.Encoding.Latin1.GetBytes(DatosInfra.VersionActual + "\0");
			Array.Copy(nueva, v1, nueva.Length);
			var tmp = estado.NombreTemporal();
			if (!UtilArchivos.PruebaDeEscritura(fs, tmp))
				return;
			var e = new EscritorAdf(fs, tmp);
			e.Escribir(v1, 12);
			e.Escribir(v2, 12);
			e.Cerrar();
			Paquetes.ActualizarEntrada(fs, tmp, DatosInfra.Versiones, Adf, carpeta);
		}

		/// <summary>El primer campo como cadena de C: si no trae 0 en sus 12 bytes, el exe sigue leyendo la memoria de después (el segundo
		/// campo va antes en memoria, así que se usa lo que haya; aquí, hasta el primer 0 o 12 bytes).</summary>
		static string Cadena(byte[] v1, byte[] v2)
		{
			var n = Array.IndexOf(v1, (byte)0);
			return System.Text.Encoding.Latin1.GetString(v1, 0, n < 0 ? 12 : n);
		}

		/// <summary>FUN_004596a6: la primera línea de «origin.txt» del .adf (hasta 31) o «web» si no está.</summary>
		public static string Origen(byte[] adf)
		{
			var a = new ArchivoAdf();
			return adf != null && a.AbrirEnAdf(DatosInfra.Origen, adf) ? a.LeerLinea(0x20) : DatosInfra.OrigenPorOmision;
		}
	}
}
