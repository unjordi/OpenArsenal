using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenArsenal.Presentacion.Widgets;
using Panel = OpenArsenal.Presentacion.Widgets.Panel;

namespace OpenArsenal.Godot.Vista;

/// <summary>El arnés de botones de la partida (clave de prueba «botones» = hud): con la partida en marcha y la interfaz asentada pulsa (vslot 0xf4) cada widget
/// hoja del HUD con acción y anota qué ventanas nuevas deja en la raíz (<c>abre &lt;clase&gt; &lt;id&gt;</c>), si es una pregunta o aviso con el texto que muestra y los
/// botones que tiene, o <c>sin ventana</c>; cierra lo que abrió antes de seguir. Escribe
/// <c>[boton] hud &lt;n&gt; 0x&lt;id&gt; &lt;clase&gt; → &lt;efecto&gt;</c> y <c>[boton] hud: n botones pulsados</c>.</summary>
public sealed class ProbarHud
{
	readonly Interfaz ui;
	readonly Action cerrar;
	int cuadros, siguiente, pulsados;
	List<Win> hojas;
	HashSet<Win> previos;

	public ProbarHud(Interfaz u, Action cerrarJuego) { ui = u; cerrar = cerrarJuego; }

	static readonly string[] Contenedores = { "FolderObj", "DrawerObj", "SlidePanelObj", "PanelObj", "TabPanelObj", "ClipPanelObj", "PanelRecortadoObj", "ScrollPanelObj", "FolderIndexObj" };

	static IEnumerable<Win> Todos(Win w) => new[] { w }.Concat(w is Panel p ? p.Hijos.Valores().ToList().SelectMany(Todos) : Enumerable.Empty<Win>());

	static IEnumerable<Win> Hojas(Win w) =>
		w is Panel p && p.Hijos.Cuenta > 0 ? p.Hijos.Valores().ToList().SelectMany(Hojas) : new[] { w };

	public void Cuadro()
	{
		if (++cuadros < 200) return;
		if (hojas == null)
		{
			hojas = ((Panel)ui.Raiz).Hijos.Valores().ToList().SelectMany(Hojas).ToList();
			GD.Print($"[boton] hud: {hojas.Count} widgets hoja");
		}

		if (siguiente >= hojas.Count)
		{
			GD.Print($"[boton] hud: {pulsados} botones pulsados");
			cerrar();
			siguiente = int.MaxValue / 2;
			return;
		}

		if (siguiente < 0 || siguiente > hojas.Count) return;
		var w = hojas[siguiente++];
		var raiz = (Panel)ui.Raiz;
		previos = Todos(raiz).ToHashSet();
		var cabecera = $"[boton] hud {siguiente - 1} 0x{w.Id:x} {w.Nombre()}";
		try { w.Accion(); }
		catch (Exception e) { GD.Print($"{cabecera} → error {e.GetType().Name}"); return; }
		pulsados++;
		var nuevos = Todos(raiz).Where(x => !previos.Contains(x) && x.Padre != null && previos.Contains(x.Padre)).ToList();   // lo nuevo de más arriba
		GD.Print($"{cabecera} → {(nuevos.Count == 0 ? "sin ventana" : "abre " + string.Join(", ", nuevos.Select(x => $"{x.Nombre()} {x.Id}").Take(8)))}");
		foreach (var n in nuevos)   // lo que abrió se da de baja con el dibujo siguiente
			n.Estado |= 1;
	}
}
