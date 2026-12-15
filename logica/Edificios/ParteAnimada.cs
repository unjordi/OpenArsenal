using System;

namespace OpenArsenal.Logica.Edificios
{
	// PARTE ANIMADA de un edificio (efecto, tabla 0x4bca18: 6 bytes por tipo, +0 = sprite base).
	// · PasoCuadro (FUN_00446107): por encima de base + tope (+0x22) baja un cuadro; si no, sin la bandera 1 (+0x20) vuelve a
	//   base + inicio (+0x23); con ella sube un cuadro y apaga la bandera 2.
	// · Demoler una mina (FUN_0040e109, vslot 0x244 de Mine): la demolición de todo edificio (FUN_0040baae) y luego restaura la
	//   zona de la mina con su huella (~FUN_0043d369(x, y, vslot 0xa4)).
	public static class ParteAnimada
	{
		public static void PasoCuadro(ref int cuadro, ref int banderas20, int spriteBase, int tope, int inicio)
		{
			var f = (ushort)cuadro;
			if ((byte)tope + (ushort)spriteBase < f)
				cuadro = (ushort)(f - 1);
			else if ((banderas20 & 1) == 0)
				cuadro = (ushort)((byte)inicio + (ushort)spriteBase);
			else
			{
				cuadro = (ushort)(f + 1);
				banderas20 &= 0xfd;
			}
		}

		// ANIMACIÓN DE LA MINA (FUN_0040e138, vslot 0x1a8 de Mine; en el editor además valida su huella, EPIC 0.2): con la cuenta (+0x49)
		// en 0 la recarga a 10 + azar(10) y anima UNA vez su parte 0x6c (~FUN_00446073(parte, 1, 1)); si no, al pasar por 15 suena el 0x3e en
		// su celda (FUN_0047b19e) y la descuenta.
		public const int ParteMina = 0x6c, SonidoMina = 0x3e;
		public enum PasoMina { Animar, Sonar, Nada }

		public static PasoMina Mina(ref int cuenta, IAzar azar)
		{
			if ((byte)cuenta == 0)
			{
				cuenta = (byte)((azar.Siguiente(10)) + 10);
				return PasoMina.Animar;
			}
			var r = (byte)cuenta == 0xf ? PasoMina.Sonar : PasoMina.Nada;
			cuenta = (byte)(cuenta - 1);
			return r;
		}

		// FIN DE UN ENCARGO de un edificio (FUN_0040b2c2, vslot 0x2f4 de todos los edificios), si su estado 0x40 no está puesto (vslot 0xf4):
		// anima UNA vez su parte (~FUN_00446073(parte, 1, 2)) si su tipo la tiene (byte en 0x4b7cd5 + tipo·0x40: Factory 0x3c, Airfield 0x4b,
		// TechCenter 0x80; 0x93 = ninguna), apaga +0x33 & 0x20 y, si no le queda encargo (+0x48 = 0xff), limpia sus variables (vslot
		// 0x1f0) y arranca la producción (vslot 0x198); siempre saca el trabajo.
		public static readonly int[] PartePorTipo = { 0x93, 0x3c, 0x93, 0x93, 0x4b, 0x93, 0x93, 0x93, 0x93, 0x80, 0x93, 0x93, 0x93, 0x93 };

		public enum FinEncargo { Nada, Termina, TerminaYArranca }

		public static FinEncargo AlTerminarEncargo(bool estado40, int tipo, ref int banderas33, int encargo, out int parte)
		{
			parte = -1;
			if (estado40)
				return FinEncargo.Nada;
			var p = tipo >= 0 && tipo < PartePorTipo.Length ? PartePorTipo[tipo] : 0x93;
			if (p != 0x93)
				parte = p;
			banderas33 &= 0xdf;
			return (byte)encargo == 0xff ? FinEncargo.TerminaYArranca : FinEncargo.Termina;
		}

		// aeródromo (FUN_0040d89d, su vslot 0x298): tras lo de todo edificio, vslot 0x294(1, 0, 0, 3) y la parte 0x4b con 3 (vslot 0x28c).
		public static readonly (int A, int B, int C, int D) Aerodromo294 = (1, 0, 0, 3);
		// plataforma (FUN_0040de22, su vslot 0x298): tras lo de todo edificio, su parte animada 0x31 en (0x22, −0x2a) (vslot 0x290).
		public static readonly (int Parte, int X, int Y) PartePlataforma = (0x31, 0x22, -0x2a);
		// AL QUEDAR CONSTRUIDOS (su vslot 0x298, tras FUN_0040a059), en px desde la esquina de la huella (el exe resta 12·n):
		//  · fábrica (FUN_0040c232): parte 0x3c con 2 (0x28c) · 0x294(0x3b, 0, 0, 2) · parte 0x23 en (10, 3) (0x290)
		//  · fundición (FUN_0040c40c): 0x294(0x3f, 0x24, 0x23, 1) · parte 0x31 en (0x21, −0x11) (0x290)
		//  · mina (FUN_0040e025): 0x294(0x6d, 0x30, 0x2e, 3) · efecto 0x6c en (0x16, 0x12) con 3 (0x220)
		public static readonly (string Tipo, int Vslot, int Parte, int A, int B, int C)[] PartesAlConstruir =
		{
			("factory", 0x28c, 0x3c, 2, 0, 0), ("factory", 0x294, 0x3b, 0, 0, 2), ("factory", 0x290, 0x23, 10, 3, 0),
			("furnace", 0x294, 0x3f, 0x24, 0x23, 1), ("furnace", 0x290, 0x31, 0x21, -0x11, 0),
			("mine", 0x294, 0x6d, 0x30, 0x2e, 3), ("mine", 0x220, 0x6c, 0x16, 0x12, 3),
		};
		public static readonly (int Parte, int Valor) ParteAerodromo = (0x4b, 3);
		public static readonly (int Parte, int Valor, int Banderas) ParteTechCenter = (0x80, 2, 8);

		public static void DemolerMina(Action demoler, Action restaurarZona)
		{
			demoler();
			restaurarZona();
		}
	}
}
