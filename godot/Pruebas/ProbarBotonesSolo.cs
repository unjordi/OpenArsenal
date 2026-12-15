using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenArsenal.Presentacion.Sala;
using OpenArsenal.Presentacion.Widgets;

namespace OpenArsenal.Godot.Juego;

/// <summary>El arnés de botones de Solo Game (clave de prueba «botones» = solo-game): con el menú principal en reposo abre la sala (FUN_0044f8b8) y pulsa
/// los ocho botones de color, «Play with Ranks» (0x9f) con su estado hundido y sin hundir y el del generador (0x10f). Escribe
/// <c>[boton] solo-game &lt;botón&gt; → …</c> con lo que cada acción deja (el color del perfil y del jugador local, la opción de rangos, el modo de partida y
/// el generador abierto) y <c>[boton] solo-game: n botones pulsados</c>; <c>herramientas/botones-esperados.py solo-game</c> lo compara con
/// <c>Sala/datos/destinos-solo-game.json</c> (<c>sala-exe.py destinos-solo-game</c>).</summary>
public sealed class ProbarBotonesSolo
{
	readonly FlujoJuego flujo;
	readonly Interfaz ui;
	int paso = -1, esperando, reposo, pulsados;
	VideoRack rack;

	public ProbarBotonesSolo(FlujoJuego f, Interfaz u) { flujo = f; ui = u; }

	bool EnReposo() => ui.BuscarId(0x81) is BtmCylinder && ui.Manejador == flujo.PantallaSinRastro(0x004414b6);

	static IEnumerable<Win> Todos(OpenArsenal.Presentacion.Widgets.Panel p)
	{
		foreach (var w in p.Hijos.Valores())
		{
			yield return w;
			if (w is OpenArsenal.Presentacion.Widgets.Panel h)
				foreach (var x in Todos(h))
					yield return x;
		}
	}

	public void Cuadro()
	{
		if (paso < 0)
		{
			if (!EnReposo()) { reposo = 0; return; }
			if (++reposo < 10) return;
			flujo.PantallaSinRastro(0x0044f8b8)();
			rack = ((OpenArsenal.Presentacion.Widgets.Panel)ui.Raiz).Hijos.Valores().OfType<VideoRack>().FirstOrDefault();
			paso = 0;
			return;
		}

		if (rack == null) { GD.PrintErr("[boton] solo-game: la sala no se abrió"); flujo.Cerrar(); return; }
		if (esperando > 0)
		{
			if (ui.BuscarId(0x10c) != null || --esperando == 0)
			{
				GD.Print($"[boton] solo-game texto10f → modo {flujo.ModoPartida} · generador {(ui.BuscarId(0x10c) != null ? "abierto" : "no abierto")}");
				pulsados++;
				GD.Print($"[boton] solo-game: {pulsados} botones pulsados");
				flujo.Cerrar();
				esperando = -1;
			}

			return;
		}

		if (esperando < 0) return;
		var todos = Todos(rack).ToList();
		if (paso < 8)
		{
			var b = todos.OfType<BotonColor>().First(x => x.Texto == paso);
			b.AlPulsar(b);
			var local = rack.Monitores[0].Elegir();
			GD.Print($"[boton] solo-game color{paso} → perfil {flujo.Perfil.Bytes6[0]} · jugador local {local?.Color}");
			pulsados++;
		}
		else if (paso < 10)
		{
			var hundido = paso == 9 ? 0x20 : 0;
			var b = todos.OfType<BotonTexto>().First(x => x.Id == 0x9f);
			b.Estado = (ushort)((b.Estado & ~0x20) | hundido);
			b.AlPulsar(b);
			GD.Print($"[boton] solo-game texto9f-{hundido:x} → rangos {(ConfiguracionJuego.ConRangos ? 1 : 0)}");
			pulsados++;
		}
		else
		{
			var b = todos.OfType<BotonTexto>().First(x => x.Id == 0x10f);
			b.AlPulsar(b);
			esperando = 400;
		}

		paso++;
	}
}
