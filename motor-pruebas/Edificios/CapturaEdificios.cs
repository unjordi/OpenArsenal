using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Xunit;

namespace OpenArsenal.Motor.Tests.Edificios
{
	/// <summary>Lo que el exe da de cada edificio de la partida 04 (datos/edificios.json, `diferencial/captura_edificios.py <exe>`): partes
	/// animadas recién cargada la partida y la cuenta +0x49 de las minas antes y tras 52 ticks.</summary>
	static class CapturaEdificios
	{
		public record Fila(uint Id, int Tipo, int Variante, bool Fuego, bool FuegoGrande, string Partes);

		static JsonElement Raiz() => JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "datos", "edificios.json"))).RootElement;

		public static Fila[] Edificios() => Raiz().GetProperty("edificios").EnumerateArray().Select(e => new Fila(e.GetProperty("id").GetUInt32(), e.GetProperty("tipo").GetInt32(),
			e.GetProperty("variante").GetInt32(), e.GetProperty("fuego").GetBoolean(), e.GetProperty("fuegoGrande").GetBoolean(), e.GetProperty("partes").GetString())).ToArray();

		public static (uint Id, int Antes, int Despues)[] Minas() => Raiz().GetProperty("minas").EnumerateArray()
			.Select(m => (m.GetProperty("id").GetUInt32(), m.GetProperty("antes").GetInt32(), m.GetProperty("despues").GetInt32())).ToArray();

		public static (int Vida, string Partes, string Produccion, string ProduccionAntes) Rotonda()
		{
			var r = Raiz().GetProperty("rotonda");
			return (r.GetProperty("vida").GetInt32(), r.GetProperty("partes").GetString(), r.GetProperty("produccion").GetString(), r.GetProperty("produccionAntes").GetString());
		}

		public static (int[] Dueno, int[] Territorio, int[] Finanzas) Casa(string escenario = "casa")
		{
			var c = Raiz().GetProperty(escenario);
			int[] Lista(string n) => c.GetProperty(n).EnumerateArray().Select(x => x.GetInt32()).ToArray();
			return (Lista("duenoAntes"), Lista("territorioDespues"), Lista("finanzas"));
		}

		public static int[] Radar(bool apunta) => Raiz().GetProperty("radar").GetProperty(apunta ? "apunta" : "noApunta").EnumerateArray().Select(x => x.GetInt32()).ToArray();

		/// <summary>La fila de producción del edificio como la anota el exe: "id:pila;variables;encargo;cuenta;+0x33;frontera".</summary>
		public static string Produccion(Unidades.Edificio e) =>
			$"{e.Id}:{string.Join("/", e.Trabajos.Pila())};{string.Join("/", e.Trabajos.Variables().Select(v => $"{v.Clave}={v.Valor}"))};{e.Encargo};{e.Cantidad};{e.Banderas33};{e.Frontera}";

		public static string Partes(Unidades.Edificio e) => string.Join(";", e.Partes.Select(x => $"{x.Tipo} {x.Sprite} {x.X} {x.Y} {x.Espera} {x.Restantes} {x.Banderas}"));

		/// <summary>Compara las partes de los edificios de `tipo` (los que cumplan `filtro`) con las del exe y exige que el escenario los tenga.</summary>
		public static void ComparaPartes(int tipo, Func<Fila, bool> filtro = null)
		{
			var p = Partida04.CargarDelArchivo();
			var filas = Edificios().Where(f => f.Tipo == tipo && (filtro?.Invoke(f) ?? true)).ToArray();
			Assert.NotEmpty(filas);
			foreach (var f in filas)
				Assert.True(f.Partes == Partes(p.EdificiosPorId[f.Id]), $"edificio {f.Id} (tipo {tipo}, variante {f.Variante}): exe «{f.Partes}» · motor «{Partes(p.EdificiosPorId[f.Id])}»");
		}
	}
}
