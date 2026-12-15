using System.Collections.Generic;

namespace OpenArsenal.Motor.Infra
{
	/// <summary>Lo que las búsquedas globales del exe leen de un objeto.</summary>
	public interface IObjetoExe
	{
		/// <summary>+0x2c.</summary>
		uint Id { get; }

		/// <summary>vslot 0xa8.</summary>
		int Tipo { get; }

		/// <summary>+0x1c.</summary>
		int Dueno { get; }

		/// <summary>vslot 0x1f4: el objeto enlazado en el rol (null si no hay).</summary>
		object Enlace(int rol);
	}

	/// <summary>Las cinco listas globales de objetos del exe con sus cursores, en el orden en que las recorre FUN_004590c0: tierra
	/// (DAT_004c8d08), edificios (DAT_004c83a0), DAT_004d4af8, DAT_004c7e80 y adentro (DAT_004c8e48). El cursor es un índice (Count = el
	/// centinela); las búsquedas lo dejan donde se detuvieron, y el siguiente recorrido que no lo reinicia sigue de ahí.</summary>
	public sealed class ListasObjetos
	{
		public const int Tierra = 0, Edificios = 1, Adentro = 4;

		/// <summary>Lo que FUN_004590c0 devuelve con un id negativo (0xffffffff).</summary>
		public static readonly object Invalido = new();

		public readonly List<IObjetoExe>[] Listas = { new(), new(), new(), new(), new() };
		public readonly int[] Cursores = new int[5];

		/// <summary>FUN_004590c0: el objeto con ese id (+0x2c) buscando lista por lista; 0 → null, negativo → <see cref="Invalido"/>. Cada
		/// lista recorrida deja su cursor en el hallado o en el centinela.</summary>
		public object PorId(int id)
		{
			if (id < 1)
				return id != 0 ? Invalido : null;
			for (var k = 0; k < 5; k++)
			{
				var l = Listas[k];
				for (Cursores[k] = 0; Cursores[k] < l.Count; Cursores[k]++)
					if (l[Cursores[k]].Id == (uint)id)
						return l[Cursores[k]];
			}

			return null;
		}

		/// <summary>vslot 0x218 = FUN_00458f07: cada enlace guardado como id (rol, id) pasa a su objeto con <see cref="PorId"/>, en el orden
		/// de la lista de enlaces.</summary>
		public List<(int Rol, object Objeto)> Resolver(IEnumerable<(ushort Rol, uint Id)> ids)
		{
			var r = new List<(int, object)>();
			foreach (var (rol, id) in ids)
				r.Add((rol, PorId((int)id)));
			return r;
		}

		static readonly int[] OrdenResolver = { Tierra, 3, 2, Adentro, Edificios };

		/// <summary>FUN_00459203: recorre tierra, DAT_004c7e80, DAT_004d4af8, adentro y edificios llamando a la 0x218 de cada objeto
		/// (FUN_004591ca); el cursor de la lista recorrida vuelve al objeto tras cada llamada (las búsquedas por id lo mueven) y queda en el
		/// centinela.</summary>
		public void ResolverTodos(System.Action<IObjetoExe> resolver)
		{
			foreach (var k in OrdenResolver)
			{
				var l = Listas[k];
				for (Cursores[k] = 0; Cursores[k] < l.Count;)
				{
					var i = Cursores[k];
					resolver(l[i]);
					Cursores[k] = i + 1;
				}
			}
		}

		/// <summary>FUN_004190e0 (con FUN_00419028/FUN_00419040): cuántos objetos de la lista de adentro tienen al
		/// <paramref name="contenedor"/> en su enlace de rol 7 (la cuenta es un char: da la vuelta en 256); el cursor queda en el centinela.</summary>
		public byte ContarAdentro(object contenedor)
		{
			byte n = 0;
			var l = Listas[Adentro];
			for (Cursores[Adentro] = 0; Cursores[Adentro] < l.Count;)
				if (ReferenceEquals(l[Cursores[Adentro]++].Enlace(7), contenedor))
					n++;
			return n;
		}

		/// <summary>FUN_0040e73e: pone el cursor de edificios al principio y busca.</summary>
		public IObjetoExe PrimerEdificio(int tipo, int dueno)
		{
			Cursores[Edificios] = 0;
			return SiguienteEdificio(tipo, dueno);
		}

		/// <summary>FUN_0040e75b: el siguiente edificio desde el cursor con ese tipo (vslot 0xa8) y dueño (+0x1c), comparados como char; null
		/// al llegar al centinela. El cursor queda tras el devuelto.</summary>
		public IObjetoExe SiguienteEdificio(int tipo, int dueno)
		{
			var l = Listas[Edificios];
			while (Cursores[Edificios] < l.Count)
			{
				var o = l[Cursores[Edificios]++];
				if ((sbyte)o.Tipo == (sbyte)tipo && (sbyte)o.Dueno == (sbyte)dueno)
					return o;
			}

			return null;
		}
	}
}
