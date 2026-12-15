namespace OpenArsenal.Logica.Interfaz
{
	// Líneas de información del recuadro de selección (vslots 0x358–0x364 de unidades y edificios).
	public static class Recuadro
	{
		// FUN_0045702b: vslot 0x360 "XP %i of %i" (FUN_004199e9) y vslot 0x358 "Armor: %i" + "+%i" solo si 100 − blindaje ≠ daño_ef(100)
		// (FUN_00419ba4); sin experiencia, la vida (escala 100)
		public static string[] Info(int xpDef, int umbralDef, int blindaje, int bono) =>
			new[] { $"XP {xpDef} of {umbralDef}", $"Armor: {blindaje}" + (bono != 0 ? $"+{bono}" : "") };

		// LÍNEA DE IMPACTOS (FUN_00419a57, vslot 0x364 de unidades y edificios): solo si el objeto tiene vida (vslot 0x8c), "Hit %i of %i"
		// con los impactos actuales (+0x24, u16) y el máximo (vslot 0x110) desplazado a la izquierda por su escala (+0x1e).
		public static (int Actuales, int Maximo)? Impactos(bool tieneVida, int impactos, int maximo, int escala) =>
			tieneVida ? ((ushort)impactos, maximo << (byte)escala) : null;
		public static string LineaImpactos(bool tieneVida, int impactos, int maximo, int escala) =>
			Impactos(tieneVida, impactos, maximo, escala) is var (a, m) ? $"Hit {a} of {m}" : null;

		// LÍNEAS DE ARMA del recuadro (FUN_0045716a, el dibujo de la celda de armas, las pide con los vslot 0x368/0x36c/0x370, debajo de la línea 0x364):
		// · FUN_00419c33 (vslot 0x35c): "%s%i" = etiqueta + daño del arma (tabla de armas +8) y, si su bono (vslot 0x34c) no es 0, "%s+%i".
		// · FUN_00419c9d (vslot 0x368 de las clases de tierra y mar sin línea propia): la etiqueta según las banderas del arma de su vslot
		//   0xb0 (tabla de armas +0x1a): 8 → "Sea: ", 2 → "Air: ", si no "Gnd: ".
		public static string LineaArma(string etiqueta, int danio, int bono) =>
			bono != 0 ? $"{etiqueta}{(ushort)danio}+{bono}" : $"{etiqueta}{(ushort)danio}";

		// carga en la etiqueta ("Bomb: %ix" / "Rckt: %ix", %i = +0x70 de la unidad)
		public static string EtiquetaCarga(string plantilla, int carga) => plantilla.Replace("%i", ((byte)carga).ToString());

		// submarino (21 a flote y 44 sumergido, FUN_0046fe4f, vslot 0x36c): solo mejorado (+0x30 & 0x8000) da la línea "Aft: " del arma 0x16; si no, ninguna.
		public static (string Etiqueta, int Arma)? LineaSubmarino(int banderas30) => (banderas30 & 0x8000) != 0 ? ("Aft: ", 0x16) : null;

		public static string EtiquetaArma(int banderasArma) => (banderasArma & 8) != 0 ? "Sea: " : (banderasArma & 2) != 0 ? "Air: " : "Gnd: ";

		// líneas con arma fija, por tipo de unidad (la vslot medida en cada vtable): crucero y destructor 0x36c (FUN_004679b9) "Air: " arma 5 ·
		// destructor 0x370 (FUN_00467eb1) "Sub: " arma 0x26 · acorazado 0x368 (FUN_004688f7) "Bow: 2x" y 0x36c (FUN_0046890d) "Aft: " arma 0xf ·
		// SuperTank 0x36c (FUN_00471318) "Gun: " arma 0xc · jet 54 0x370 (FUN_0040820c) "Rckt: %ix" arma 0x1a (%i = su carga +0x70, EtiquetaCarga)
		public static readonly (int[] Tipos, int Vslot, string Etiqueta, int Arma)[] LineasPropias =
		{
			(new[] { 22, 23 }, 0x36c, "Air: ", 5),
			(new[] { 22 }, 0x370, "Sub: ", 0x26),
			(new[] { 24 }, 0x368, "Bow: 2x", 0xf),
			(new[] { 24 }, 0x36c, "Aft: ", 0xf),
			(new[] { 12 }, 0x36c, "Gun: ", 0xc),
			(new[] { 54 }, 0x370, "Rckt: %ix", 0x1a),
		};

		// líneas con el arma de otra vslot, por tipo: los aviones en vuelo 45–54 (clase AirPlane) 0x368 (FUN_00404e92) "Air: " con la de
		// 0x3a0 y 0x36c (FUN_00404eb5) "Gnd: " con la de 0x3a4; 0x370 "Bomb: %ix" (FUN_00404ed8) o, el 47 y el 50, "Rckt: %ix" (FUN_00407d10)
		// con la de 0x3a8 (%i = su carga +0x70; el jet 54 tiene la suya, en LineasPropias); el crucero 0x368 (FUN_0046842d) "Bow: 2x"
		// con la de 0xb0. Los posados 29–38 (FUN_00403921 / FUN_00403953 / FUN_00403985) no están portados.
		public static readonly (int[] Tipos, int Vslot, string Etiqueta, int VslotArma)[] LineasPorVslot =
		{
			(new[] { 45, 46, 47, 48, 49, 50, 51, 52, 53, 54 }, 0x368, "Air: ", 0x3a0),
			(new[] { 45, 46, 47, 48, 49, 50, 51, 52, 53, 54 }, 0x36c, "Gnd: ", 0x3a4),
			(new[] { 23 }, 0x368, "Bow: 2x", 0xb0),
			(new[] { 45, 46, 48, 49, 51, 52, 53 }, 0x370, "Bomb: %ix", 0x3a8),
			(new[] { 47, 50 }, 0x370, "Rckt: %ix", 0x3a8),
		};

		// AVIÓN POSADO 29–38: del registro de vuelo de su tipo (0x4b7680 + (tipo − 0x1d)·0x10, el del tipo en vuelo + 16) 0x368 (FUN_00403921)
		// "Air: " con el byte +0, 0x36c (FUN_00403953) "Ground: " con el +1 y 0x370 (FUN_00403985) "Bomb: %ix" con el +2 (%i = el +3).
		public static (string Etiqueta, int Arma)? LineaPosado(int vslot, byte[] registroVuelo) => vslot switch
		{
			0x368 => ("Air: ", registroVuelo[0]),
			0x36c => ("Ground: ", registroVuelo[1]),
			0x370 => ($"Bomb: {registroVuelo[3]}x", registroVuelo[2]),
			_ => null,
		};
	}
}
