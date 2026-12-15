using System.Collections.Generic;
using System.IO;
using System.Linq;
using Godot;
using OpenArsenal.Motor.Infra;

namespace OpenArsenal.Godot.Juego;

/// <summary>La configuración del programa (DAT_004d35c0…, <see cref="Configuracion"/>) en <c>user://arsenal2.cfg</c> con el formato del exe:
/// al arrancar, los valores por omisión y lo que haya en el archivo (<see cref="Actual"/> → FUN_00459706 + FUN_004597b3); <see cref="Grabar"/> =
/// FUN_004599ac. Guarda el perfil en uso (+0x00) y la resolución de la partida (+0x90/+0x92).</summary>
public static class ConfiguracionJuego
{
	/// <summary>Los archivos de la carpeta del usuario: las rutas relativas cuelgan de ella.</summary>
	sealed class DiscoUsuario : ISistemaArchivosEscritura
	{
		static string R(string r) => Path.IsPathRooted(r) ? r : Path.Combine(OS.GetUserDataDir(), r);
		public IEnumerable<(string Nombre, uint Atributos)> Carpeta(string d) => null;
		public byte[] Leer(string r) => File.Exists(R(r)) ? File.ReadAllBytes(R(r)) : null;
		public void Escribir(string r, byte[] d) => File.WriteAllBytes(R(r), d);
		public bool Quitar(string r) { if (!File.Exists(R(r))) return false; File.Delete(R(r)); return true; }
		public bool Renombrar(string a, string b) { if (!File.Exists(R(a)) || File.Exists(R(b))) return false; File.Move(R(a), R(b)); return true; }
	}

	static readonly DiscoUsuario disco = new();
	/// <summary>La carpeta del usuario como sistema de archivos del Motor (bitácoras, configuración).</summary>
	internal static ISistemaArchivosEscritura Disco => disco;
	static Configuracion actual;

	/// <summary>La configuración en memoria (la carga la primera vez: FUN_00459b66).</summary>
	public static Configuracion Actual => actual ??= Cargar();

	/// <summary>DAT_004c835a, las opciones de la partida del programa: FUN_00409674 las arma de la configuración al arrancar (0x80 «con rangos» con
	/// DAT_004d3601 &amp; 0x10, 0x800 servicios a aliados sin DAT_004d3601 &amp; 0x20); el interruptor de rangos (FUN_00409648) cambia 0x80 junto con la
	/// configuración, y empezar un escenario de campaña (FUN_00441059, FUN_004410d8) o «Play» (FUN_00441cdb) lo encienden sin tocarla: queda así
	/// el resto de la sesión.</summary>
	public static ushort OpcionesPartida { get => opciones ??= OpcionesIniciales(); set => opciones = value; }
	static ushort? opciones;

	static ushort OpcionesIniciales()
	{
		var b = Actual.Bytes[0x41];
		return (ushort)(((b & 0x10) != 0 ? 0x80 : 0) | ((b & 0x20) == 0 ? 0x800 : 0));
	}

	/// <summary>DAT_004c835a &amp; 0x80: la partida se juega con rangos (ejército del perfil y veteranos).</summary>
	public static bool ConRangos => (OpcionesPartida & 0x80) != 0;

	/// <summary>FUN_00409648: enciende o apaga los rangos en las opciones de la sesión y en la configuración (DAT_004d3601 &amp; 0x10).</summary>
	public static void Rangos(bool encender)
	{
		OpcionesPartida = (ushort)(encender ? OpcionesPartida | 0x80 : OpcionesPartida & 0xff7f);
		Actual.Bytes[0x41] = (byte)(encender ? Actual.Bytes[0x41] | 0x10 : Actual.Bytes[0x41] & ~0x10);
		Grabar();   // FUN_004599ac
	}

	/// <summary>DAT_004d35b4 al grabar: «ARSENAL2.D» (FUN_004594ed) en sus 12 bytes.</summary>
	static byte[] Version => System.Text.Encoding.Latin1.GetBytes(DatosInfra.VersionActual).Concat(new byte[12]).Take(12).ToArray();

	static Configuracion Cargar()
	{
		var c = new Configuracion();
		c.PorOmision();
		if (!c.Leer(disco, "", null))
		{
			// NOTA DEL REMAKE (decisión del proyecto): sin archivo, la partida arranca en Full HD (el exe, en 640 × 480)
			(c.AnchoPantalla, c.AltoPantalla) = (1920, 1080);
			// la configuración del remake anterior (user://configuracion.txt = el archivo del perfil en uso) pasa al +0x00 una vez
			var viejo = Path.Combine(OS.GetUserDataDir(), "configuracion.txt");
			if (File.Exists(viejo))
			{
				Escribir(c, File.ReadAllText(viejo).Trim());
				c.Grabar(disco, Version, "");
				File.Delete(viejo);
			}
		}

		return c;
	}

	/// <summary>FUN_004599ac: la configuración al disco.</summary>
	public static void Grabar() => Actual.Grabar(disco, Version, "");

	/// <summary>Pruebas: quita el archivo para comprobar que el cierre del programa lo vuelve a grabar.</summary>
	public static void BorrarArchivo() => disco.Quitar(Configuracion.Archivo);

	/// <summary>DAT_004d35c0 (+0x00, 0x1e bytes con su 0): el archivo del perfil en uso.</summary>
	public static string Perfil
	{
		get
		{
			var b = Actual.Bytes;
			var n = System.Array.IndexOf(b, (byte)0, 0, 0x1e);
			return System.Text.Encoding.Latin1.GetString(b, 0, n < 0 ? 0x1e : n);
		}
		set => Escribir(Actual, value);
	}

	static void Escribir(Configuracion c, string perfil)
	{
		System.Array.Clear(c.Bytes, 0, 0x1e);
		var b = System.Text.Encoding.Latin1.GetBytes(perfil ?? "");
		System.Array.Copy(b, c.Bytes, System.Math.Min(b.Length, 0x1d));
	}
}
