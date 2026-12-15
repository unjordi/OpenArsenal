using OpenArsenal.Logica.Unidades;

namespace OpenArsenal.Motor.Unidades
{
	/// <summary>Lo que el golpe (Unidad.Golpe = FUN_00419724, Edificio.Golpe = FUN_0040bff2) y el impacto (FUN_0044546c) leen del atacante:
	/// tipo (0x28/0x38 para el rol del agresor), dueño (0xe0), id y +0x30 (avistamientos FUN_00422fa2), celda (FUN_00454dda) y su
	/// experiencia (0x34c bono ofensivo, 0x374 XP ofensiva con +0x30 &amp; 0x8000). Lo son las unidades de tierra y los aviones en vuelo, con
	/// las mismas vslots (medido: 0x374 = FUN_004199a0, 0x34c = FUN_004196dc, 0x174 = FUN_00454dda, 0x110 = FUN_00419907 en 0–53 salvo la
	/// 0x174 de 21 y 44).</summary>
	public interface IAtacante
	{
		int Tipo { get; }
		int Dueno { get; }
		uint Id { get; }
		int CeldaAtacante { get; }       // +0x34
		uint Banderas30 { get; set; }    // +0x30
		Experiencia Xp { get; }
	}
}

namespace OpenArsenal.Motor.Unidades
{
	public sealed partial class Unidad : IAtacante
	{
		int IAtacante.Tipo => Tipo;
		int IAtacante.Dueno => Dueno;
		uint IAtacante.Id => Id;
		int IAtacante.CeldaAtacante => Movil.Celda;
		uint IAtacante.Banderas30 { get => (uint)Movil.Banderas; set => Movil.Banderas = (Movil.Estado)value; }
		Experiencia IAtacante.Xp => Xp;
	}
}
