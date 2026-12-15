using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json;
using OpenArsenal.Presentacion.Widgets;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Widgets;

/// <summary>Nombres de clase (vslot 0x8) y tamaños (vslot 0x4) contra el exe: Widgets/datos/nombres.json lo vuelca herramientas/widgets-exe.py
/// nombres llamando cada getter que lista la revisión (docs/revision-codigo/w-widgets.md); aquí se pide lo mismo a la clase del remake.
/// Los getters no leen el objeto: la instancia se crea sin constructor.</summary>
public class NombresTests
{
	static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Widgets", "datos", "nombres.json"))).RootElement;

	static bool EsEspecial(JsonElement c) => c.GetProperty("miembro").GetString() is "BuscarClave" or "Rotulos" or "ConArma" or "Aereo";

	/// <summary>Los valores que no son un getter sin argumentos: BuscarClave del botón de página con claves al azar, el color de los rótulos
	/// en 24 bits y los conjuntos de tipos de la enciclopedia.</summary>
	static bool Especial(JsonElement c)
	{
		switch (c.GetProperty("miembro").GetString())
		{
			case "BuscarClave":
				var a = c.GetProperty("args").EnumerateArray().Select(v => v.GetUInt32()).ToArray();
				var pb = (PageBtn)RuntimeHelpers.GetUninitializedObject(typeof(PageBtn));
				Assert.Equal(c.GetProperty("valor").GetInt32() != 0, pb.BuscarClave(a[0], a[1], out _));
				return true;
			case "Rotulos":
				Assert.Equal(c.GetProperty("valor").GetUInt32(), new Interfaz().Rotulos);
				return true;
			case "ConArma":
			case "Aereo":
				var exe = c.GetProperty("valor").EnumerateArray().Select(v => v.GetInt32() != 0).ToArray();
				Func<int, bool> f = c.GetProperty("miembro").GetString() == "ConArma" ? Card.ConArma : Card.Aereo;
				Assert.Equal(exe, Enumerable.Range(0, exe.Length).Select(f).ToArray());
				Assert.Contains(true, exe);
				return true;
		}
		return false;
	}

	[Fact]
	public void CadaClaseDevuelveElNombreYElTamanoDelExe()
	{
		var tipos = typeof(Win).Assembly.GetTypes();
		var casos = Datos.EnumerateArray().ToList();
		Assert.Contains(casos, c => !EsEspecial(c));
		Assert.Contains(casos, c => c.GetProperty("miembro").GetString() == "BuscarClave");
		Assert.Contains(casos, c => c.GetProperty("miembro").GetString() == "Tamano");
		foreach (var c in casos)
		{
			if (Especial(c)) continue;
			var clase = c.GetProperty("clase").GetString()!;
			var miembro = c.GetProperty("miembro").GetString()!;
			var t = tipos.Single(x => x.Name == clase && !x.IsNested || x.Name == clase && x.IsNested && tipos.All(y => y.Name != clase || y == x));
			var m = t.GetMethod(miembro, BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static, Type.EmptyTypes)
				?? t.GetProperty(miembro, BindingFlags.Public | BindingFlags.Static)!.GetMethod!;
			var obj = m.IsStatic ? null : RuntimeHelpers.GetUninitializedObject(t);
			var v = m.Invoke(obj, null);
			if (miembro == "Nombre")
				Assert.True(c.GetProperty("valor").GetString() == (string)v!, $"{clase}.Nombre (FUN_{c.GetProperty("fun").GetString()}): exe {c.GetProperty("valor").GetString()} · remake {v}");
			else
				Assert.True(c.GetProperty("valor").GetInt32() == Convert.ToInt32(v), $"{clase}.{miembro}: exe {c.GetProperty("valor").GetInt32()} · remake {v}");
		}
	}
}
