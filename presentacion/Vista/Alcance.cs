using System;

namespace OpenArsenal.Presentacion.Vista
{
	/// <summary>FUN_0041844f: el cuadro del alcance del arma alrededor de una unidad; la vslot 0x304 lo pide (FUN_00418593 en las unidades,
	/// FUN_004038d8 en el avión posado).</summary>
	public static class Alcance
	{
		/// <summary>Color DAT_004d3fc8 = (0xff, 0, 0); ancho de línea 3; el nombre del arma con FUN_0041dd47 en alineación 10, fuente 1.</summary>
		public const int Ancho = 3, Alineacion = 10, Fuente = 1;

		/// <summary>Con arma ≠ 0: las esquinas (x ∓ r, y ∓ r) con r = alcance·24 proyectadas (FUN_0047acb2) unidas en el orden del exe
		/// (arriba, izquierda, derecha, abajo) con el puntero 0x4baad4, y el nombre del arma (texto <paramref name="textoId"/>, tabla
		/// 0x4bc3c0 + arma·0x1e; el alcance es el byte 0x4bc3cc + arma·0x1e) en la esquina de arriba a la derecha.</summary>
		/// <summary>FUN_00418593 (vslot 0x304 de las unidades): ¿dónde se dibuja? En su punto (+0x10, +0x12) si su arma (0xb0) no es 0 y
		/// su 0x8c (constante de la clase, Motor.Datos.Vslots.UnidadMuestraAlcance) es verdadera; si no, en ninguno.</summary>
		public static (int X, int Y)? DeUnidad(int arma, bool muestra, int px, int py) =>
			(byte)arma != 0 && muestra ? (px, py) : null;

		/// <summary>La base del avión posado que da su 0x4ac (FUN_0040415f: el enlace 4, o el aeródromo que busca y enlaza).</summary>
		public abstract record BasePosado;

		/// <summary>Aeródromo: su 0x270 (FUN_00409dcd) escribe el ancla = esquina·24 + huella·12 en cada eje, envuelta al mundo en px (más allá
		/// del tamaño resta una vuelta, negativa suma una: FUN_0047ae16 / FUN_0047ae37).</summary>
		public sealed record BaseEdificio(int X, int Y, int Huella) : BasePosado;

		/// <summary>Portaaviones: su 0x270 (FUN_00418d33) no escribe la salida ni saca sus dos argumentos: devuelve el u32 de la tabla de
		/// unidades +0x4c del tipo (0x4b922c + tipo·0x54 = la pila global DAT_004c8e20), así que el punto es el u32 que hay ahí (en el exe, la
		/// dirección del búfer de esa pila, de FUN_00409d4d) y el arma que recibe FUN_0041844f es el argumento que quedó en la pila: la
		/// dirección de la salida, ESP al entrar a la 0x304 − 8, su byte bajo. NOTA DEL REMAKE: las dos son direcciones del exe; quien
		/// llama decide qué pasar.</summary>
		public sealed record BasePortaaviones(uint Palabra, uint PilaAlEntrar) : BasePosado;

		/// <summary>FUN_004038d8 (vslot 0x304 del avión posado): con base y arma (0xb0) ≠ 0, el cuadro en el punto que da la 0x270 de la base y
		/// con el arma que llega a FUN_0041844f (la suya; con el portaaviones, la de <see cref="BasePortaaviones"/>).</summary>
		public static (int X, int Y, int Arma)? DePosado(int arma, BasePosado b, int anchoMundo, int altoMundo)
		{
			if (b == null || (byte)arma == 0)
				return null;
			static int Envolver(int v, int t) => v > t ? v - t : v < 0 ? v + t : v;   // FUN_0047ae16 / FUN_0047ae37
			return b switch
			{
				BaseEdificio e => (Envolver((short)(e.Huella * 0xc + e.X * 0x18), anchoMundo), Envolver((short)(e.Huella * 0xc + e.Y * 0x18), altoMundo), (byte)arma),
				BasePortaaviones u => ((short)(u.Palabra & 0xffff), (short)(u.Palabra >> 16), (byte)(u.PilaAlEntrar - 8)),
				_ => null,
			};
		}

		public static void Dibujar(int x, int y, int arma, int alcance, int textoId, Func<int, int, (int X, int Y)> proyectar,
			Action<int, int, int, int> linea, Action<int, int, int> texto)
		{
			if ((byte)arma == 0)
				return;
			var r = alcance * 24;
			var a = proyectar((short)(x - r), (short)(y - r));
			var b = proyectar((short)(x + r), (short)(y - r));
			var c = proyectar((short)(x - r), (short)(y + r));
			var d = proyectar((short)(x + r), (short)(y + r));
			linea(a.X, a.Y, b.X, b.Y);
			linea(a.X, a.Y, c.X, c.Y);
			linea(b.X, b.Y, d.X, d.Y);
			linea(c.X, c.Y, d.X, d.Y);
			texto(b.X, b.Y, textoId);
		}
	}
}
