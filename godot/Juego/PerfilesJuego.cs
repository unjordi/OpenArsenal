using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Godot;
using OpenArsenal.Logica.Puntuacion;
using OpenArsenal.Presentacion.Widgets;

namespace OpenArsenal.Godot.Juego;

/// <summary>La pantalla de perfiles del jugador (FUN_004603c2) sobre los perfiles .apf del usuario (<c>user://perfiles</c>; los .apf de la copia
/// original no se tocan) y la configuración (<see cref="ConfiguracionJuego"/>: el archivo del perfil en uso es DAT_004d35c0). Las naciones y sus
/// bases de nombres salen de recursos/V2/datos/nombres/*.nam.</summary>
public sealed class PerfilesJuego : IPantallaPerfiles
{
	readonly FlujoJuego f;
	readonly string dir = Path.Combine(OS.GetUserDataDir(), "perfiles");
	readonly List<string> bases = new();
	readonly List<string[]> nombres = new();
	List<(string Archivo, PerfilApf Perfil)> entradas = new();
	string configuracion = "";

	public PerfilesJuego(FlujoJuego flujo)
	{
		f = flujo;
		var nam = Directory.GetFiles(Path.Combine(Datos.V2(), "datos", "nombres"), "*.nam").OrderBy(x => Path.GetFileName(x), StringComparer.Ordinal)
			.Select(x => File.ReadAllText(x, System.Text.Encoding.Latin1).Replace("\r", "").Split('\n')).ToList();
		Naciones = nam.Select(l => l[1]).ToList();
		nombres = nam.Select(l => l.Skip(2).Where(x => x.Trim().Length > 0).ToArray()).ToList();
		Directory.CreateDirectory(dir);
		Recargar();
		if (BanderasPruebas.Texto("perfil") is { } jugador)
			SembrarPerfilDePrueba(jugador);
	}

	/// <summary>Pruebas (herramientas/probar-instalador-linux.sh): si no hay perfil configurado, crea el del jugador dado con los valores iniciales y lo deja
	/// como el de la configuración, para que el arranque llegue al menú principal sin pasar por el alta interactiva.</summary>
	void SembrarPerfilDePrueba(string jugador)
	{
		if (HayConfiguracion())
			return;
		var p = PerfilApf.Inicial();
		AltaPerfil.Copiar(p.Jugador, jugador);
		AltaPerfil.Copiar(p.Archivo, PerfilApf.NombreNuevo(jugador, q => Directory.GetFiles(dir, q).Length));
		File.WriteAllBytes(Path.Combine(dir, PerfilApf.Texto(p.Archivo)), p.Escribir());
		configuracion = PerfilApf.Texto(p.Archivo);
		GuardarConfiguracion();
		Recargar();
	}

	/// <summary>El perfil en uso (el de la configuración), o null si no hay: lo que la partida y su fin leen del jugador.</summary>
	public static PerfilApf EnUso()
	{
		var nombre = ConfiguracionJuego.Perfil;
		if (nombre.Length == 0) return null;
		var archivo = Path.Combine(OS.GetUserDataDir(), "perfiles", nombre);
		if (!File.Exists(archivo)) return null;
		var naciones = Directory.GetFiles(Path.Combine(Datos.V2(), "datos", "nombres"), "*.nam").OrderBy(x => Path.GetFileName(x), StringComparer.Ordinal)
			.Select(x => File.ReadAllText(x, System.Text.Encoding.Latin1).Replace("\r", "").Split('\n')[1]).ToList();
		return PerfilApf.Leer(File.ReadAllBytes(archivo), n =>
		{
			var i = naciones.FindIndex(x => string.Equals(x, PerfilApf.Texto(n), StringComparison.OrdinalIgnoreCase));
			return (byte)Math.Max(i, 0);
		});
	}

	byte Nacion(byte[] nombre)
	{
		var n = PerfilApf.Texto(nombre);
		var i = Naciones.ToList().FindIndex(x => string.Equals(x, n, StringComparison.OrdinalIgnoreCase));
		return (byte)Math.Max(i, 0);
	}

	/// <summary>FUN_0045d900: lee los .apf del usuario.</summary>
	void Recargar()
	{
		entradas = Directory.GetFiles(dir, "*.apf").OrderBy(x => x, StringComparer.Ordinal)
			.Select(x => (Path.GetFileName(x), PerfilApf.Leer(File.ReadAllBytes(x), Nacion))).ToList();
	}

	/// <summary>Hay un perfil configurado y su archivo existe (FUN_0045d821 lo carga al perfil en curso).</summary>
	public bool HayConfiguracion()
	{
		var archivo = ConfiguracionJuego.Perfil;
		return archivo.Length > 0 && File.Exists(Path.Combine(dir, archivo));
	}

	/// <summary>FUN_0045d821: el perfil de la configuración pasa al perfil en curso.</summary>
	public void CargarConfiguracion()
	{
		if (!HayConfiguracion())
			return;
		var archivo = ConfiguracionJuego.Perfil;
		configuracion = archivo;   // el perfil en uso: es lo que grabará FUN_004599ac
		Copiar(PerfilApf.Leer(File.ReadAllBytes(Path.Combine(dir, archivo)), Nacion), Perfil);
		Purgar();
	}

	/// <summary>FUN_0045d777, al cargar el perfil: quita las citaciones con más de 100 puntos por segundo (cada una a removed.txt con su fecha,
	/// FUN_00471fd5), resta su suma del total, recalcula el rango y graba el perfil (FUN_0045cfe8). NOTA DEL REMAKE: el exe escribe cada línea con
	/// «%s %s %i %s» (su segundo argumento lo da FUN_004717a0 con los segundos de la citación); aquí «jugador, segundos, puntos, ciudad».</summary>
	void Purgar()
	{
		var estado = Perfil.AEstado();
		var (grabar, quitadas) = OpenArsenal.Motor.Partida.PurgarPerfil(estado);
		foreach (var (puntos, segundos, ciudad) in quitadas)
			OpenArsenal.Motor.Infra.Bitacora.LineaConFecha(ConfiguracionJuego.Disco, "removed.txt",
				$"{PerfilApf.Texto(Perfil.Jugador)} {segundos} {puntos} {ciudad}", DateTime.Now);
		if (!grabar)
			return;
		Perfil.DesdeEstado(estado);
		File.WriteAllBytes(Path.Combine(dir, PerfilApf.Texto(Perfil.Archivo)), Perfil.Escribir());
	}

	/// <summary>Pruebas: quita el archivo de configuración para comprobar que el cierre del programa lo vuelve a grabar.</summary>
	public void BorrarConfiguracionDePrueba() => ConfiguracionJuego.BorrarArchivo();

	/// <summary>FUN_004599ac: la configuración al disco (con el archivo del perfil en uso en +0x00).</summary>
	public void GuardarConfiguracion()
	{
		if (configuracion.Length > 0)
			ConfiguracionJuego.Perfil = configuracion;
		ConfiguracionJuego.Grabar();
	}

	/// <summary>FUN_0045d2a1: el perfil en curso a su archivo («&lt;jugador&gt;NN.apf»).</summary>
	internal void GuardarPerfil()
	{
		if (PerfilApf.Texto(Perfil.Archivo).Length == 0)
		{
			var nombre = PerfilApf.NombreNuevo(PerfilApf.Texto(Perfil.Jugador), p => Directory.GetFiles(dir, p).Length);
			AltaPerfil.Copiar(Perfil.Archivo, nombre);
		}

		File.WriteAllBytes(Path.Combine(dir, PerfilApf.Texto(Perfil.Archivo)), Perfil.Escribir());
		Recargar();
	}

	static void Copiar(PerfilApf de, PerfilApf a)
	{
		foreach (var campo in typeof(PerfilApf).GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance))
		{
			if (campo.IsInitOnly)
			{
				if (campo.GetValue(de) is System.Collections.IList origen && campo.GetValue(a) is System.Collections.IList destino)
				{
					destino.Clear();
					foreach (var x in origen)
						destino.Add(x);
				}

				continue;
			}

			var v = campo.GetValue(de);
			campo.SetValue(a, v is byte[] b ? b.ToArray() : v);
		}
	}

	// ---- IPantallaPerfiles ----
	public IReadOnlyList<string> Perfiles => entradas.Select(e => PerfilApf.Texto(e.Perfil.Jugador)).ToList();
	public bool SinRocola => f.Mezclador.Sono;   // DAT_004d463d
	public bool ConNuevo => HayConfiguracion();

	public Action Funcion(uint funcion) => funcion switch
	{
		0x00441e30 => f.Pantalla(0x00441e30),
		0x0045d2a1 => GuardarPerfil,
		0x0045d821 => CargarConfiguracion,
		_ => () => { },
	};

	public void Audio(uint funcion, params int[] args)
	{
		switch (funcion)
		{
			case 0x0046adf1: f.Rocola?.Detener(); break;
			case 0x0046adac: f.Rocola?.Siguiente(); break;
			case 0x0046b6b1:
			case 0x0046b6ec: f.Mezclador.ReiniciarRocola(f.Rocola?.Volumen ?? 0); break;   // el canal de la rocola con el volumen de la música
		}
	}

	public uint Espera { get; set; }
	bool esperaActiva;
	public bool EsperaActiva { set => esperaActiva = value; }
	public ushort Voz { get; set; }
	/// <summary>Los cuadros que pasan en la lista de temporizadores (DAT_004d40d0 baja con el reloj).</summary>
	public void Cuadro() { if (esperaActiva && Espera > 0) Espera = Espera > 3 ? Espera - 3 : 0; }
	public PerfilApf Perfil => f.Perfil;

	/// <summary>FUN_0045d900 con −1 = la entrada «nuevo perfil»; con una entrada, el perfil de ese archivo.</summary>
	public void CopiarEntrada(int entrada)
	{
		if (entrada >= 0 && entrada < entradas.Count)
		{
			Copiar(entradas[entrada].Perfil, Perfil);
			return;
		}

		AltaPerfil.Copiar(Perfil.Jugador, "New player");
		AltaPerfil.Copiar(Perfil.Archivo, "");
		Perfil.Bytes6 = new byte[] { 0xff, 0xff, 0xff, 0xff, 0, 5 };
	}

	public string Configuracion { set => configuracion = value; }
	public IReadOnlyList<string> Naciones { get; }
	public string NombreDe(byte nacion, ushort i) => nombres[nacion][i];
	public ushort SortearNombre(byte nacion) => (ushort)(f.Azar.Siguiente(Math.Max(nombres[nacion].Length - 1, 1)) + 1);
}
