using System.Collections.Generic;

namespace OpenArsenal.Presentacion.Vista;

/// <summary>El objeto enfocado (DAT_004d6674) como lo lee el tick de la vista.</summary>
public interface IEnfocadaIndicadores
{
	/// <summary>+0x1c: su dueño.</summary>
	byte Dueno { get; }
	/// <summary>Vslot 0x84: lleva punto de reunión.</summary>
	bool ConReunion { get; }
	/// <summary>Vslot 0x1a4: su punto de reunión (la ruta +0x88 y la celda +0x82), o nada.</summary>
	(uint Ruta, ushort Celda)? PuntoReunion { get; }
	/// <summary>Vslot 0x60: pide su indicador de edificio.</summary>
	bool PideEnfoque { get; }
}

/// <summary>Lo que el tick de la vista toca fuera de esta clase.</summary>
public interface IIndicadores
{
	/// <summary>DAT_004b8090: el contador del recuento.</summary>
	int Contador { get; }
	/// <summary>La vslot 0x14 de cada edificio de la lista DAT_004c83a0, en orden.</summary>
	IReadOnlyList<System.Action> TickEdificios { get; }
	IEnfocadaIndicadores Enfocada { get; }
	/// <summary>DAT_004c835c.</summary>
	byte Local { get; }
	/// <summary>~FUN_0040f5f5: crea la capa de la ruta del grupo.</summary>
	void CrearRuta(uint ruta, ushort celda, byte dueno);
	/// <summary>~FUN_0040f45f: crea la selección del edificio enfocado.</summary>
	void CrearEnfoque(IEnfocadaIndicadores o);
}

/// <summary>FUN_0040f367 (cada cuadro de la vista).</summary>
public static class Indicadores
{
	/// <summary>Deja los dos contadores de parpadeo (DAT_004c8370 = contador % 12, DAT_004c8372 = % 6), corre el tick de cada edificio y, con el objeto
	/// enfocado: si es del jugador local y tiene punto de reunión, crea la capa de su ruta; si pide su indicador, crea el del edificio.</summary>
	public static (ushort Cada12, ushort Cada6) Actualizar(IIndicadores d)
	{
		var p12 = (ushort)(d.Contador % 12);
		var p6 = (ushort)(d.Contador % 6);
		foreach (var tick in d.TickEdificios) tick();
		var o = d.Enfocada;
		if (o != null)
		{
			if (o.Dueno == d.Local && o.ConReunion && o.PuntoReunion is { } p)
				d.CrearRuta(p.Ruta, p.Celda, o.Dueno);
			if (d.Enfocada != null && d.Enfocada.PideEnfoque)
				d.CrearEnfoque(d.Enfocada);
		}
		return (p12, p6);
	}
}
