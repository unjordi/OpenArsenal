using System.Collections.Generic;

namespace OpenArsenal.Presentacion.Widgets;

/// <summary>Un modo de vídeo de la lista DAT_004c9150 (ancho, alto, … +0x10 disponible).</summary>
/// <summary>Los modos de vídeo en el texto de <c>xrandr --query</c>: los de la salida principal («connected primary»; si ninguna lo dice, la primera
/// «connected»), una línea sangrada «ANCHOxALTO …» por modo, en el orden en que salen.</summary>
public static class Xrandr
{
	/// <summary>Los modos de la salida conectada que contiene <paramref name="punto"/> (relativo a la esquina de la principal); sin él, o si ninguna lo
	/// contiene, la principal (o la primera conectada).</summary>
	public static System.Collections.Generic.List<(int W, int H)> Modos(string texto, (int X, int Y)? punto = null)
	{
		var r = new System.Collections.Generic.List<(int, int)>();
		var lineas = texto.Split('\n');
		var inicio = System.Array.FindIndex(lineas, l => l.Contains(" connected primary"));
		if (inicio < 0)
			inicio = System.Array.FindIndex(lineas, l => l.Contains(" connected"));
		if (inicio < 0)
			return r;
		if (punto is { } q && Geometria(lineas[inicio]) is var (_, _, px, py))
			for (var i = 0; i < lineas.Length; i++)
				if (lineas[i].Contains(" connected") && Geometria(lineas[i]) is var (w, h, x, y)
				    && q.X + px >= x && q.X + px < x + w && q.Y + py >= y && q.Y + py < y + h)
				{
					inicio = i;
					break;
				}

		for (var i = inicio + 1; i < lineas.Length && lineas[i].StartsWith(" "); i++)
			if (System.Text.RegularExpressions.Regex.Match(lineas[i], @"^\s+(\d+)x(\d+)") is { Success: true } m)
				r.Add((int.Parse(m.Groups[1].Value), int.Parse(m.Groups[2].Value)));
		return r;
	}

	// «WxH+X+Y» de la línea de una salida conectada (sin ella: apagada, todo 0)
	static (int W, int H, int X, int Y) Geometria(string linea) =>
		System.Text.RegularExpressions.Regex.Match(linea, @" (\d+)x(\d+)\+(-?\d+)\+(-?\d+)") is { Success: true } m
			? (int.Parse(m.Groups[1].Value), int.Parse(m.Groups[2].Value), int.Parse(m.Groups[3].Value), int.Parse(m.Groups[4].Value)) : (0, 0, 0, 0);
}

public sealed class ModoVideo
{
	public short Ancho, Alto;
	public bool Disponible;
}

/// <summary>Panel «Display Size» de la carpeta de opciones ("VideoResPanelObj"): Panel id dado de 0x78×0x47
/// en (0, 0xf) sin estilo; adentro la lista de resoluciones (ScrollPanel 0x125 de 0x6c×0x47) y sus flechas 0xb (0x6c, 0) y 0xc (0x6c, 0x3b) de 0xc×0xc con sprites 0x16b4/0x16b5.</summary>
public sealed class VideoResPanel : Panel
{
	public readonly ScrollPanel Lista;

	/// <summary>Constructor (FUN_00479507, vtable 0x4b35a8): arma la lista de resoluciones (FUN_004795ca, ScrollPanel con la vtable 0x4b36fc) y sus flechas.</summary>
	/// <param name="pantallaCompleta">NOTA DEL REMAKE: con valor, al principio de la lista el renglón «Full Screen» (hundido si es verdadero) que llama a
	/// <paramref name="alternarPantallaCompleta"/>; el exe solo corría a pantalla completa y no lo tenía.</param>
	public VideoResPanel(Interfaz ui, ushort id, IReadOnlyList<ModoVideo> modos, System.Action<Button> elegir, bool? pantallaCompleta = null, System.Action<Button> alternarPantallaCompleta = null)
		: base(ui, id, 0, 0xf, 0x78, 0x47, 0, ui.Negro, ui.Gris, ui.Blanco, 6)
	{
		Lista = new ScrollPanel(ui, 0x125, 0, 0, 0x6c, 0x47, 0, 0, true);
		short y = 0;
		if (pantallaCompleta is { } completa)
		{
			Lista.Agregar(new PantallaCompletaBtn(ui, y, alternarPantallaCompleta, completa));
			y += 0xe;
		}
		foreach (var m in modos)
		{
			Lista.Agregar(new VideoResBtn(ui, m, y, elegir));
			y += 0xe;
		}
		Lista.Recalcular();
		Agregar(Lista);
		Agregar(new ScrollBtn(ui, Lista, 0xb, 0x6c, 0, 0xc, 0xc, 0x16b4));
		Agregar(new ScrollBtn(ui, Lista, 0xc, 0x6c, 0x3b, 0xc, 0xc, 0x16b5));
	}

	/// <summary>vslot 0x8 (FUN_0047970a).</summary>
	public override string Nombre() { Traza(0x08); return "VideoResPanelObj"; }
}

/// <summary>NOTA DEL REMAKE: el interruptor «Full Screen» al principio de la lista de Display Size (como los de las carpetas, id 0x127).</summary>
public sealed class PantallaCompletaBtn : DrawerToggle
{
	public PantallaCompletaBtn(Interfaz ui, short y, System.Action<Button> alternar, bool hundido) : base(ui, 0x127, y, 0, alternar, hundido) { }

	public override void Dibujar(IPintor p)
	{
		DibujarToggle(p);
		p.TextoSombra((short)(X0 + 0x11), CentroY(), "Full Screen", (Estado & 0x20) != 0 ? Ui.Crema : Ui.Blanco, 0xd, Fuente, Ui.Negro);
	}
}

/// <summary>Una resolución ("VideoResBtnObj", vtable 0x4b3868): radio id 0x124 en (0x10, y) hundido si es el modo vigente
/// (DAT_004c9194 × DAT_004c9198), con su modo en +0x48.</summary>
public sealed class VideoResBtn : DrawerRadio
{
	public readonly ModoVideo Modo;

	// FUN_0047965a: constructor de VideoResBtn
	public VideoResBtn(Interfaz ui, ModoVideo modo, short y, System.Action<Button> elegir)
		: base(ui, 0x124, y, 0, elegir, modo.Ancho == ui.AnchoPantalla && modo.Alto == ui.AltoPantalla)
	{
		Modo = modo;
	}

	/// <summary>vslot 0x8 (FUN_004796a8).</summary>
	public override string Nombre() { Traza(0x08); return "VideoResBtnObj"; }

	/// <summary>vslot 0x18 (FUN_004796ae): como el interruptor y encima «ancho x alto» («%i x %i») con sombra en X0 + 0x11, alineado 0xd, en blanco o
	/// rojo si el modo no está disponible.</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		DibujarToggle(p);
		uint color = Modo.Disponible ? Ui.Blanco : Ui.Rojo;
		p.TextoSombra((short)(X0 + 0x11), CentroY(), $"{Modo.Ancho} x {Modo.Alto}", color, 0xd, Fuente, Ui.Negro);
	}
}
