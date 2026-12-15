using System.Collections.Generic;

namespace OpenArsenal.Motor.Infra
{
	/// <summary>Guardado de las tres listas del objeto base (vslots 0x1c8–0x214 de todo objeto del juego) con AdfObj: pila de trabajos
	/// (+0x38, u16), variables (+0x3c, pares u16) y enlaces (+0x40, rol u16 + id u32 del objeto enlazado, su +0x2c). Cada lista va con su
	/// cuenta en u16 (vslot 0x70 de AdfObj: la cuenta se trunca; si queda en 0 no se escribe ningún elemento).</summary>
	/// <summary>Lo que las listas del objeto necesitan de un archivo de AdfObj para leer: <see cref="ArchivoAdf"/> o un lector de bytes del escenario.</summary>
	public interface ILecturaAdf
	{
		ushort LeerU16();
		uint LeerU32();
	}

	/// <summary>Lo que necesitan para escribir: <see cref="EscritorAdf"/> o un escritor binario del .agf/.gam.</summary>
	public interface IEscrituraAdf
	{
		void U16(ushort v);
		void U32(uint v);
	}

	/// <summary>Un <see cref="Archivos.Lector"/> (el .agf/.gam en memoria) como archivo de AdfObj.</summary>
	public sealed class LecturaDeLector : ILecturaAdf
	{
		readonly Archivos.Lector r;
		public LecturaDeLector(Archivos.Lector r) => this.r = r;
		public ushort LeerU16() => r.U16();
		public uint LeerU32() => r.U32();
	}

	/// <summary>Un <see cref="System.IO.BinaryWriter"/> (el .agf/.gam que se escribe) como archivo de AdfObj.</summary>
	public sealed class EscrituraDeBinario : IEscrituraAdf
	{
		readonly System.IO.BinaryWriter w;
		public EscrituraDeBinario(System.IO.BinaryWriter w) => this.w = w;
		public void U16(ushort v) => w.Write(v);
		public void U32(uint v) => w.Write(v);
	}

	public static class GuardadoObjeto
	{
		/// <summary>vslot 0x1c8 (FUN_00458d71): los trabajos desde la cabeza de la lista.</summary>
		public static void EscribirTrabajos(IEscrituraAdf e, IReadOnlyList<ushort> trabajos)
		{
			e.U16((ushort)trabajos.Count);
			if ((short)trabajos.Count != 0)
				foreach (var t in trabajos)
					e.U16(t);
		}

		/// <summary>vslot 0x1e8 (FUN_00458de8).</summary>
		public static void EscribirVariables(IEscrituraAdf e, IReadOnlyList<(ushort Clave, ushort Valor)> variables)
		{
			e.U16((ushort)variables.Count);
			if ((short)variables.Count != 0)
				foreach (var (k, v) in variables)
				{
					e.U16(k);
					e.U16(v);
				}
		}

		/// <summary>vslot 0x210 (FUN_00458e77): rol y el id (+0x2c) del objeto enlazado.</summary>
		public static void EscribirEnlaces(IEscrituraAdf e, IReadOnlyList<(ushort Rol, uint Id)> enlaces)
		{
			e.U16((ushort)enlaces.Count);
			if ((short)enlaces.Count != 0)
				foreach (var (r, id) in enlaces)
				{
					e.U16(r);
					e.U32(id);
				}
		}

		/// <summary>vslot 0x1cc (FUN_00458db3): cuenta u16 y cada trabajo, en el orden en que se dan de alta (vslot 0x1c4).</summary>
		public static List<ushort> LeerTrabajos(ILecturaAdf a)
		{
			var l = new List<ushort>();
			for (int i = 0, n = a.LeerU16(); i < n; i++)
				l.Add(a.LeerU16());
			return l;
		}

		/// <summary>vslot 0x1ec (FUN_00458e36): pares en el orden de alta (vslot 0x1dc).</summary>
		public static List<(ushort, ushort)> LeerVariables(ILecturaAdf a)
		{
			var l = new List<(ushort, ushort)>();
			for (int i = 0, n = a.LeerU16(); i < n; i++)
			{
				var k = a.LeerU16();
				l.Add((k, a.LeerU16()));
			}

			return l;
		}

		/// <summary>vslot 0x214 (FUN_00458ec6): rol u16 e id u32 en el orden de alta (vslot 0x1fc); la vslot 0x218 (FUN_00458f07) cambia
		/// después cada id por su objeto (FUN_004590c0, listas globales: tramo de objetos).</summary>
		public static List<(ushort, uint)> LeerEnlaces(ILecturaAdf a)
		{
			var l = new List<(ushort, uint)>();
			for (int i = 0, n = a.LeerU16(); i < n; i++)
			{
				var r = a.LeerU16();
				l.Add((r, a.LeerU32()));
			}

			return l;
		}
	}

	/// <summary>Bloques «u32 largo + datos» en un archivo de AdfObj.</summary>
	public static class Bloques
	{
		/// <summary>FUN_0046f272: salta <paramref name="n"/> bloques (lee el largo con 0x4c y salta con 0x98).</summary>
		public static void Saltar(ArchivoAdf a, int n)
		{
			for (; n != 0; n--)
				a.Saltar((int)a.LeerU32());
		}

		/// <summary>FUN_0046f29e: copia <paramref name="n"/> bloques: el largo (0x74) y los datos desde la posición del origen (0x68), y salta
		/// el bloque en el origen.</summary>
		public static void Copiar(EscritorAdf destino, ArchivoAdf origen, int n)
		{
			for (; n != 0; n--)
			{
				var v = origen.LeerU32();
				destino.U32(v);
				var d = origen.Mirar((int)v);
				destino.Escribir(d, d.Length);
				origen.Saltar((int)v);
			}
		}
	}
}
