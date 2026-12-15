using System;
using System.IO;
using System.Threading.Tasks;
using Godot;

namespace OpenArsenal.Godot.Instalacion
{
	/// <summary>El modo con el que el instalador importa la copia original: <c>OpenArsenal.exe --headless -- --importar RUTA --avance ARCHIVO</c>. Importa y sale: 0 si
	/// quedó, 4 si la copia no sirve. En ARCHIVO (UTF-16, dos renglones) va el avance de 0 a 100 y el mensaje; al fallar, el mensaje es el porqué.</summary>
	public static class ImportarDelInstalador
	{
		/// <summary>true si el programa se abrió para importar: la escena no debe seguir.</summary>
		public static bool Atender(SceneTree arbol)
		{
			var a = OS.GetCmdlineUserArgs();
			var i = Array.IndexOf(a, "--importar");
			if (i < 0)
				return false;
			var ruta = i + 1 < a.Length ? a[i + 1] : "";
			var j = Array.IndexOf(a, "--avance");
			var archivo = j >= 0 && j + 1 < a.Length ? a[j + 1] : null;
			Task.Run(() => Correr(ruta, archivo)).ContinueWith(t => Callable.From(() => arbol.Quit(t.Result)).CallDeferred());
			return true;
		}

		static int Correr(string ruta, string archivo)
		{
			var previo = -1;
			try
			{
				Importacion.Correr(ruta, (m, p) =>
				{
					var ciento = (int)(Math.Clamp(p, 0, 1) * 100);
					if (ciento == previo)
						return;
					previo = ciento;
					Anotar(archivo, ciento, m, 1);
				});
				Anotar(archivo, 100, "Listo", 20);
				GD.Print($"[openarsenal] importado de {ruta}");
				return 0;
			}
			catch (Exception e)   // el instalador solo ve el código y el archivo: cualquier falla tiene que llegarle
			{
				GD.PrintErr($"[openarsenal] importar: {e.Message}");
				Anotar(archivo, Math.Max(previo, 0), e.Message, 20);
				return 4;
			}
		}

		/// <summary>El instalador lee el archivo mientras se escribe: si lo tiene abierto, un avance se puede perder, el último mensaje se reintenta.</summary>
		static void Anotar(string archivo, int ciento, string mensaje, int intentos)
		{
			if (archivo == null)
				return;
			for (; intentos > 0; intentos--)
				try
				{
					File.WriteAllText(archivo, $"{ciento}\r\n{mensaje.Replace("\r", "").Replace("\n", " ")}\r\n", System.Text.Encoding.Unicode);
					return;
				}
				catch (IOException)
				{
					if (intentos > 1)
						System.Threading.Thread.Sleep(50);
				}
		}
	}
}
