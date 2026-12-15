using System;

namespace OpenArsenal.Logica.Puntuacion
{
	// PLANTILLAS DE LOS DOCUMENTOS DE CARRERA (promotion / citation / blame / degrade / prison .eng; FUN_00464410; el recorrido lo hace MaquetaDocumento.Sustituir): el texto
	// va literal y cada {…} es una etiqueta: sus dígitos forman el número (acumulado en decimal, p. ej. {signature3}) y el resto el nombre,
	// que se busca en la tabla 0x4c3fb8 (índices 7–31). Nombre desconocido → id 1; vacío → fin del documento. Valores (switch del exe):
	// date 0xb = ~FUN_0045e091 · rank 0xc = nombre del rango · name 0xd = perfil (0x4d4062) · city 0xe = campamento (0x4c83b8 + jugador·0x20)
	// · align 0xf = nación (texto 0x380/4 + nación) · citation 0x11 = texto del grado (tabla 0x4c3e6e) · award 0x1a = anota el premio (sin portar).
	public static class Documento
	{
		public static readonly string[] Etiquetas =
		{
			"txt", "bld", "arial", "arialbld", "date", "rank", "name", "city", "align", "ia", "citation", "medal", "icon", "stamp",
			"signature", "galon", "center", "offset", "device", "award", "micro", "pause", "jail", "ip", "blup",
		};

		public const int PrimerId = 7, Desconocida = 1;

		/// <summary>FUN_00464410: el número de la etiqueta de la plantilla (0 sin nombre, 1 si no se conoce, 7 + su lugar en la tabla).</summary>
		public static int Id(string nombre)
		{
			if (nombre.Length == 0)
				return 0;
			var i = Array.IndexOf(Etiquetas, nombre);
			return i < 0 ? Desconocida : PrimerId + i;
		}
	}
}
