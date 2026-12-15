using System.Collections.Generic;
using System.Linq;

namespace OpenArsenal.Motor.Unidades
{
	// MÁQUINA DE TRABAJOS de un objeto del exe (docs/trabajos.md, docs/vslots-unidad.tsv):
	//  · pila +0x38 (lista enlazada {u16 id, siguiente}): 0x1b4 actual (0 si vacía) · 0x1b8 empujar (id ≠ 0) · 0x1bc sacar ·
	//    0x1c0 reemplazar la cima (o empujar si está vacía);
	//  · variables del trabajo +0x3c (lista {u16 clave, u16 valor}): 0x1d4 leer (0 si falta) · 0x1e0 fijar (0x1dc agrega AL FRENTE
	//    si falta) · 0x1e4 borrar;
	//  · enlaces +0x40 (rol → objeto): 0x1f8 obtener (null si falta) · 0x200 fijar (null no hace nada) · 0x204 quitar.
	public sealed class Trabajos
	{
		public const int NoJob = 0, GoDest = 1, Wait = 4, GoGoal = 5, GoBack = 0x1a, Work = 0x29, Exploit = 0x2a, Exploit2 = 0x2b, Supply = 0x2c,
			Supply2 = 0x2d, TskAbort = 0x33;

		readonly List<int> pila = new();                    // cima = último
		readonly List<(short Clave, short Valor)> variables = new();
		readonly List<(int Rol, object Objeto)> enlaces = new();   // en el orden de la lista (alta al frente)

		/// <summary>vslot 0x1b4 (FUN_0045583b): la cima, 0 si vacía.</summary>
		public int Actual => pila.Count == 0 ? NoJob : pila[^1];

		/// <summary>vslot 0x1b8 (FUN_0045584a): empuja si el id no es 0.</summary>
		public void Empujar(int id)
		{
			if (id != 0)
				pila.Add(id);
		}

		/// <summary>vslot 0x1bc (FUN_00455879): saca la cima si hay.</summary>
		public void Sacar()
		{
			if (pila.Count > 0)
				pila.RemoveAt(pila.Count - 1);
		}

		/// <summary>vslot 0x1c0 (FUN_00455894): con id ≠ 0, la cima pasa a ser el id (si la pila está vacía, lo empuja).</summary>
		public void Reemplazar(int id)
		{
			if (id == 0)
				return;
			if (pila.Count == 0)
				pila.Add(id);
			else
				pila[^1] = id;
		}

		/// <summary>Valor u16 de la variable <paramref name="clave"/>; 0 si no existe (FUN_0045597f).</summary>
		public int Leer(int clave)
		{
			foreach (var v in variables)
				if (v.Clave == (short)clave)
					return (ushort)v.Valor;
			return 0;
		}

		/// <summary>Valor u16 de la variable si existe (FUN_004559a1).</summary>
		public bool TryLeer(int clave, out int valor)
		{
			foreach (var v in variables)
				if (v.Clave == (short)clave)
				{
					valor = (ushort)v.Valor;
					return true;
				}

			valor = 0;
			return false;
		}

		/// <summary>Fija la variable (se guarda en 16 bits); si no existe la agrega al frente (FUN_004559cb → FUN_0045594e).</summary>
		public void Fijar(int clave, int valor)
		{
			for (var i = 0; i < variables.Count; i++)
				if (variables[i].Clave == (short)clave)
				{
					variables[i] = ((short)clave, (short)valor);
					return;
				}

			variables.Insert(0, ((short)clave, (short)valor));
		}

		/// <summary>Agrega la variable AL FRENTE sin buscarla (vslot 0x1dc = FUN_0045594e).</summary>
		public void Agregar(int clave, int valor) => variables.Insert(0, ((short)clave, (short)valor));

		/// <summary>Quita la primera variable con esa clave (FUN_004559fd).</summary>
		public void Borrar(int clave)
		{
			var i = variables.FindIndex(v => v.Clave == (short)clave);
			if (i >= 0)
				variables.RemoveAt(i);
		}

		/// <summary>Vacía los enlaces (vslot 0x21c).</summary>
		public void BorrarEnlaces() => enlaces.Clear();

		/// <summary>Vacía las variables (vslot 0x1f0 = FUN_00455a35).</summary>
		public void BorrarVariables() => variables.Clear();

		/// <summary>vslot 0x1f8 (FUN_00455ab4; FUN_00455a85 igual con un indicador): el primero del rol desde el frente; null si falta.</summary>
		public T Enlace<T>(int rol) where T : class => enlaces.Find(e => e.Rol == rol).Objeto as T;

		// medido igual al exe (docs/diferenciales.tsv): FUN_00455a56 (alta de un enlace al frente, 0x1fc)
		/// <summary>Fija el enlace del rol (FUN_00455ad4): si ya existe lo cambia en su lugar; si no, lo agrega AL FRENTE (0x1fc); con null no
		/// hace nada.</summary>
		public void Enlazar(int rol, object o)
		{
			if (o == null)
				return;
			var i = enlaces.FindIndex(e => e.Rol == rol);
			if (i >= 0)
				enlaces[i] = (rol, o);
			else
				enlaces.Insert(0, (rol, o));
		}

		/// <summary>Quita el enlace del rol (FUN_00455b07).</summary>
		public void Desenlazar(int rol)
		{
			var i = enlaces.FindIndex(e => e.Rol == rol);
			if (i >= 0)
				enlaces.RemoveAt(i);
		}

		/// <summary>vslot 0x20c = FUN_00455b3f: quita todos los enlaces cuyo objeto sea alguno de los dados.</summary>
		public void SoltarA(params object[] objetos) => enlaces.RemoveAll(e => System.Array.IndexOf(objetos, e.Objeto) >= 0);

		/// <summary>vslot 0x208 = FUN_00455b8a: suelta los enlaces a esos objetos salvo los de los roles dados.</summary>
		/// <summary>Los enlaces a <paramref name="viejo"/> pasan a <paramref name="nuevo"/>, en su lugar (el mismo objeto del exe con otra
		/// representación en el Motor).</summary>
		public void Sustituir(object viejo, object nuevo)
		{
			for (var i = 0; i < enlaces.Count; i++)
				if (ReferenceEquals(enlaces[i].Objeto, viejo))
					enlaces[i] = (enlaces[i].Rol, nuevo);
		}

		public void SoltarASalvo(int[] roles, params object[] objetos) =>
			enlaces.RemoveAll(e => System.Array.IndexOf(objetos, e.Objeto) >= 0 && System.Array.IndexOf(roles, e.Rol) < 0);

				/// <summary>Pila de la cima al fondo.</summary>
		public IEnumerable<int> Pila()
		{
			for (var i = pila.Count - 1; i >= 0; i--)
				yield return pila[i];
		}

		/// <summary>Variables en el orden de la lista (+0x3c).</summary>
		public IEnumerable<(int Clave, int Valor)> Variables() => variables.Select(v => ((int)(ushort)v.Clave, (int)(ushort)v.Valor));

		public IEnumerable<(int Rol, object Objeto)> Enlaces() => enlaces;

		/// <summary>Reemplaza todo el estado; la pila llega de la cima al fondo y las variables en el orden de la lista.</summary>
		public void Importar(IEnumerable<int> pilaCimaPrimero, IEnumerable<(int Clave, int Valor)> vars, IEnumerable<(int Rol, object Objeto)> enl)
		{
			pila.Clear();
			pila.AddRange(pilaCimaPrimero.Reverse());
			variables.Clear();
			variables.AddRange(vars.Select(v => ((short)v.Clave, (short)v.Valor)));
			enlaces.Clear();
			foreach (var (rol, o) in enl)
				enlaces.Add((rol, o));
		}

		/// <summary>Estado leído de un archivo: la pila de la cima al fondo; las variables y los enlaces en el orden del archivo, que el exe da
		/// de alta al frente (0x1dc, 0x1fc), así que la lista queda en el orden inverso, el mismo con el que se vuelven a escribir. Un rol
		/// repetido queda dos veces (FUN_00458ec6 no busca): la lectura (0x1f8) da el último del archivo y el guardado escribe los dos.</summary>
		public void ImportarDelArchivo(IEnumerable<int> pilaCimaPrimero, IEnumerable<(int Clave, int Valor)> vars, IEnumerable<(int Rol, object Objeto)> enl)
		{
			pila.Clear();
			pila.AddRange(pilaCimaPrimero.Reverse());
			variables.Clear();
			foreach (var v in vars)
				variables.Insert(0, ((short)v.Clave, (short)v.Valor));
			enlaces.Clear();
			foreach (var (rol, o) in enl)
				enlaces.Insert(0, (rol, o));
		}

		static readonly int[] RolesQueSobreviven = { 4, 0x12, 7, 9 };

		/// <summary>FUN_00455d68 (vslot 0x1ac): guarda los enlaces 4, 0x12, 7 y 9, vacía pila (0x1d0 = FUN_0045590f), variables (0x1f0) y enlaces (0x21c)
		/// y los da de alta de nuevo en ese orden (cada alta al frente: quedan 9, 7, 0x12, 4). Con <paramref name="conservar0e"/> conserva también la
		/// variable 0xe.</summary>
		public void Reiniciar(bool conservar0e)
		{
			var quedan = RolesQueSobreviven.Select(r => (Rol: r, O: Enlace<object>(r))).ToArray();
			var v0e = Leer(0xe);
			pila.Clear();
			variables.Clear();
			enlaces.Clear();
			foreach (var (rol, o) in quedan)
				Enlazar(rol, o);
			if (conservar0e)
				Fijar(0xe, v0e);
		}
	}
}
