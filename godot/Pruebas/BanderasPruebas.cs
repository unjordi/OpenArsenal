using System.Collections.Generic;
using System.Linq;
using Godot;

namespace OpenArsenal.Godot.Juego;

/// <summary>Los ganchos de prueba del juego: la sección <c>[pruebas]</c> de <c>user://remake.cfg</c> (la misma <c>ConfigFile</c> que <see cref="OpcionesRemake"/>).
/// Sin la sección no hay ganchos: el juego del jugador no lee nada más (ni argumentos de línea de comandos ni variables de entorno de prueba).
/// Cada clave se escribe entre comillas (<c>clave="valor"</c>); una bandera es una clave con valor distinto de «», «0» y «false».
///
/// Claves (todas opcionales):
/// <list type="bullet">
/// <item><c>partida</c> ruta de un .agf/.gam/.json: abre la escena de la partida directo, sin menús (<c>principal</c>: lo mismo sin partida, el camión de market garden) · <c>ticks</c> (300) · <c>salir</c> sale con 0 al llegar a <c>ticks</c> ·
/// <c>captura</c> ruta.png al llegar a <c>ticks</c> · <c>fin</c> · <c>derrotar_cpu</c> T · <c>puntos_local</c> N · <c>jugar</c> · <c>hud</c> · <c>editor</c> · <c>prueba</c> ·
/// <c>editor_pasos</c> «col n;pincel b;…» · <c>panel</c> puerto del panel en vivo · <c>terreno</c> «x,y,ancho,tile,t1,t2,alto» · <c>contacto</c> (todos con todos en diplomacia).
/// Con <c>partida</c> vacía, las demás se suman a la partida que lanza el menú.</item>
/// <item>Menús: <c>menu_partida</c> (del menú al selector de partidas) · <c>menu_salir</c> (del menú al cierre del programa) · <c>menu_generador</c> (Solo Game: el botón 0x10f y el
/// generador) · <c>guardar</c> (guarda en la primera ficha y vuelve) · <c>lengua</c> n · <c>captura_pantalla</c> (Control + F1 al cuadro 30) · <c>perfil</c> nombre del perfil sembrado ·
/// <c>ir</c> dirección del exe en hex a la que salta, en el cuadro <c>ir_cuadro</c> (200) · <c>ventana</c> «ancho,alto» · <c>captura_menu</c> ruta.png al cuadro <c>cuadros</c> (120) y sale ·
/// <c>capturas</c> «ruta@cuadro;…» · <c>teclas</c> «cuadro;…» · <c>raton</c> «x,y[,clic];…» en coordenadas del exe, un paso cada 15 cuadros ·
/// <c>botones</c> nombre de la pantalla cuyos botones se pulsan uno a uno (<see cref="ProbarBotones"/>) · <c>diag_camara</c> registra cada cambio de la cámara de la partida («[cam] …»).</item>
/// <item>Actualización: <c>actualizar_desde</c> la versión que dice tener (también busca corriendo desde el repo) · <c>actualizar_si</c> acepta sin preguntar · <c>actualizar_llave</c> acceso de
/// GitHub para un repo privado.</item>
/// </list>
/// Los .sh de <c>herramientas/</c> la escriben con <c>herramientas/remake-cfg.sh</c>; el recorrido sin ventana de cada clave está en <c>herramientas/recorridos-sin-ventana.sh</c>.</summary>
public static class BanderasPruebas
{
	const string Archivo = "user://remake.cfg";
	const string Seccion = "pruebas";

	static Opciones valores;

	/// <summary>Los valores de <c>[pruebas]</c> (vacíos sin la sección o sin el archivo), leídos una vez.</summary>
	public static Opciones Valores => valores ??= Leer();

	public static bool Tiene(string clave) => Valores.Tiene(clave);
	public static string Texto(string clave, string porOmision = null) => Valores.Texto(clave, porOmision);
	public static int Entero(string clave, int porOmision) => Valores.Entero(clave, porOmision);

	static Opciones Leer()
	{
		var d = new Dictionary<string, string>();
		var c = new ConfigFile();
		if (c.Load(Archivo) == Error.Ok && c.HasSection(Seccion))
			foreach (var k in c.GetSectionKeys(Seccion))
				d[k] = c.GetValue(Seccion, k).ToString();
		return new Opciones(d);
	}

	/// <summary>Un conjunto de claves de prueba: las de <c>[pruebas]</c> o ellas con las que el flujo del juego pone encima (la partida que lanza el menú).</summary>
	public sealed class Opciones
	{
		readonly IReadOnlyDictionary<string, string> d;
		public Opciones(IReadOnlyDictionary<string, string> claves) { d = claves; }

		public bool Tiene(string clave) => d.TryGetValue(clave, out var v) && v is not ("" or "0" or "false" or "False");
		public string Texto(string clave, string porOmision = null) => d.TryGetValue(clave, out var v) && v.Length > 0 ? v : porOmision;
		public int Entero(string clave, int porOmision) => int.TryParse(Texto(clave), out var n) ? n : porOmision;

		/// <summary>Estas opciones con <paramref name="encima"/> mandando sobre las que comparten clave.</summary>
		public Opciones Con(IReadOnlyDictionary<string, string> encima)
		{
			var m = d.ToDictionary(p => p.Key, p => p.Value);
			foreach (var p in encima)
				m[p.Key] = p.Value;
			return new Opciones(m);
		}
	}
}
