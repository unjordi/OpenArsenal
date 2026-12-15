using System.Collections.Generic;
using System.Linq;

namespace OpenArsenal.Logica.Puntuacion
{
	// PANTALLA DE FIN (FUN_00463ad6 por jugador): recorre su lista de eventos {categoría, texto, víctima, puntos} y arma un resumen ORDENADO de
	// mayor a menor (categoría, texto, víctima), sumando los puntos de las entradas iguales; remapea 5→2 (unidad destruida junto a perdida),
	// 6→4 (edificio), 7→8, 10→11. Alta en el LIBRO DE RÉCORDS (~FUN_00465a84: carga ~FUN_00465825, inserta ~FUN_00465a2b, guarda ~FUN_0046591d;
	// DAT_004c3b40 = puesto, −1 si pasa de 99): el de puntuación máxima (DAT_004d4294), si es positiva.
	public static class PantallaFin
	{
		public static int Remapear(int cat) => cat switch { 5 => 2, 6 => 4, 7 => 8, 10 => 11, _ => cat };

		// ¿CUENTA COMO GANADOR en la puntuación final? (ScorePanel vslot 0x15c = FUN_0046399c, lo usa FUN_00463ad6): ganó (~FUN_00410fbf)
		// y NO es el jugador local con la bandera DAT_004c835b & 2 (la pone ~FUN_0044f772 al empezar si la opción DAT_004ca120 & 8 está
		// activa). Ganador → + bono de territorio por nivel (FUN_004627d4); local que no cuenta → − DAT_004c9144.
		// DAT_004ca120 & 8 es la partida reanudada (la guardó el escritor desde la partida).
		public static bool CuentaComoGanador(bool gano, bool esLocal, bool opcionSinVictoriaLocal) => gano && !(esLocal && opcionSinVictoriaLocal);
	}
}
