using System.IO;
using System.Linq;
using Godot;
using OpenArsenal.Godot.Widgets;
using OpenArsenal.Motor;
using AccionesEditor = OpenArsenal.Presentacion.EditorDelMapa.AccionesEditor;
using OpenArsenal.Presentacion.SeleccionDelJugador;
using OpenArsenal.Presentacion.Vista;
using OpenArsenal.Presentacion.Widgets;
using Panel = OpenArsenal.Presentacion.Widgets.Panel;
using Button = OpenArsenal.Presentacion.Widgets.Button;

namespace OpenArsenal.Godot.Vista
{
	/// <summary>La rocola de la partida y del editor con las MP3 del jugador.</summary>
	public partial class InterfazPartida
	{
		/// <summary>La rocola con el decodificador de Godot y las MP3 de user://musica/; el volumen es el de la configuración (DAT_004d3646) y el
		/// azar es el rand() del CRT de la partida. Al empezar: arranca la lista (FUN_0046aeea) y toca la primera (FUN_0046adac).</summary>
		/// <summary>La rocola sobre una interfaz (la del juego o la de los paneles del editor) con el reproductor de MP3 de Godot y la lista de user://musica/.</summary>
		OpenArsenal.Presentacion.Sonido.Rocola CrearRocola(Interfaz u)
		{
			if (mp3 == null)
			{
				mp3 = new OpenArsenal.Godot.Sonido.ReproductorMp3Godot();
				AddChild(mp3);
			}

			var r = new OpenArsenal.Presentacion.Sonido.Rocola(u, mp3, new OpenArsenal.Godot.Sonido.ArchivosRocolaGodot(), partida.Crt) { Volumen = Juego.ConfiguracionJuego.Actual.Bytes[0x86] };
			u.Mezclador?.ReiniciarRocola(r.Volumen);   // FUN_0046b6b1
			mp3.Volumen = () => u.Mezclador is { RocolaIniciada: true } z ? z.CanalRocola.VolI : r.Volumen;   // la ganancia de la música es el volumen del canal 9
			r.Listar = OpenArsenal.Godot.Sonido.ListadoRocolaGodot.Listar;
			r.Unidades = OpenArsenal.Godot.Sonido.DiscosRocola.Unidades;
			r.TipoUnidad = OpenArsenal.Godot.Sonido.DiscosRocola.Tipo;
			return r;
		}

		void ArmarRocola()
		{
			Rocola = CrearRocola(ui);
			if (Rocola.Iniciar())
				Rocola.Siguiente();
			GD.Print($"[musica] {Rocola.Lista.Cuenta} canciones · volumen {Rocola.Volumen} · suena {mp3.Reproduciendo}");
		}
	}
}
