using System;

namespace OpenArsenal.Logica.Construccion
{
	// Ocio del bulldozer (FUN_004105db). La obra completa (cobro, nivelación, recorrido de la huella, aborto) vive en motor/Unidades/Obra.cs.
	public static class Obra
	{
		// OCIO DEL BULLDOZER (FUN_004105db, vslot 0x470): quita +0x30 & 0x1000. Con grupo (enlace 0x12): si el grupo ataca (+0x33 & 2) y
		// está en su misma zona (FUN_00431fce con la zona +0x82 del grupo) lo sigue (vslot 0x468) y devuelve eso. Si no, cuenta atrás en la
		// variable 8 (250 si no existe): al llegar a 0 lo sigue y, si no pudo y el grupo tiene +0x30 & 0x1000, apila el trabajo 0x36 (las
		// dos cosas cuentan como hecho); si no, baja 1. Sin grupo, nada.
		public const int EsperaOcioBulldozer = 0xfa, TrabajoOcioGrupo = 0x36;
		public enum OcioBulldozer { Nada, Siguio, Apilar }
		public static OcioBulldozer Ocio(ref int banderas30, bool hayGrupo, int banderas33Grupo, int banderas30Grupo, Func<bool> mismaZona,
			ref int? variable8, Func<bool> seguirGrupo)
		{
			banderas30 &= ~0x1000;
			if (!hayGrupo)
				return OcioBulldozer.Nada;
			if ((banderas33Grupo & 2) != 0 && mismaZona())
				return seguirGrupo() ? OcioBulldozer.Siguio : OcioBulldozer.Nada;
			var cuenta = variable8 ?? EsperaOcioBulldozer;
			if ((short)cuenta != 0)
			{
				variable8 = (ushort)(cuenta - 1);
				return OcioBulldozer.Nada;
			}

			if (seguirGrupo())
				return OcioBulldozer.Siguio;
			return (banderas30Grupo & 0x1000) != 0 ? OcioBulldozer.Apilar : OcioBulldozer.Nada;
		}
	}
}
