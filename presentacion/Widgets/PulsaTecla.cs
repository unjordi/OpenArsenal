using System.Collections.Generic;
using OpenArsenal.Motor.Infra;
using OpenArsenal.Presentacion.Sala;

namespace OpenArsenal.Presentacion.Widgets;

/// <summary>Lo que el aviso «pulsa una tecla» y la pantalla de campañas leen fuera de la interfaz.</summary>
public interface IPantallaCampanas
{
	/// <summary>DAT_004bb36c: el estado de la aplicación.</summary>
	int Estado { get; }
	/// <summary>DAT_004c93f8: con los bits 0xc el aviso espera la tecla.</summary>
	uint Banderas { get; }
	/// <summary>~FUN_00440a8b: las campañas del selector.</summary>
	IEnumerable<Campana> Campanas { get; }
	/// <summary>La función del exe en esa dirección (direcciones de 8 dígitos: menciones).</summary>
	System.Action Funcion(uint funcion);
}

/// <summary>Aviso «pulsa una tecla» ("HitAnyKeyObj", vtable 0x4b0684, FUN_00462d5b): Win 6 de 0xf0×0x14 centrado en x a la altura y,
/// estilo 0x400, oculto mientras corre su espera (+0x40); el texto 0x2a6 parpadea con el color (+0x44, de 0x22 a 0x2e en vaivén, paso
/// +0x48) y su acción (+0x4c) corre al pulsarlo.</summary>
public sealed class HitAnyKey : Win
{
	public ushort Espera;          // +0x40
	public int Color = 0x29;       // +0x44
	public sbyte Paso = 1;         // +0x48
	public readonly System.Action AlPulsar; // +0x4c
	readonly IPantallaCampanas datos;

	public HitAnyKey(Interfaz ui, short y, ushort espera, System.Action accion, IPantallaCampanas d)
		: base(ui, 6, (short)((ui.AnchoPantalla - 0xf0) / 2), y, 0xf0, 0x14, 0x400, 0, 6, ui.Negro, ui.Gris, ui.Blanco, ui.Negro, ui.Blanco, ui.Verde)
	{
		Estado |= 0x10;
		Espera = espera;
		AlPulsar = accion;
		datos = d;
	}

	/// <summary>vslot 0x8 (FUN_00466231).</summary>
	public override string Nombre() { Traza(0x08); return "HitAnyKeyObj"; }

	/// <summary>vslot 0x18 (FUN_00462de3): oculto, descuenta la espera (con animación) y al acabarla se muestra; el color avanza en
	/// vaivén y el texto 0x2a6 sale centrado (fuente 0xd, alineación 0xf); sin los bits 0xc de las banderas y fuera del estado 0x100 se
	/// pulsa solo.</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		if ((Estado & 0x10) != 0)
		{
			if (Espera != 0)
			{
				if (!Ui.Animar) return;
				Espera--;
				return;
			}
			Estado &= 0xffef;
		}
		if (Ui.Animar)
		{
			Color += Paso;
			if ((uint)Color < 0x22) Paso = 1;
			else if ((uint)Color > 0x2e) Paso = -1;
		}
		p.TextoAlineado((X1 + 1 + X0) / 2, (Y1 + 1 + Y0) / 2, Ui.Texto(0x2a6), Ui.Paleta?.Invoke(Color) ?? (uint)Color, 0xf, 0xd);
		if ((datos.Banderas & 0xc) == 0 && datos.Estado != 0x100) Accion();
	}

	/// <summary>vslot 0xf4 (FUN_00462dd1): corre su acción y se marca para borrarse.</summary>
	public override void Accion()
	{
		Traza(0xf4);
		AlPulsar?.Invoke();
		Estado |= 1;
	}
}

/// <summary>La pantalla de campañas (FUN_00440bbc, FUN_00440bab, FUN_00440b97).</summary>
public static class PantallaCampanas
{
	/// <summary>FUN_00440bbc: el selector de campañas (FilePanel, FUN_00440c0f) y el aviso «pulsa una tecla» en y = 0x1cc con espera 0x32
	/// que sale (<see cref="Salir"/>); el manejador pasa a <see cref="CadaCuadro"/>.</summary>
	public static void Abrir(Interfaz ui, IPantallaCampanas d)
	{
		var r = (Panel)ui.Raiz;
		r.Agregar(new FilePanel(ui, d.Campanas, ui.GrisOscuro));
		r.Agregar(new HitAnyKey(ui, 0x1cc, 0x32, () => Salir(ui, d), d));
		ui.Manejador = () => CadaCuadro(ui, d);
	}

	/// <summary>FUN_00440bab: con el estado 0x102 sale.</summary>
	public static void CadaCuadro(Interfaz ui, IPantallaCampanas d)
	{
		if (d.Estado == 0x102) Salir(ui, d);
	}

	/// <summary>FUN_00440b97: la transición de 0x40 a 0x40 con el modo 4 hacia ~FUN_00441e30.</summary>
	public static void Salir(Interfaz ui, IPantallaCampanas d) => Flujo.Programar(ui, 0x40, 0x40, 4, d.Funcion(0x00441e30));
}
