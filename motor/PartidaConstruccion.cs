namespace OpenArsenal.Motor
{
	public sealed partial class Partida
	{
		/// <summary>0x1a8 de la mina = FUN_0040e138, desde el recuento: con la cuenta +0x49 en 0, la cuenta = 10 + rand() % 10 del CRT
		/// (FUN_00471bd9) y su parte 0x6c (0x224 = FUN_00455c33) se arma una vez (FUN_00446073(1, 1)); si no, baja la cuenta (en 15, el
		/// sonido 0x3e en su punto 0xbc). En el editor (DAT_004d6678 &amp; 8) la mina sin todo su suelo en
		/// el tile 0x93 se borra: el Motor no tiene editor.</summary>
		void TickMina(Unidades.Edificio e)
		{
			if (e.Cantidad == 0)
			{
				e.Cantidad = Crt.Siguiente(10) + 10;
				e.Partes.Find(x => x.Tipo == 0x6c)?.Armar(1, 1);
			}
			else
			{
				if (e.Cantidad == 0xf)
					SonarEn(0x3e, e.Centro(Mundo));   // el sonido 0x3e en su punto 0xbc
				e.Cantidad--;
			}
		}
	}
}
