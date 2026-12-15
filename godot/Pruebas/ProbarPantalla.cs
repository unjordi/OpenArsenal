using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenArsenal.Presentacion.Widgets;
using Panel = OpenArsenal.Presentacion.Widgets.Panel;

namespace OpenArsenal.Godot.Juego;

/// <summary>El arnés de botones de las pantallas que se abren desde el menú principal (clave de prueba «botones» = enciclopedia, perfiles, campañas, creditos,
/// records, selector, acuerdo-editor): abre la pantalla como el menú (marca los hijos de la raíz y pide su función), espera a que asiente y pulsa
/// (vslot 0xf4) cada widget hoja, uno por pantalla abierta. Tras cada pulsación clasifica el efecto: <c>menú principal</c> (vuelve), <c>pantalla &lt;nombre&gt;</c>
/// (abre otra), <c>cambia el manejador</c> (la pantalla pasa a otro paso) o <c>sin cambio</c>; y escribe
/// <c>[boton] &lt;pantalla&gt; &lt;n&gt; 0x&lt;id&gt; &lt;clase&gt; → &lt;efecto&gt;</c> y al final <c>[boton] &lt;pantalla&gt;: n botones pulsados</c>.
/// <c>herramientas/botones-esperados.py</c> lo compara con lo que el exe hace en cada botón.</summary>
public sealed class ProbarPantalla
{
	public static readonly Dictionary<string, (uint Direccion, string Nombre)> Pantallas = new()
	{
		["enciclopedia"] = (0x0041c5a2, "enciclopedia"),
		["perfiles"] = (0x004603c2, "perfiles"),
		["campanas"] = (0x00440bbc, "campañas"),
		["creditos"] = (0x00441493, "créditos"),
		["records"] = (0x00465ff2, "records"),
		["selector"] = (0x004408f8, "selector"),
		["acuerdo-editor"] = (0x00441c7e, "acuerdo del editor"),
	};

	readonly FlujoJuego flujo;
	readonly Interfaz ui;
	readonly string clave;
	readonly (uint Direccion, string Nombre) pantalla;
	int fase, cuadros, reposo, siguiente, pulsados;
	List<Win> hojas;
	System.Action manejadorAntes;
	object transicionAntes;
	string nombreAntes;

	public ProbarPantalla(FlujoJuego f, Interfaz u, string c) { flujo = f; ui = u; clave = c; pantalla = Pantallas[c]; }

	bool EnMenu() => ui.BuscarId(0x81) is BtmCylinder && ui.Manejador == flujo.PantallaSinRastro(0x004414b6);

	static readonly string[] Contenedores = { "TubeObj", "EnigmaObj", "RackLiftObj", "RackObj", "PneuObj", "PanelObj", "SlidePanelObj", "PanelRecortadoObj", "ClipPanelObj",
		"FilePanelObj", "ScrollPanelObj", "BobinoObj", "EncycloObj", "PapersObj", "SlidePanelObj", "TopCylinderObj", "BtmCylinderObj", "LetterObj", "BookObj", "GamePanelObj" };

	static IEnumerable<Win> Hojas(Win w) =>
		w is Panel p && Contenedores.Contains(w.Nombre()) && p.Hijos.Cuenta > 0 ? p.Hijos.Valores().ToList().SelectMany(Hojas) : new[] { w };

	readonly HashSet<Win> previos = new();

	static IEnumerable<Win> Todos(Win w) => new[] { w }.Concat(w is Panel p ? p.Hijos.Valores().ToList().SelectMany(Todos) : Enumerable.Empty<Win>());

	void Abrir()
	{
		previos.Clear();
		foreach (var w in Todos(ui.Raiz)) previos.Add(w);   // lo que el menú deja en la raíz hasta que se da de baja: no es de la pantalla
		((Panel)ui.Raiz).MarcarHijos();   // como al salir del menú (FUN_0047d834)
		ui.Manejador = null; ui.Transicion = null;
		fase = 1; cuadros = 0;
	}

	public void Cuadro()
	{
		switch (fase)
		{
			case 0:   // el menú principal en reposo
				if (!EnMenu()) { reposo = 0; return; }
				if (++reposo < 10) return;
				Abrir();
				return;
			case 1:
				if (++cuadros < 3) return;
				flujo.PantallaSinRastro(pantalla.Direccion)();
				fase = 2; cuadros = 0;
				return;
			case 2:   // la pantalla asienta
				if (++cuadros < 400) return;
				if (hojas == null)
					hojas = ((Panel)ui.Raiz).Hijos.Valores().ToList().SelectMany(Hojas).Where(h => !previos.Contains(h)).ToList();
				if (siguiente >= hojas.Count)
				{
					GD.Print($"[boton] {clave}: {pulsados} botones pulsados");
					flujo.Cerrar();
					fase = 9;
					return;
				}

				var w = hojas[siguiente];
				empezo = false; manejadorAntes = ui.Manejador; transicionAntes = ui.Transicion; nombreAntes = flujo.NombrePantalla;
				string cabecera = $"[boton] {clave} {siguiente} 0x{w.Id:x} {w.Nombre()}";
				try { w.Accion(); }
				catch (Exception e) { GD.Print($"{cabecera} → error {e.GetType().Name}"); siguiente++; pulsados++; Reabrir(); return; }
				pulsados++;
				cabecera_ = cabecera;
				if (ui.Transicion != null && ui.Transicion != transicionAntes)
					GD.Print($"{cabecera} ⇒ transición {ui.Transicion.Actual:x} {ui.Transicion.Destino:x} {ui.Transicion.Modo}");
				fase = 3; cuadros = 0; reposo = 0;
				if (ui.Transicion == transicionAntes && ui.Manejador != manejadorAntes)   // el manejador cambió al pulsar, sin programar una transición: el efecto es ese
				{
					GD.Print($"{cabecera_} → cambia el manejador");
					siguiente++;
					Reabrir();   // cada widget se pulsa en una pantalla recién armada, como en el volcado del exe
				}

				return;
			case 3:   // el efecto
				reposo = EnMenu() ? reposo + 1 : 0;
				string efecto = null;
				if (empezo) { efecto = "empieza la partida"; empezo = false; }
				else if (reposo >= 10) efecto = "menú principal";
				else if (flujo.NombrePantalla != nombreAntes && flujo.NombrePantalla != "-") efecto = flujo.NombrePantalla == "menú principal" ? "menú principal" : $"pantalla {flujo.NombreAbierto}";
				else if (++cuadros > (ui.Transicion != null && ui.Transicion != transicionAntes ? 400 : 20))
					efecto = ui.Transicion != null && ui.Transicion != transicionAntes ? "transición sin terminar" : ui.Manejador != manejadorAntes ? "cambia el manejador" : "sin cambio";
				if (efecto == null) return;
				GD.Print($"{cabecera_} → {efecto}");
				siguiente++;
				if (efecto == "sin cambio") { fase = 2; cuadros = 399; }   // la misma pantalla sigue abierta
				else Reabrir();
				return;
		}
	}

	string cabecera_;
	bool empezo;

	/// <summary>El botón pulsado habría abierto la partida (el flujo pidió la escena de la partida).</summary>
	public void PartidaEmpezada() => empezo = true;

	void Reabrir()
	{
		hojas = null;
		if (EnMenu()) { fase = 0; reposo = 10; }
		else { flujo.VolverAlMenuDePrueba(); fase = 0; reposo = 0; }
	}

}
