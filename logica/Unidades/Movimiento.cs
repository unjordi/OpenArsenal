namespace OpenArsenal.Logica.Unidades
{
	// MOVIMIENTO por tierra/mar (GroundObj):
	// · Paso a la celda siguiente (~FUN_0042ce67, vslot 0x3d8): si está ocupada por otro objeto (o por uno que no le cede el paso),
	//   descarta el tramo, levanta la espera (+0x33 |= 2) y aguarda EsperaBloqueado ticks (+0x69 = 50, uno menos por tick); al llegar
	//   a 0 vuelve a pedir ruta (vslot 0x3d4).
	// · Al entrar a una celda ocupada por un objeto propio que puede moverse (~FUN_0042c7ee), le pide que se aparte hacia su rumbo/2
	//   (vslot 0x18c = ~FUN_0042c79c: +0x30 |= 0x1000000, +0x68 = rumbo, salvo que ya esté ocupado).
	public static class Movimiento
	{
		public const int EsperaBloqueado = 50;
	}
}
