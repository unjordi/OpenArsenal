using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenArsenal.Presentacion.Widgets;

namespace OpenArsenal.Godot.Juego;

/// <summary>El arnés de salidas (clave de prueba «botones» = salidas): desde el menú principal en reposo abre la enciclopedia, la pantalla de perfiles y la
/// de campañas, espera a que asienten, dispara su salida (el botón de salir del índice, el botón 0x12 y la tecla del aviso) y espera a que el juego vuelva
/// al menú principal en reposo. Escribe <c>[boton] salida &lt;pantalla&gt; → menú principal</c> (o «no vuelve») y <c>[boton] salidas: n pantallas</c>;
/// <c>herramientas/botones-esperados.py salidas</c> lo compara con <c>Widgets/datos/destinos-salidas.json</c> (<c>widgets-exe.py destinos-salidas</c>:
/// las tres salidas del exe siguen con FUN_00441e30, el menú principal).</summary>
public sealed class ProbarSalidas
{
	readonly FlujoJuego flujo;
	readonly Interfaz ui;
	readonly (string Nombre, uint Pantalla, int Asentar, Action<Interfaz> Salir)[] pantallas;
	int indice, fase, cuadros, reposo;
	string transicion;

	public ProbarSalidas(FlujoJuego f, Interfaz u)
	{
		flujo = f; ui = u;
		pantallas = new (string, uint, int, Action<Interfaz>)[]
		{
			("enciclopedia", 0x0041c5a2, 220, i => ((OpenArsenal.Presentacion.Widgets.Panel)((OpenArsenal.Presentacion.Widgets.Panel)i.Raiz).Hijos.Valores().First(w => w.Nombre() == "BobinoObj")).Hijos.Valores().ElementAt(5).Accion()),
			("perfiles", 0x004603c2, 400, i => { var b = (OpenArsenal.Presentacion.Widgets.Button)i.BuscarId(0x12); b.AlPulsar(b); }),
			("campañas", 0x00440bbc, 120, i => { if (i.Raiz is OpenArsenal.Presentacion.Widgets.Panel p && p.Hijos.Valores().OfType<HitAnyKey>().FirstOrDefault() is { } h) h.Accion(); }),
			("solo-game", 0x0044f8b8, 150, i => { var palanca = ((OpenArsenal.Presentacion.Widgets.Panel)i.Raiz).Hijos.Valores().OfType<OpenArsenal.Presentacion.Sala.VideoRack>().First().Palanca; var b = palanca.Hijos.Valores().OfType<OpenArsenal.Presentacion.Widgets.Button>().First(x => x.Id == 0x27); b.AlPulsar(b); }),
		};
	}

	bool EnMenu() => ui.BuscarId(0x81) is BtmCylinder && ui.Manejador == flujo.PantallaSinRastro(0x004414b6);

	public void Cuadro()
	{
		if (indice >= pantallas.Length)
			return;
		var (nombre, direccion, asentar, salir) = pantallas[indice];
		switch (fase)
		{
			case 0:   // el menú principal en reposo
				if (!EnMenu()) { reposo = 0; return; }
				if (++reposo < 10) return;
				((OpenArsenal.Presentacion.Widgets.Panel)ui.Raiz).MarcarHijos();   // como al salir del menú (FUN_0047d834): el dibujo siguiente da de baja sus widgets
				ui.Manejador = null; ui.Transicion = null;
				fase = 3; cuadros = 0;
				return;
			case 3:
				if (++cuadros < 3) return;
				flujo.PantallaSinRastro(direccion)();
				fase = 1; cuadros = 0;
				return;
			case 1:   // la pantalla asienta
				if (++cuadros < asentar) return;
				try { salir(ui); transicion = ui.Transicion == null ? "sin transición" : $"transición {ui.Transicion.Actual:x} {ui.Transicion.Destino:x} {ui.Transicion.Modo}"; fase = 2; cuadros = 0; }
				catch (Exception e) { GD.Print($"[boton] salida {nombre} → no se pudo disparar: {e.GetType().Name}"); Siguiente(); }
				return;
			case 2:   // vuelve al menú principal
				reposo = EnMenu() ? reposo + 1 : 0;
				if (reposo >= 10) { GD.Print($"[boton] salida {nombre} → menú principal · {transicion}"); Siguiente(); }
				else if (++cuadros > 900) { GD.Print($"[boton] salida {nombre} → no vuelve (pantalla {flujo.NombrePantalla}, cilindro {ui.BuscarId(0x81)?.GetType().Name}, transición {ui.Transicion != null}, manejador nulo {ui.Manejador == null})"); Siguiente(); }
				return;
		}
	}

	void Siguiente()
	{
		indice++; fase = 0; reposo = 0;
		if (indice >= pantallas.Length)
		{
			GD.Print($"[boton] salidas: {pantallas.Length} pantallas");
			flujo.Cerrar();
		}
	}
}
