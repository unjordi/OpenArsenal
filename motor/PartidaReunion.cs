namespace OpenArsenal.Motor
{
	public sealed partial class Partida
	{
		/// <summary>Punto de reunión de un edificio (comando de red 0x26 → FUN_0047445c → vslot 0x30c = FUN_0040b937(celda); lo manda la interfaz
		/// con el cursor 0x2f, el edificio seleccionado y la celda bajo el ratón): su grupo en la lista del humano DAT_004d6628 (FUN_0042594c:
		/// el de su celda y dueño con el enlace 4 = el edificio, o uno nuevo con FUN_00409c73(14) y FUN_00426b98) y la ruta hasta la celda
		/// (FUN_004288d3) con la locomoción del jeep (4) y paso 6 si el edificio es de tierra (0x2c = 1), o la del 0x13 y paso 9 en astillero,
		/// refinería y plataforma (0x2c = 0).</summary>
		public void OrdenReunion(Unidades.Edificio b, int celda)
		{
			var g = GrupoDe(b.Dueno, b);
			if (g == null)
			{
				g = CrearGrupo(b.Dueno, b.DuenoOriginal, b.X, b.Y);
				IniciarGrupo(g, b);
			}
			else
				g.Trabajos.Enlazar(4, b);
			var tierra = b.Tipo is not (3 or 5 or 11);
			RehacerRuta(g, tierra ? 4 : 0x13, celda, tierra ? 6 : 9);
		}
	}
}
