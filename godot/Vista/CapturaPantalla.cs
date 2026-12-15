using System.Collections.Generic;
using System.IO;
using System.Linq;
using Godot;
using OpenArsenal.Godot.Widgets;
using OpenArsenal.Motor.Infra;
using OpenArsenal.Presentacion.Widgets;

namespace OpenArsenal.Godot.Vista
{
	/// <summary>La captura de pantalla del exe (FUN_0045cc0d, Control + F1; la lógica es <see cref="Captura"/>): «screenNN.pcx» en la carpeta del
	/// juego (<c>OS.GetUserDataDir()</c>) con «www.tacticalsoft.com» en la esquina. Godot dibuja en RGB, no sobre una superficie de 256 colores:
	/// el rótulo se dibuja un cuadro y al siguiente se vuelca el viewport cuantizado al color más cercano de gamepal (NOTA DEL REMAKE).</summary>
	public partial class CapturaPantalla : Node2D
	{
		/// <summary>Un sitio donde el rótulo del exe (FUN_0041dd47) se dibuja sobre la pantalla.</summary>
		sealed partial class Rotulo : Node2D
		{
			public (int X, int Y, string Texto, uint Color, byte Alineacion, byte Fuente) D;
			public override void _Draw()
			{
				PintorGodot.ArchivoFuentes ??= OpenArsenal.Godot.Datos.V2("graficos/fuentes/arsfonts.pcx");
				new PintorGodot(this).TextoBoton(D.X, D.Y, D.Texto, D.Color, D.Alineacion, D.Fuente);
			}
		}

		/// <summary>La carpeta del juego: los archivos de <c>user://</c> (FUN_00403411 lista «screen??.pcx» en ella).</summary>
		sealed class Disco : ISistemaArchivosEscritura
		{
			static string R(string r) => Path.IsPathRooted(r) ? r : Path.Combine(OS.GetUserDataDir(), r);
			public IEnumerable<(string Nombre, uint Atributos)> Carpeta(string d) =>
				Directory.Exists(R(d)) ? Directory.GetFileSystemEntries(R(d)).Select(p => (Path.GetFileName(p), Directory.Exists(p) ? 0x10u : 0x20u)) : null;
			public byte[] Leer(string r) => File.Exists(R(r)) ? File.ReadAllBytes(R(r)) : null;
			public void Escribir(string r, byte[] d) => File.WriteAllBytes(R(r), d);
			public bool Quitar(string r) { if (!File.Exists(R(r))) return false; File.Delete(R(r)); return true; }
			public bool Renombrar(string a, string b) { if (!File.Exists(R(a)) || File.Exists(R(b))) return false; File.Move(R(a), R(b)); return true; }
		}

		static readonly Disco disco = new();
		bool enCurso;

		/// <summary>Control + 0x111: pide la captura; mientras una está en curso no empieza otra. <paramref name="sinCelda"/> = DAT_004c2800 del aviso.</summary>
		public async void Tomar(Interfaz ui, ushort sinCelda)
		{
			if (enCurso)
				return;
			enCurso = true;
			var tam = GetViewport().GetVisibleRect().Size;
			var vista = new Interfaz { AnchoPantalla = (short)tam.X, AltoPantalla = (short)tam.Y, Blanco = ui.Blanco };
			var nombre = Captura.Nombre(new ListaArchivos(), disco);
			Rotulo rotulo = null;
			var capaRotulo = new CanvasLayer { Layer = 200 };   // sobre todas las capas de la interfaz y del cursor
			GetParent().AddChild(capaRotulo);
			Captura.Rotular(vista, (x, y, t, c, a, f) =>
			{
				rotulo = new Rotulo { D = (x, y, t, c, a, f) };
				capaRotulo.AddChild(rotulo);
			});
			var cuadros = RenderingServer.Singleton;
			if (DisplayServer.GetName() != "headless")   // sin ventana no hay cuadros dibujados que esperar
			{
				await ToSignal(cuadros, RenderingServer.SignalName.FramePostDraw);   // el rótulo ya está dibujado en la pantalla
				await ToSignal(cuadros, RenderingServer.SignalName.FramePostDraw);
			}
			// sin ventana (--headless) el viewport no da imagen: una negra del mismo tamaño deja la prueba del archivo
			var imagen = DisplayServer.GetName() == "headless" ? Image.CreateEmpty((int)tam.X, (int)tam.Y, false, Image.Format.Rgb8) : GetViewport().GetTexture().GetImage();
			capaRotulo.QueueFree();
			imagen.Convert(Image.Format.Rgb8);
			var (pixeles, paleta) = Cuantizar(imagen, PintorGodot.Paleta("gamepal"));
			Captura.Guardar(disco, nombre, pixeles, imagen.GetWidth(), imagen.GetHeight(), paleta);
			GD.Print($"[openarsenal] captura: {nombre}.pcx escrita ({imagen.GetWidth()}×{imagen.GetHeight()})");
			Captura.Avisar(ui, nombre, sinCelda);
			enCurso = false;
		}

		/// <summary>Cada píxel al índice de la paleta de 256 colores más cercano (distancia cuadrada en RGB) y la paleta como 768 bytes.</summary>
		static (byte[] Pixeles, byte[] Paleta) Cuantizar(Image imagen, System.Func<int, uint> paleta)
		{
			var pal = new byte[768];
			for (var i = 0; i < 256; i++)
			{
				var c = paleta(i);
				(pal[3 * i], pal[3 * i + 1], pal[3 * i + 2]) = ((byte)(c >> 16), (byte)(c >> 8), (byte)c);
			}

			var rgb = imagen.GetData();
			var salida = new byte[rgb.Length / 3];
			var memoria = new Dictionary<int, byte>();
			for (var p = 0; p < salida.Length; p++)
			{
				int r = rgb[3 * p], g = rgb[3 * p + 1], b = rgb[3 * p + 2], clave = r << 16 | g << 8 | b;
				if (!memoria.TryGetValue(clave, out var mejor))
				{
					var d0 = int.MaxValue;
					for (var i = 0; i < 256; i++)
					{
						int dr = r - pal[3 * i], dg = g - pal[3 * i + 1], db = b - pal[3 * i + 2], d = dr * dr + dg * dg + db * db;
						if (d < d0) (d0, mejor) = (d, (byte)i);
					}

					memoria[clave] = mejor;
				}

				salida[p] = mejor;
			}

			return (salida, pal);
		}
	}
}
