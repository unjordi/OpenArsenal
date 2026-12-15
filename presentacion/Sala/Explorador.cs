using System.Collections.Generic;
using System.Text;
using OpenArsenal.Presentacion.Widgets;

namespace OpenArsenal.Presentacion.Sala;

/// <summary>Explorador de archivos (panel 0x108, vtable 0x4b1c90, 600 × 400 centrado, estilo 0x50; lo arma ~FUN_0046a868 junto con su
/// lista de canciones y su botón, fuera de esta pieza): su ruta (+0x50), la ruta que muestra (+0x150) y el patrón de lo que lista (+0x250).</summary>
public sealed class Explorador : Panel
{
	public string Ruta = "";            // +0x50 (char[0x100])
	public string RutaVisible = "";     // +0x150
	public readonly string Patron;      // +0x250
	readonly uint colorCarpeta;
	/// <summary>FUN_00403411 (patrón, banderas) en arsenal2.adf: los nombres de la lista global DAT_004c7b40.</summary>
	public System.Func<string, int, List<string>> Listar;
	/// <summary>GetLogicalDrives: el bit n = la unidad 'A' + n.</summary>
	public System.Func<uint> Unidades;
	/// <summary>GetDriveTypeA("X:\"): 3 = disco fijo.</summary>
	public System.Func<string, uint> TipoUnidad;
	public List<string> Lista;
	/// <summary>~FUN_0046ac16: el archivo elegido va a la lista de canciones de la rocola.</summary>
	public System.Action<string> AlElegirArchivo;

	public Explorador(Interfaz ui, string patron, uint colorCarpeta)
		: base(ui, 0x108, (short)((ui.AnchoPantalla - 600) / 2), (short)((ui.AltoPantalla - 400) / 2), 600, 400, 0x50, ui.Granate,
			ui.RojoOscuro, ui.RojoClaro, 6)
	{
		Patron = patron;
		this.colorCarpeta = colorCarpeta;
	}

	/// <summary>vslot 0x18 (FUN_0046ab83): como Panel (FUN_0047c28a) y, con sombra, el rótulo fijo «Play List» en (X0 + 0x24a, Y0 + 10) en blanco
	/// (alineación 0xe, fuente 9) y la ruta visible en (X0 + 0xe, Y0 + 10) en azul (alineación 0xd).</summary>
	public override void Dibujar(IPintor p)
	{
		base.Dibujar(p);
		p.TextoSombra(X0 + 0x24a, Y0 + 10, "Play List", Ui.Blanco, 0xe, 9, Ui.Negro);
		p.TextoSombra(X0 + 0xe, Y0 + 10, RutaVisible, Ui.Azul, 0xd, 9, Ui.Negro);
	}

	/// <summary>Lo que FUN_0046a868 añade al panel tras crearlo: marca el panel 0xbb de la carpeta para borrarlo, agrega el suyo con las canciones
	/// de la rocola (en (0x133, 0x14) de 0x117 × 0x14a, renglones de 10, estilo 0x50), el botón de cerrar 0x27 (0xfa, 0x16d, 100 × 0x14,
	/// texto 0xf, fuente 7) que corre <paramref name="alCerrar"/> (FUN_0046a7fc) y va a <paramref name="ruta"/> (FUN_0046a984).</summary>
	public void ArmarRocola(Sonido.Rocola r, string ruta, System.Action alCerrar)
	{
		Ui.MarcarId(0xbb);
		Agregar(SongPanel.ConFlechas(Ui, 0xbb, 0x133, 0x14, 0x117, 0x14a, 0x50, Ui.Negro, Ui.RojoClaro, Ui.RojoOscuro, r.Lista, 10));
		Agregar(new Button(Ui, 0x27, 0xfa, 0x16d, 100, 0x14, _ => alCerrar(), 0xf, 0x50, 0, 7, 0, false, Ui.Negro, Ui.RojoClaro, Ui.RojoOscuro, Ui.Rojo, Ui.Blanco, Ui.Verde));
		AlElegirArchivo = f => r.Agregar(f);
		Navegar(ruta);
	}

	/// <summary>FUN_0046aaf1: la ruta visible es la ruta; sin '\' es el texto 0x3d4; si no, con la fuente <paramref name="fuente"/>, mientras
	/// mida más que <paramref name="ancho"/>, lo que sigue a la primera carpeta se cambia por «\...» y el resto desde la siguiente '\' de
	/// la ruta (se detiene si ya no hay más).</summary>
	public void PonerRutaVisible(int ancho, byte fuente)
	{
		RutaVisible = Ruta;
		var p1 = Ruta.IndexOf('\\');
		if (p1 < 0)
		{
			RutaVisible = Ui.Texto(0x3d4);
			return;
		}

		Ui.Fuentes.Elegir(fuente);
		var p2 = p1;
		while (ancho < Ui.Fuentes.Ancho(Encoding.Latin1.GetBytes(RutaVisible)))
		{
			p2 = Ruta.IndexOf('\\', p2 + 1);
			if (p2 < 0)
				return;
			RutaVisible = RutaVisible[..p1] + "\\..." + Ruta[p2..];
		}
	}

	/// <summary>FUN_0046a984: va a <paramref name="ruta"/> (un «\..\» sube a la carpeta anterior), la guarda (hasta 255 caracteres), pone la
	/// ruta visible (400, fuente 9), marca la lista anterior (0x10b) y lista: sin carpeta, la raíz del patrón (banderas 2) y detrás las
	/// unidades fijas de C a I («X:\»); con carpeta, carpeta + patrón (banderas 0x11) con «..\» delante. Luego agrega la lista nueva
	/// (FUN_0046a4dd: 0x10b en (0xe, 0x14) de 0x117 × 0x14a, filas de 10).</summary>
	public void Navegar(string ruta)
	{
		var i = ruta.IndexOf("\\..\\", System.StringComparison.Ordinal);
		if (i >= 0)
		{
			ruta = ruta[..i];
			var j = ruta.LastIndexOf('\\');
			if (j >= 0)
				ruta = ruta[..(j + 1)];
		}

		Ruta = ruta.Length > 0xff ? ruta[..0xff] : ruta;
		PonerRutaVisible(400, 9);
		Ui.MarcarId(0x10b);
		if (Ruta.IndexOf('\\') < 0)
		{
			Ruta = "";
			Lista = Listar(Patron, 2);
			var u = Unidades();
			for (var c = 'C'; c < 'J'; c++)
				if ((u & (1u << (c - 'A'))) != 0 && TipoUnidad($"{c}:\\") == 3)
					Lista.Add($"{c}:\\");
		}
		else
		{
			Lista = Listar(Ruta + Patron, 0x11);
			Lista.Insert(0, "..\\");
		}

		Agregar(FileList.Crear(Ui, 0x10b, 0xe, 0x14, 0x117, 0x14a, 10, Lista, colorCarpeta));
	}
}
