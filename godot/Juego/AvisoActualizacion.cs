using System;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Godot;
using OpenArsenal.Godot.Instalacion;
using OpenArsenal.Presentacion.Actualizacion;
using OpenArsenal.Presentacion.Widgets;

namespace OpenArsenal.Godot.Juego;

/// <summary>NOTA DEL REMAKE: el aviso de versión nueva en el menú principal, con los cuadros del exe (<see cref="OkPanel"/>): pregunta, baja con su avance y se cierra para que
/// el instalador siga. Con «no» deja de preguntar por esa versión hasta el día siguiente. Nunca sale durante una partida ni encima de otro cuadro.</summary>
public sealed class AvisoActualizacion
{
	readonly Interfaz ui;
	readonly Action cerrarJuego;
	bool preguntado;
	OkPanel cuadro;
	CancellationTokenSource cancelar;
	Task<string> bajada;
	Publicacion nueva;
	volatile int ciento;

	public AvisoActualizacion(Interfaz interfaz, Action cerrar) { ui = interfaz; cerrarJuego = cerrar; }

	/// <summary>Cada cuadro; <paramref name="menuQuieto"/>: el menú principal está en reposo, esperando al jugador.</summary>
	public void Cuadro(bool menuQuieto)
	{
		if (bajada != null)
			SeguirBajada();
		else if (!preguntado && menuQuieto && ui.Modal == null && Actualizador.Encontrada is { } p)
		{
			preguntado = true;
			if (BanderasPruebas.Tiene("actualizar_si"))
			{
				nueva = p;
				Bajar();
			}
			else if (OpcionesRemake.ActualizacionPospuesta != Pospuesta(p))
				Preguntar(p);
		}
	}

	static string Pospuesta(Publicacion p) => $"{p.Version} {DateTime.Now:yyyy-MM-dd}";

	void Preguntar(Publicacion p)
	{
		nueva = p;
		var instalable = Actualizador.Instalable(p);
		GD.Print($"[actualización] ofrece la {p.Version} · {(instalable ? "se instala sola" : "abre la página")}");
		OkPanel.Pregunta(ui, Texto(instalable ? TextosActualizacion.Pregunta(ui.IdiomaActual, p.Version, Actualizador.Instalada) : TextosActualizacion.AbrirPagina(ui.IdiomaActual, p.Version)),
			instalable ? Bajar : AbrirPagina, () => OpcionesRemake.ActualizacionPospuesta = Pospuesta(p));
	}

	void AbrirPagina() => OS.ShellOpen(nueva.Pagina);

	void Bajar()
	{
		cancelar = new CancellationTokenSource();
		ciento = 0;
		cuadro = OkPanel.Espera(ui, Texto(TextosActualizacion.Bajando(ui.IdiomaActual, 0)), () => cancelar.Cancel(), false);
		var (i, token) = (nueva.Instalador, cancelar.Token);
		bajada = Task.Run(() => Actualizador.Bajar(i, n => ciento = n, token));
	}

	void SeguirBajada()
	{
		if (!bajada.IsCompleted)
		{
			foreach (var t in cuadro.Hijos.Valores().OfType<TextBox>())
				t.Cortado = TextosActualizacion.Bajando(ui.IdiomaActual, ciento);
			return;
		}

		var b = bajada;
		bajada = null;
		if (cancelar.IsCancellationRequested)
		{
			_ = b.Exception;   // observada
			GD.Print("[actualización] cancelada");
			return;
		}

		cuadro.PonerEstado(1);
		try
		{
			Actualizador.Instalar(b.GetAwaiter().GetResult());
			GD.Print($"[actualización] se cierra para instalar la {nueva.Version}");
			cerrarJuego();
		}
		catch (Exception e)
		{
			GD.PrintErr($"[actualización] falló: {e.GetBaseException().Message}");
			OkPanel.Pregunta(ui, Texto(TextosActualizacion.Fallo(ui.IdiomaActual)), AbrirPagina, null);
		}
	}

	static byte[] Texto(string t) => Encoding.Latin1.GetBytes(t + "\0");
}
