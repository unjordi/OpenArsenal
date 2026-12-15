using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Motor.Unidades;
using Xunit;

namespace OpenArsenal.Motor.Tests
{
	/// <summary>Qué blancos acepta cada unidad (vslot 0x310): una unidad A del tipo, del dueño 4, y un blanco de cada clase —una unidad de cada tipo 0–44 del dueño 3, el
	/// caza en vuelo 1446 de la partida 04 (aire) y la fábrica 1021 (edificio)—; <see cref="Partida.PuedeAtacar"/> responde lo mismo que el exe en los 47 blancos. Datos:
	/// <c>diferencial/prueba_blancos.py EXE motor-pruebas/datos/blancos/blancos.json 10,11,12,13,14,15,16,17,18</c>.</summary>
	static class BlancosDelArma
	{
		public static void Verificar(int tipo)
		{
			var raiz = new DirectoryInfo(AppContext.BaseDirectory);
			while (!File.Exists(Path.Combine(raiz.FullName, "motor-pruebas", "datos", "blancos", "blancos.json")))
				raiz = raiz.Parent;
			var datos = JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, int>>>(File.ReadAllText(Path.Combine(raiz.FullName, "motor-pruebas", "datos", "blancos", "blancos.json")))[tipo.ToString()];
			var p = PartidasDeUnidades.Partida();
			var a = ((IPartidaFabrica)p).CrearUnidad(tipo, 4, 4, (10 + tipo) | 100 << 8, 0);
			var difieren = new List<string>();
			foreach (var (clave, esperado) in datos)
			{
				object blanco = clave switch
				{
					"aire" => p.PorId(1446),
					"edificio" => p.PorId(1021),
					_ => ((IPartidaFabrica)p).CrearUnidad(int.Parse(clave[1..]), 3, 3, (20 + int.Parse(clave[1..]) % 20) | (60 + int.Parse(clave[1..]) / 20 * 3) << 8, 0),
				};
				if ((esperado != 0) != p.PuedeAtacar(a, blanco))
					difieren.Add($"{clave}: exe {esperado}");
			}

			Assert.True(difieren.Count == 0, $"tipo {tipo}: {string.Join(", ", difieren)}");
		}
	}
}
