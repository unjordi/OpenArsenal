using System.Collections.Generic;
using OpenArsenal.Logica.Campamento;

namespace OpenArsenal.Motor
{
	// FASE 1 de la IA = FUN_00425c57 (elegir y cancelar la producción de las fábricas de la CPU) con la vslot 0x308 de los edificios =
	// FUN_0040b5be.
	public sealed partial class Partida
	{
		/// <summary>FUN_00425c43: tipos de logística (0–2 y el tanquero 0x13).</summary>
		static bool Logistica(int tipo) => (byte)tipo <= 2 || (byte)tipo == 0x13;

		/// <summary>FASE 1 = FUN_00425c57 para el campamento de <paramref name="dueno"/> (solo CPU, 0xe8). De sus edificios: fábrica,
		/// astillero, aeródromo y centro tecnológico (1, 3, 4, 9) ociosos (+0x33 &amp; 0x36 = 0) → L1; con encargo (+0x48 ≠ 0xff) → L2; grupos
		/// (14) → L2. Con L1: cada uno elige (0x308 = <see cref="ElegirProduccionIA"/> sobre L2) y, si quedó con encargo, entra a L2. L2 se queda
		/// con los que no son grupo, con encargo, +0x30 &amp; 0x10000000 y sin 0x20000000. Si queda más de uno, o uno que no es de logística
		/// (FUN_00425c43): por cada recurso r con el stock del campamento (0x118(r)) bajo 5000, el de L2 con más pagado (variable 0xf + r,
		/// 0x1d4) —o el que no es de logística frente a un mejor que sí— pierde su encargo (0xff) y sale de L2.</summary>
		void FaseProduccion(int dueno)
		{
			if (!cpu[dueno])
				return;
			var l1 = new List<Unidades.Edificio>();
			var l2 = new List<Unidades.Edificio>();
			foreach (var e in Edificios)
			{
				if ((byte)e.Dueno != (byte)dueno)
					continue;
				if (e.Tipo is 1 or 3 or 4 or 9)
				{
					if ((e.Banderas33 & 0x36) == 0)
						l1.Add(e);
					else if ((byte)e.Encargo != 0xff)
						l2.Add(e);
				}
				else if (e.Tipo == 14)
					l2.Add(e);
			}

			if (l1.Count == 0)
				return;
			foreach (var f in l1)
			{
				ElegirProduccionIA(f, l2);
				if ((byte)f.Encargo != 0xff)
					l2.Add(f);
			}

			l2.RemoveAll(o => o.Tipo == 14 || (byte)o.Encargo == 0xff || (o.Banderas & 0x10000000) == 0 || (o.Banderas & 0x20000000) != 0);
			if (l2.Count == 0 || l2.Count == 1 && Logistica(l2[0].Encargo))
				return;
			for (var r = 0; r < 3; r++)
			{
				var stock = r switch { 0 => Finanzas[dueno], 1 => Metal[dueno], _ => Combustible[dueno] };
				if ((uint)stock >= 5000)
					continue;
				Unidades.Edificio mejor = null;
				short valor = 0;
				foreach (var p in l2)
				{
					p.Trabajos.TryLeer(0xf + r, out var v);
					if (valor < (short)v || !Logistica(p.Encargo) && mejor != null && Logistica(mejor.Encargo))
						(mejor, valor) = (p, (short)v);
				}

				if (mejor != null)
				{
					mejor.Encargo = 0xff;
					l2.Remove(mejor);
				}
			}
		}

		/// <summary>vslot 0x308 = FUN_0040b5be (solo CPU y sin +0x33 &amp; 4): candidatos = los tipos que produce (+4..+5 de la tabla) que puede
		/// pagar (~FUN_0040ae3a; uno de la misma clase con menos fuerza lo sustituye: <see cref="IA.CandidatosProduccion"/>). De
		/// <paramref name="otros"/>: los edificios de su tipo con encargo y los grupos que quieren algo de esas clases (FUN_00426e69), con ruta
		/// de costo &lt; 0x32 desde su 0xc4 (~FUN_0045c488: locomoción del Jeep 4 hasta su 0xb4 si su 0x2c, la del tanquero 0x13 hasta su 0xb8 si
		/// no). Sortea el encargo en las bolsas de los grupos (<see cref="IA.ElegirProduccion"/>).</summary>
		void ElegirProduccionIA(Unidades.Edificio f, List<Unidades.Edificio> otros)
		{
			if (f.Dueno is < 0 or >= 8 || !cpu[f.Dueno] || (f.Banderas33 & 4) != 0)
				return;
			int desde = Datos.Edificios.ProduceDesde[f.Tipo], hasta = Datos.Edificios.ProduceHasta[f.Tipo];
			var permitidos = new List<(int, int, int)>();
			for (var t = desde; t <= hasta; t++)
				if (PuedeProducir(f.Dueno, t))
					permitidos.Add((t, Datos.Unidades.Clase[t], Datos.Unidades.Fuego[t]));
			var candidatos = IA.CandidatosProduccion(permitidos);
			if (candidatos.Count == 0)
				return;

			var porTierra = f.Tipo != 3;   // 0x2c: fábrica, aeródromo y centro tecnológico; el astillero no
			var origen = f.PuntoSalida(Mundo);
			var fabricas = new List<Unidades.Edificio>();
			var grupos = new List<(IReadOnlyList<(int, int, int, int)>, bool)>();
			foreach (var o in otros)
			{
				var grupo = o.Tipo == 14;
				if (!(o.Tipo == f.Tipo && (byte)o.Encargo != 0xff || grupo && GrupoQuiere(o, candidatos)))
					continue;
				var destino = grupo ? o.Puntos[porTierra ? 0 : 1] : porTierra ? o.Entrada(Mundo) : o.PuntoAgua(Mundo);
				if (!Mundo.CostoRuta(porTierra ? 4 : 0x13, origen, destino, 0x32, out _))
					continue;
				if (grupo)
					grupos.Add((Cupos(o), (o.Banderas33 & 4) != 0));
				else
					fabricas.Add(o);
			}

			if (grupos.Count == 0)
				return;
			if (IA.ElegirProduccion(candidatos, grupos, tipo => fabricas.FindAll(x => (byte)x.Encargo == tipo).Count, Azar) is int elegido)
				f.Encargo = elegido;
		}

		/// <summary>FUN_00426e69: alguna entrada de cupo (+0x50, hasta la clase 0) con actual &lt; alto cuya clase es la de un candidato.</summary>
		static bool GrupoQuiere(Unidades.Edificio g, List<(int Tipo, int Clase)> candidatos)
		{
			foreach (var (clase, alto, _, actual) in Cupos(g))
			{
				if (clase == 0)
					return false;
				if (actual < alto && candidatos.Exists(c => c.Clase == clase))
					return true;
			}

			return false;
		}

		/// <summary>Los 10 cupos del grupo (+0x50): clase, alto (+1), mínimo (+2), actual (+3).</summary>
		static List<(int, int, int, int)> Cupos(Unidades.Edificio g)
		{
			var c = new List<(int, int, int, int)>();
			for (var i = 0; g.Cupo != null && i < 10 && i * 4 + 3 < g.Cupo.Length; i++)
				c.Add((g.Cupo[i * 4], g.Cupo[i * 4 + 1], g.Cupo[i * 4 + 2], g.Cupo[i * 4 + 3]));
			return c;
		}
	}
}
