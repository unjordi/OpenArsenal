using System;
using OpenArsenal.Motor.Generador;
using OpenArsenal.Motor.Infra;

namespace OpenArsenal.Presentacion.Widgets;

/// <summary>La captura de pantalla (FUN_0045cc0d, Control + 0x111 = Teclado.Capturas): el siguiente «screenNN» de la carpeta del juego, el rótulo
/// con contorno en la esquina, el .pcx de la pantalla con su paleta, el aviso con el nombre y el sonido 0x44.</summary>
public static class Captura
{
	public const string Patron = "screen??.pcx";
	public const string Rotulo = "www.tacticalsoft.com";

	/// <summary>FUN_00403411(«screen??.pcx», 5) y el número que sigue: los dígitos del nombre del último de la lista tras «screen» (FUN_00471999: ignora
	/// lo que no es dígito); si es mayor que 0 parte de él, se le suma 1 y pasado 99 vuelve a 0. «screen%02u» (sin extensión: el escritor la agrega).</summary>
	public static string Nombre(ListaArchivos lista, ISistemaArchivos fs)
	{
		Listado.Listar(lista, Patron, 5, "arsenal2.adf", fs);
		var n = 0;
		if (lista.Elementos.Count > 0)
		{
			var ultimo = lista.Elementos[^1];
			var d = 0;
			foreach (var c in ultimo.Length > 6 ? ultimo[6..] : "")
				if (c is >= '0' and <= '9')
					d = c - '0' + d * 10;
			if (d > 0)
				n = d;
		}

		if (++n > 99)
			n = 0;
		return $"screen{n:00}";
	}

	/// <summary>FUN_0041dd47(ancho − 2, alto − 2, «www.tacticalsoft.com», DAT_004d3988, alineación 10, fuente 7): el rótulo de la esquina; lo dibuja
	/// <paramref name="rotular"/> (x, y, texto, color, alineación, fuente) sobre la pantalla antes de volcarla.</summary>
	public static void Rotular(Interfaz ui, Action<int, int, string, uint, byte, byte> rotular) =>
		rotular(ui.AnchoPantalla - 2, ui.AltoPantalla - 2, Rotulo, ui.Blanco, 10, 7);

	/// <summary>FUN_0045c8ed: «&lt;nombre&gt;.pcx» con los píxeles de la pantalla (ancho × alto) y la paleta (768 bytes).</summary>
	public static void Guardar(ISistemaArchivosEscritura fs, string nombre, byte[] pixeles, int ancho, int alto, byte[] paleta) =>
		fs.Escribir(nombre + ".pcx", Pcx.Escribir(pixeles, ancho, alto, paleta));

	/// <summary>FUN_00443064 con DAT_004d3990 (amarillo) y el sonido 0x44 (FUN_0046b202).</summary>
	public static void Avisar(Interfaz ui, string nombre, ushort sinCelda)
	{
		Hud.AgregarMensaje(ui, nombre, ui.Amarillo, sinCelda);
		ui.Sonidos.Add((0x44, -1));
		ui.Mezclador?.Reproducir(0x44);
	}

	/// <summary>FUN_0045cc0d entera, en su orden: nombre, rótulo, archivo, aviso y sonido. <paramref name="pantalla"/> da los píxeles de la pantalla
	/// (ancho × alto de la interfaz) ya con el rótulo y su paleta.</summary>
	public static string Tomar(Interfaz ui, ISistemaArchivosEscritura fs, ListaArchivos lista, Action<int, int, string, uint, byte, byte> rotular,
		Func<(byte[] Pixeles, byte[] Paleta)> pantalla, ushort sinCelda)
	{
		var nombre = Nombre(lista, fs);
		Rotular(ui, rotular);
		var (pixeles, paleta) = pantalla();
		Guardar(fs, nombre, pixeles, ui.AnchoPantalla, ui.AltoPantalla, paleta);
		Avisar(ui, nombre, sinCelda);
		return nombre;
	}
}
