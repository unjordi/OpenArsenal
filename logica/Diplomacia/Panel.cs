using System.Collections.Generic;
using System.Linq;

namespace OpenArsenal.Logica.Diplomacia
{
	// Ventana DIPLOMACY del humano (FUN_00477879) y su respuesta a los mensajes entrantes.
	public static class Panel
	{
		// RESPUESTA del humano en el panel del mensaje (~FUN_00411d13): ACEPTAR (FUN_00411c4f) manda tipo 1 con el texto 399 "I ACCEPT TO MAKE
		// PEACE" (alto el fuego 0x17e), 400 "I SHALL BE YOUR ALLY" (alianza 0x17f), 398 "I ACCEPT YOUR PROPOSAL" (ataque 0x181) o, si no, el
		// texto del propio panel (null); RECHAZAR (FUN_00411cbb) manda tipo 0 con 401 "NO CEASEFIRE!" / 402 "NO ALLIANCE!" / 403 "NO DEAL!".
		public static int? TextoRespuesta(bool acepta, int id) => acepta
			? id switch { 0x17e => 399, 0x17f => 400, 0x181 => 398, _ => (int?)null }
			: id switch { 0x17e => 401, 0x17f => 402, _ => 403 };

		// Objetivos de cada botón (FUN_0041285b), entre los campamentos vivos con contacto: guerra (FUN_004162d0) → no en guerra
		// (FUN_00411bb8) · alto el fuego (FUN_004162fd) → en guerra (FUN_00411a22) · alianza (FUN_0041632a) → ni aliado ni en guerra
		// (FUN_004119f8) · aviso de territorio (FUN_004163da) → con agravios míos contra él (FUN_00411b1e) · ataque (FUN_00416357) /
		// ruptura (FUN_00416384) / recursos (FUN_004163b1) → aliados (FUN_004119d2).
		public static bool EsObjetivo(int id, byte rel, int agravios) => id switch
		{
			0x17d => (rel & Matriz.Guerra) == 0,
			0x17e => (rel & Matriz.Guerra) != 0,
			0x17f => (rel & (Matriz.Aliado | Matriz.Guerra)) == 0,
			0x182 => agravios != 0,
			_ => (rel & Matriz.Aliado) != 0,
		};

		// pedido de recursos entrante: 0x21d dinero · 0x21e combustible · 0x21f metal; se ofrecen los montos (×1000) que alcanzan
		public enum Recurso { Finanzas, Combustible, Metal }
	}
}
