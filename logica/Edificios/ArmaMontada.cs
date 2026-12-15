using System;

namespace OpenArsenal.Logica.Edificios
{
	// ARMA MONTADA del búnker y la rotonda: la torreta o la defensa producida es un objeto aparte que ocupa la huella del edificio
	// (vslot 0x164 = FUN_004164ca: el objeto de la celda base que no es el edificio).
	// · AlMorir (FUN_004165a6, vslot 0x2a0): si hay arma montada, la marca muerta (su vslot 0x248) y el edificio retoma su huella.
	// · RetomarHuella (FUN_00416403, vslot 0x330): recorre el cuadrado de lado = tamaño del tipo (tabla de edificios 0x4b7cd6 + tipo·0x40,
	//   byte +0) desde la celda base (+0x34, +0x35) y, donde el objeto de la celda es el mismo que el de la celda base, pone el nuevo.
	public static class ArmaMontada
	{
		// PARTE GIRATORIA de la rotonda (FUN_00416768, vslot 0x338): parte 0x7f (vslot 0x220: 0, −11, −9, 2, 0) a la que luego se le fija la
		// animación (FUN_004460e9 con 0x7f, 0x20, −11, −11). Esa parte guarda en +0x22 el rumbo que usa la entrega (Encargo.EntregaRotonda).
		public static readonly (int Parte, int A, int Dx, int Dy, int B, int C) ParteRotonda = (0x7f, 0, -11, -9, 2, 0);
		public static readonly (int Parte, int Banderas, int X, int Y) AnimacionRotonda = (0x7f, 0x20, -11, -11);

		// AL ACTIVARSE LA ROTONDA (FUN_004167a2, vslot 0x29c): gira a un rumbo al azar de 16 (FUN_00471b0f(0x10) → su vslot 0x338).
		public static int RumboAlActivar(IAzar azar) => azar.Siguiente(0x10);

		// ROTONDA TOMA EL RUMBO DE SU DEFENSA (FUN_004167bc, vslot 0x334): si en la celda base hay una UNIDAD (vslot 0x24) gira a su rumbo
		// (+0x4d, vslot 0x338); siempre retoma su huella (vslot 0x330 = RetomarHuella). Devuelve el rumbo o null.
		public static int? RumboDeSuDefensa(bool hayObjeto, bool esUnidad, int rumboObjeto) =>
			hayObjeto && esUnidad ? (byte)rumboObjeto : (int?)null;

		// CENTRO DE LA HUELLA (FUN_0040a3cc, vslot 0xc0 de los edificios): esquina + (huella − 1) / 2 en x e y, envuelto.
		public static (int X, int Y) CentroHuella(int x, int y, int huella, Func<int, int> envolverX, Func<int, int> envolverY)
		{
			var m = ((byte)huella - 1) / 2;
			return ((byte)envolverX((byte)x + m), (byte)envolverY((byte)y + m));
		}

		public static void AlMorir<T>(T arma, Action<T> marcarMuerta, Action retomarHuella) where T : class
		{
			if (arma == null)
				return;
			marcarMuerta(arma);
			retomarHuella();
		}

		public static void RetomarHuella<T>(int x0, int y0, int lado, Func<int, int, T> objetoEn, Action<int, int, T> poner, T nuevo)
			where T : class
		{
			var base0 = objetoEn(x0, y0);
			for (var dy = 0; dy < lado; dy++)
				for (var dx = 0; dx < lado; dx++)
					if (ReferenceEquals(objetoEn(x0 + dx, y0 + dy), base0))
						poner(x0 + dx, y0 + dy, nuevo);
		}
	}
}
