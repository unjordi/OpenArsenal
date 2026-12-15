using System.Collections.Generic;
using System.IO;
using Godot;
using OpenArsenal.Motor.Infra;
using OpenArsenal.Presentacion.Sala;

namespace OpenArsenal.Godot.Juego;

/// <summary>Las partidas guardadas y los mapas del editor del jugador: cada uno es un archivo suelto y plano («.gam», «.map») en la carpeta
/// de partidas (user://partidas). NOTA DEL REMAKE: el exe los empaqueta como registro (FUN_004028c6) y los integra a arsenal2.far
/// (FUN_00402e67); aquí no se encapsulan (criterio: fiel al juego, no a sus mecanismos de empaquetado). Lo que un jugador ya tenga en un
/// arsenal2.far (el de su carpeta de datos) se lista y se abre, pero no se escribe ahí.</summary>
public static class PartidasGuardadas
{
	/// <summary>El arsenal2.far de la carpeta de datos del jugador: solo de lectura.</summary>
	public static string Far => Path.Combine(OS.GetUserDataDir(), "arsenal2.far");

	/// <summary>El prefijo de una ruta de partida que vive dentro de arsenal2.far («arsenal2.far|01saved.gam»).</summary>
	const string EnFar = "arsenal2.far|";

	/// <summary>La carpeta de las partidas y los mapas del jugador.</summary>
	public static string Carpeta
	{
		get
		{
			var c = Path.Combine(OS.GetUserDataDir(), "partidas");
			Directory.CreateDirectory(c);
			return c;
		}
	}

	/// <summary>DAT_004d6688: el nombre de la partida abierta, sin extensión ("" = sin nombre). Lo pone el selector al cargar
	/// (FUN_004407d2) y el guardado en una ficha (FUN_0043f857); sobrevive al cambio de escena.</summary>
	public static string Nombre = "";

	/// <summary>Las rutas relativas cuelgan de la carpeta de partidas; la carpeta "" lista sus archivos.</summary>
	sealed class Disco : ISistemaArchivosEscritura
	{
		static string R(string r) => Path.IsPathRooted(r) ? r : Path.Combine(PartidasGuardadas.Carpeta, r);

		public IEnumerable<(string Nombre, uint Atributos)> Carpeta(string d)
		{
			var c = R(d);
			if (!Directory.Exists(c))
				return null;
			var l = new List<(string, uint)>();
			foreach (var f in Directory.GetFiles(c))
				l.Add((Path.GetFileName(f), 0u));
			return l;
		}

		public byte[] Leer(string r) => File.Exists(R(r)) ? File.ReadAllBytes(R(r)) : null;
		public void Escribir(string r, byte[] d) => File.WriteAllBytes(R(r), d);
		public bool Quitar(string r) { if (!File.Exists(R(r))) return false; File.Delete(R(r)); return true; }
		public bool Renombrar(string a, string b) { if (!File.Exists(R(a)) || File.Exists(R(b))) return false; File.Move(R(a), R(b)); return true; }
	}

	static readonly Disco disco = new();

	/// <summary>FUN_00403674 al arrancar (de FUN_00403803): los .gam y .map sueltos que el exe empaquetó (una partida del juego original que el
	/// jugador dejó en la carpeta) toman el nombre de su cabecera. NOTA DEL REMAKE: no se integran al .far ni se recorta a 50 .agf.</summary>
	public static void AlArrancar()
	{
		MantenimientoArchivos.RenombrarSueltos(disco, "*.gam");
		MantenimientoArchivos.RenombrarSueltos(disco, "*.map");
	}

	/// <summary>FUN_00432e95: la partida o el mapa en su archivo suelto <paramref name="ruta"/> (relativa a la carpeta de partidas), plano.</summary>
	public static void Escribir(string ruta, byte[] contenido) => disco.Escribir(ruta, contenido);

	/// <summary>La ruta completa de un archivo de la carpeta de partidas.</summary>
	public static string Ruta(string nombre) => Path.Combine(Carpeta, nombre);

	/// <summary>FUN_00402c9b del selector: borra la partida suelta con ese nombre; lo que está en arsenal2.far no se toca.</summary>
	public static void Borrar(string nombre) => disco.Quitar(nombre);

	/// <summary>FUN_00403411(patrón, 0x23, «arsenal2.far») como lo pide el selector (<see cref="GamePanel.QueListar"/>): los sueltos de la carpeta de
	/// partidas y los del .far del jugador, en minúsculas y ordenados.</summary>
	public static List<string> Lista(string patron)
	{
		var l = new ListaArchivos();
		Listado.Listar(l, patron, 0x23, Far, disco);
		return new List<string>(l.Elementos);
	}

	/// <summary>Lo que el selector abre (FUN_004016a2 / FUN_00401ae4 sobre la carpeta de partidas y el .far) y la ficha de lo abierto
	/// (FUN_0043f661 con la vista previa); la ruta de la ficha queda como «arsenal2.far|nombre» si salió del .far.</summary>
	public sealed class ArchivosSelector : IArchivosSelector
	{
		ArchivoAdf ultimo;
		bool delFar;

		public bool AbrirSuelto(string nombre)
		{
			var a = new ArchivoAdf();
			if (!a.AbrirSuelto(nombre, Carpeta + Path.DirectorySeparatorChar, disco.Leer))
				return false;
			(ultimo, delFar) = (a, false);
			return true;
		}

		public bool AbrirEnFar(string nombre)
		{
			var far = disco.Leer(Far);
			var a = new ArchivoAdf();
			if (far == null || !a.AbrirEnAdf(nombre, far))
				return false;
			(ultimo, delFar) = (a, true);
			return true;
		}

		public object Entrada()
		{
			if (ultimo == null)
				return null;
			EntradaPartida e;
			try { e = EntradaPartida.Leer(ultimo, 3); }
			catch (System.Exception) { return null; }
			if (e == null)
				return null;
			var contenido = ultimo.Contenido[..ultimo.Tamano];
			e.Archivo = delFar ? EnFar + e.Archivo : e.Archivo;
			e.VistaPrevia = SelectorJuego.VistaPrevia(contenido);
			return e;
		}
	}

	/// <summary>El nombre de archivo de una ficha (lo que sigue a «arsenal2.far|»).</summary>
	public static string NombreDe(string archivo) => archivo.StartsWith(EnFar) ? archivo[EnFar.Length..] : Path.GetFileName(archivo);

	/// <summary>Si el escenario o la partida existe: en arsenal2.far del jugador («arsenal2.far|nombre») o como archivo.</summary>
	public static bool Existe(string ruta)
	{
		try { return Bytes(ruta).Length > 0; }
		catch (System.Exception) { return false; }
	}

	/// <summary>Los bytes de un escenario o partida: de arsenal2.far del jugador («arsenal2.far|nombre») o de un archivo, plano o empaquetado por
	/// el exe (FUN_004028c6, se lee descomprimido con FUN_00401a1b). Una ruta sin carpeta es de la carpeta de partidas.</summary>
	public static byte[] Bytes(string ruta)
	{
		if (!ruta.StartsWith(EnFar))
		{
			var completa = Path.IsPathRooted(ruta) ? ruta : Path.Combine(Carpeta, ruta);
			var s = new ArchivoAdf();
			var dir = Path.GetDirectoryName(completa) + Path.DirectorySeparatorChar;
			if (!s.AbrirSuelto(Path.GetFileName(completa), dir, n => File.Exists(n) ? File.ReadAllBytes(n) : null))
				throw new FileNotFoundException($"[PartidasGuardadas] {ruta}: no existe");
			return s.Contenido[..s.Tamano];
		}

		var a = new ArchivoAdf();
		var far = disco.Leer(Far);
		if (far == null || !a.AbrirEnAdf(ruta[EnFar.Length..], far))
			throw new FileNotFoundException($"[PartidasGuardadas] {ruta}: no está en {Far}");
		return a.Contenido[..a.Tamano];
	}
}
