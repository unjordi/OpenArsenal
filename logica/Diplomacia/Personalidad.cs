namespace OpenArsenal.Logica.Diplomacia
{
	// PERSONALIDAD DIPLOMÁTICA DEL JUGADOR LOCAL desde su perfil (.apf 0x4d40b8 generosidad · 0x4d40b9 valentía · 0x4d40ba lealtad, −5…5).
	//  · se acumulan con Asesor.Razones (FUN_00413815) cuando el jugador local despacha 0x181 / 0x17d (como guerra) o 0x17e / 0x17f (como
	//    oferta) en FUN_00415bbd; regalar recursos (FUN_00415741) mueve la generosidad.
	//  · al empezar la partida (~FUN_0044f772) cada uno pasa por FUN_0045d8a0 y va al registro del campamento local: lealtad → +0x3c,
	//    valentía → +0x3d (cautela), generosidad → +0x3e (altruismo).
	public static class Personalidad
	{
		// FUN_0045d8a0: ≥ 3 → 2 · −2…2 → 1 · ≤ −3 → 0
		public static int Clasificar(sbyte v) => v >= 3 ? 2 : v > -3 ? 1 : 0;

		public static (int Lealtad, int Cautela, int Altruismo) Registros(sbyte generosidad, sbyte valentia, sbyte lealtad) =>
			(Clasificar(lealtad), Clasificar(valentia), Clasificar(generosidad));

		// FUN_00415741, cuando quien da es el jugador local: pasa < lo que le queda → si pasa < 100000, pasa·2 < queda y generosidad < 1 → +1;
		// si no (pasa ≥ queda) y generosidad > −1 → −1
		public static sbyte Regalo(sbyte generosidad, uint pasa, uint queda)
		{
			if (pasa < queda)
				return pasa < 100000 && pasa * 2 < queda && generosidad < 1 ? (sbyte)(generosidad + 1) : generosidad;
			return generosidad > -1 ? (sbyte)(generosidad - 1) : generosidad;
		}
	}
}
