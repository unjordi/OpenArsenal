using System;
using Godot;
using System.IO;
using System.Linq;
using Panel = OpenArsenal.Presentacion.Widgets.Panel;
using Button = OpenArsenal.Presentacion.Widgets.Button;
using OpenArsenal.Motor.Infra;
using EntradaPartida = OpenArsenal.Motor.Infra.EntradaPartida;
using OpenArsenal.Presentacion.Sala;
using OpenArsenal.Presentacion.Widgets;

namespace OpenArsenal.Godot.Juego;

/// <summary>El selector de escenario (GamePanel, FUN_004408f8): las fichas son los .agf de recursos/V2/mapas leídos con
/// <see cref="EntradaPartida.Leer"/> y, en Load Game, las partidas guardadas de arsenal2.far del jugador (<see cref="PartidasGuardadas"/>);
/// el botón grande de una ficha arranca la partida.</summary>
sealed class SelectorJuego
{
	readonly FlujoJuego f;
	public SelectorJuego(FlujoJuego flujo) { f = flujo; }

	/// <summary>La vista previa de la ficha (FUN_00443aa7 = Minimapa.Vista) con los colores de tile del clima; null si el archivo no la permite.</summary>
	internal static ImageTexture VistaPrevia(string ruta)
	{
		try { return VistaPrevia(PartidasGuardadas.Bytes(ruta)); }
		catch (Exception) { return null; }
	}

	/// <summary>La vista previa de un escenario o partida en memoria.</summary>
	internal static ImageTexture VistaPrevia(byte[] contenido)
	{
		try
		{
			var esc = OpenArsenal.Motor.Archivos.Escenario.Leer(contenido);
			var tiles = Image.LoadFromFile(OpenArsenal.Godot.Datos.Originales($"minimapa-{esc.Clima}.png"));
			var tabla = new byte[256 * 3];
			for (var i = 0; i < 256 && i < tiles.GetWidth(); i++)
			{
				var c = tiles.GetPixel(i, 0);
				tabla[i * 3] = (byte)(c.R * 255); tabla[i * 3 + 1] = (byte)(c.G * 255); tabla[i * 3 + 2] = (byte)(c.B * 255);
			}

			var datos = OpenArsenal.Presentacion.Vista.Minimapa.Vista(esc.Celda, esc.Ancho, esc.Alto, tabla, 3);
			var img = Image.CreateFromData(esc.Ancho / 2, esc.Alto / 2, false, Image.Format.Rgb8, datos);
			return ImageTexture.CreateFromImage(img);
		}
		catch (Exception) { return null; }
	}

	/// <summary>Con <paramref name="elegir"/> (la sala de Solo Game, FUN_0044ec55), la ficha elegida cierra el selector y pasa su escenario.
	/// En modo 1 (Load Game) las fichas son las partidas del .far del jugador (<see cref="GamePanel.QueListar"/>: «*.gam» de arsenal2.far, con
	/// sus ranuras «NNsaved.gam»); si no, los .agf de recursos/V2/mapas. El botón de salir (FUN_004407be) sigue a PTR_FUN_004bc19c.</summary>
	public void Abrir(Interfaz ui, Panel raiz, int modo, bool editor = false, Action<string> elegir = null)
	{
		var antes = ui.Manejador;   // el de la sala, que el selector deja debajo
		Action alVolver = elegir != null ? () => ui.Manejador = antes : f.Pantalla(f.Puntero(0x4bc19c));
		GamePanel g;
		if (modo == 1 && !editor)
			g = GamePanel.AbrirParaCargar(ui, raiz, modo, false, 640, lista: PartidasGuardadas.Lista("*.gam"),
				fs: new PartidasGuardadas.ArchivosSelector(), alVolver: alVolver);
		else
		{
			g = GamePanel.AbrirParaCargar(ui, raiz, modo, false, 640, alVolver: alVolver);
			var dir = OpenArsenal.Godot.Datos.V2("mapas");
			foreach (var ruta in EscenariosDesbloqueados.Todos(dir))   // los originales y los niveles de campaña ganados
				{
					EntradaPartida e;
					try { e = EntradaPartida.Leer(ArchivoAdf.Abrir(Path.GetFileName(ruta), Path.GetDirectoryName(ruta) + Path.DirectorySeparatorChar, n => File.Exists(n) ? File.ReadAllBytes(n) : null, null), 3); }
					catch (Exception) { continue; }
					if (e == null) continue;
					e.Archivo = ruta;
					e.VistaPrevia = VistaPrevia(ruta);
					g.Fichas.AgregarEntrada(e);
				}
		}

		foreach (var w in g.Lista.Hijos.Valores())
			if (w is FichaPartida ficha && ficha.Entrada is EntradaPartida ent)
				foreach (var h in ficha.Hijos.Valores())
					if (h is Button b && b.Id == 0x4a)
						b.AlPulsar = _ =>
						{
							// FUN_004407d2: en el editor o en modo 1 el nombre de la partida abierta es el de la ficha sin extensión; si no, ninguno
							var n = PartidasGuardadas.NombreDe(ent.Archivo);
							PartidasGuardadas.Nombre = editor || modo == 1 ? Path.GetFileNameWithoutExtension(n) : "";
							if (elegir != null) { raiz.QuitarId(g.Id); ui.Manejador = antes; elegir(ent.Archivo); }
							else if (editor) f.Editar(ent.Archivo);
							else f.Jugar(ent.Archivo);
						};
					else if (h is Button bb && bb.Id == 0xfa)   // FUN_0043f837: borrar la partida de la ficha
						bb.AlPulsar = x => g.Fichas.PreguntarBorrar(x, e => PartidasGuardadas.Borrar(PartidasGuardadas.NombreDe(((EntradaPartida)e).Archivo)));

		ui.Manejador = () => { if (ui.Tecla == 0x102) GamePanel.Salir(ui, raiz, alVolver); };   // FUN_0044083c: Escape sale del selector

		// pruebas (herramientas/probar-instalador-linux.sh): pulsa el botón grande de la primera ficha, como el jugador
		if (BanderasPruebas.Tiene("menu_partida"))
			foreach (var w in g.Lista.Hijos.Valores())
				if (w is FichaPartida ficha && ficha.Entrada is EntradaPartida ent)
				{
					global::Godot.GD.Print($"[openarsenal] selector: abre la ficha {System.IO.Path.GetFileName(ent.Archivo)}");
					foreach (var h in ficha.Hijos.Valores())
						if (h is Button b && b.Id == 0x4a)
						{
							b.AlPulsar(b);
							return;
						}
				}
	}
}
