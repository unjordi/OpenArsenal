// GENERADO por herramientas/investigacion-motor.py desde el exe: NO editar a mano.
namespace OpenArsenal.Motor.Datos
{
	// Tabla de investigación 0x4c3830 (39 tecnologías).
	public static class Investigacion
	{
		// la deja su inicializador FUN_00460d7a (vive todo el juego: la destruye FUN_004610ad al salir; aquí es estática)
		public const int Total = 39;
		// +2: pasos
		public static readonly ushort[] Tiempo = { 25, 25, 25, 50, 50, 50, 50, 100, 200, 50, 100, 100, 200, 100, 250, 500, 100, 200, 100, 200, 50, 50, 100, 200, 200, 250, 250, 250, 200, 250, 500, 500, 250, 500, 50, 100, 100, 100, 200 };
		// +4: costo en finanzas
		public static readonly ushort[] Costo = { 2000, 2000, 2000, 5000, 5000, 10000, 5000, 10000, 20000, 5000, 10000, 10000, 20000, 10000, 20000, 50000, 10000, 20000, 10000, 20000, 5000, 10000, 20000, 50000, 50000, 50000, 50000, 50000, 50000, 60000, 60000, 60000, 60000, 60000, 10000, 20000, 20000, 10000, 50000 };
		// +0x10: prerrequisitos (bit i = tecnología i; 39–43 nación, 44/45 llaves)
		public static readonly ulong[] Prerrequisitos = { 0x0UL, 0x0UL, 0x0UL, 0x0UL, 0x2UL, 0x2UL, 0x1UL, 0x40UL, 0x80UL, 0x2UL, 0x200UL, 0x4UL, 0x800UL, 0x9UL, 0x2000UL, 0x4000UL, 0xaUL, 0x10000UL, 0xcUL, 0x40000UL, 0x4UL, 0x6UL, 0x200008UL, 0x400000UL, 0x8000080000UL, 0x20000800000UL, 0x10000000500UL, 0x80000000400UL, 0x40000001000UL, 0x8001820000UL, 0x10004800000UL, 0x20002008000UL, 0x40010020000UL, 0x80008800000UL, 0x40UL, 0x840000UL, 0x2000UL, 0x100000UL, 0x800800UL };
	}
}
