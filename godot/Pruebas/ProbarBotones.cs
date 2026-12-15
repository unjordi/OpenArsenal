using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenArsenal.Presentacion.Widgets;

namespace OpenArsenal.Godot.Juego;

/// <summary>El arnés de botones (clave de prueba «botones» = nombre de la pantalla): con la pantalla en reposo pulsa uno a uno cada widget con acción, deja que la
/// acción abra su destino y escribe <c>[boton] &lt;pantalla&gt; p&lt;página&gt; &lt;id&gt; FUN_&lt;acción del exe&gt; → &lt;destino&gt;</c>, con el destino como <c>FUN_&lt;pantalla del exe&gt; &lt;nombre&gt;</c>
/// (la pantalla que la acción pidió a <see cref="FlujoJuego.Pantalla"/> y la que de verdad abrió), <c>página n</c> (el cilindro cambia de página) o <c>sin acción</c>.
/// Al final escribe <c>[boton] &lt;pantalla&gt;: n botones pulsados</c> y cierra el juego. <c>herramientas/botones-esperados.py</c> compara esas líneas con el volcado del exe
/// (<c>widgets-exe.py menu</c>) y <c>recorridos-sin-ventana.sh botones menu-principal</c> lo corre.
/// Pantallas: <c>menu-principal</c>. Los botones de lengua (<see cref="LangButton"/>) los cubren los casos <c>lengua-*</c> del recorrido, que sí esperan el cambio de idioma.</summary>
public sealed class ProbarBotones
{
	readonly FlujoJuego flujo;
	readonly Interfaz ui;
	readonly string pantalla;
	List<(int Pagina, ushort Id, uint Fun)> botones;
	int siguiente, reposo;

	ProbarBotones(FlujoJuego f, Interfaz u, string nombre) { flujo = f; ui = u; pantalla = nombre; }

	public static ProbarBotones De(FlujoJuego f, Interfaz u, string nombre)
	{
		if (nombre == "menu-principal")
			return new ProbarBotones(f, u, nombre);
		GD.PrintErr($"[boton] pantalla desconocida «{nombre}» (hay: menu-principal)");
		return null;
	}

	/// <summary>El menú principal en reposo: los cilindros llegaron y la pantalla espera las teclas del diálogo (FUN_004414b6).</summary>
	bool EnReposo() => ui.BuscarId(0x81) is BtmCylinder && ui.Manejador == flujo.PantallaSinRastro(0x004414b6);

	public void Cuadro()
	{
		if (!EnReposo()) { reposo = 0; return; }
		if (++reposo < 10)
			return;
		reposo = 0;
		var cilindro = (BtmCylinder)ui.BuscarId(0x81);
		if (botones == null)
		{
			botones = new();
			for (var pagina = 1; pagina <= 6; pagina++)
			{
				cilindro.Pagina = (byte)pagina;
				cilindro.Armar();
				foreach (var b in cilindro.Hijos.Valores().OfType<CylButton>().Where(b => b is not LangButton && (b.Estado & 1) == 0))
					botones.Add((pagina, b.Id, b.Funcion));
			}

			cilindro.Pagina = 1;
			cilindro.Armar();
			return;
		}

		if (siguiente >= botones.Count)
		{
			GD.Print($"[boton] {pantalla}: {botones.Count} botones pulsados");
			flujo.Cerrar();
			return;
		}

		Pulsar(cilindro, botones[siguiente++]);
	}

	void Pulsar(BtmCylinder cilindro, (int Pagina, ushort Id, uint Fun) item)
	{
		cilindro.Pagina = (byte)item.Pagina;
		cilindro.Armar();
		var boton = cilindro.Hijos.Valores().OfType<CylButton>().Last(b => b.Id == item.Id && b.Funcion == item.Fun);
		var cabecera = $"[boton] {pantalla} p{item.Pagina} 0x{item.Id:x} FUN_{item.Fun:x8}";
		flujo.Pedidas = new List<uint>();
		ui.Transicion = null;
		boton.AlPulsar?.Invoke(boton);
		var pedidas = flujo.Pedidas;
		flujo.Pedidas = null;
		if (boton.AlPulsar == null)
		{
			GD.Print($"{cabecera} → sin acción");
			return;
		}

		if (ui.Transicion?.Siguiente is { } abrir && pedidas.Count > 0)
		{
			var funcion = pedidas[^1];
			ui.Manejador = null;
			abrir();   // la transición del exe (cerrar la pantalla y seguir) termina aquí: lo que sigue es la pantalla destino
			GD.Print($"{cabecera} → FUN_{funcion:x8} {flujo.NombreAbierto}");
			flujo.VolverAlMenuDePrueba();
		}
		else if (cilindro.Pagina != 0)
			GD.Print($"{cabecera} → página {cilindro.Pagina}");
		else
			GD.Print($"{cabecera} → sin destino");
	}
}
