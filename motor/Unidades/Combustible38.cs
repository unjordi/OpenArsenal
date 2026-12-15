namespace OpenArsenal.Motor.Unidades
{
	public sealed partial class Unidad
	{
		// trabajo 0x38 (0x3ec): con combustible (+0x52) quita +0x31 & 0x40 y saca el trabajo; sin él queda inmóvil (FUN_0045480a) —
		// FUN_0042df7b (0, 1, 3–18, 20–38, 44). Gas Truck 2 y tanquero 19 = FUN_00473075: aborta (0x1ac) y se reabastece a sí mismo (0x2c8).
		void TrabajoSinCombustible()
		{
			if (Tipo is 2 or 19)
			{
				Abortar();
				OrdenReabastecer(this);
				return;
			}

			if (Movil.Combustible != 0)
			{
				Movil.Banderas &= ~Movil.Estado.SinCombustible;
				Trabajos.Sacar();
				return;
			}

			Movil.Palabras.Poner(0x100);
			Movil.Banderas |= Movil.Estado.Inmovil;
		}
	}
}
