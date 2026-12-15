using System.Collections.Generic;

namespace OpenArsenal.Importador
{
	/// <summary>Las versiones del arsenal2.adf que el importador reconoce por su huella y lo medido entre ellas (D contra H, 2026-12-09): los bancos
	/// de sprites conservan su numeración (mismo orden y mismas dimensiones en los frames comunes; cambia el dibujo de algunos) y la H añade
	/// frames AL FINAL (menus01: 4; terrenos: 12) y textos al final de messages.eng. Por eso el remake, que numera como la D, lee cualquier versión
	/// por índice sin traducir. Una versión sin huella conocida (p. ej. la final) se acepta si pasa la validación estructural de
	/// <see cref="Origen.Verificar"/>.</summary>
	public static class Versiones
	{
		public static readonly IReadOnlyDictionary<string, string> PorHuella = new Dictionary<string, string>
		{
			["aa0e942e0aecf382883f6cef19ec215da03eca2bd21488e257e8d96943f8319a"] = "V2.0D",
			["9ce07ebc344033e944ce090b2aa4b11ab3e9006fc9f155d396dd012e422bae06"] = "V2.0H",
		};

		/// <summary>Frames que el remake espera de cada banco (los de la D): una versión con menos no sirve; con más, los de más van al final y no se usan.</summary>
		public static readonly IReadOnlyDictionary<string, int> FramesMinimos = new Dictionary<string, int>
		{
			["sprites.rgb"] = 5847, ["sprites01.rgb"] = 5, ["mouse.rgb"] = 373, ["mouse01.rgb"] = 16, ["menus.rgb"] = 282, ["menus01.rgb"] = 7,
			["medals.rgb"] = 90, ["personae.rgb"] = 69, ["intro.rgb"] = 18, ["0_irland.rgb"] = 136, ["1_winter.rgb"] = 136, ["2_sahara.rgb"] = 136,
		};

		/// <summary>Bancos que una versión puede no traer (el remake los omite).</summary>
		public static readonly string[] Opcionales = { "sprites01.rgb", "mouse01.rgb", "menus01.rgb" };

		/// <summary>«D» para la V2.0D, «H» para la V2.0H; vacía si la huella no se conoce.</summary>
		public static string Letra(string sha256) => Nombre(sha256) is { } n ? n["V2.0".Length..] : "";

		/// <summary>El nombre de la versión por su huella, o null si no se conoce.</summary>
		public static string Nombre(string sha256) => PorHuella.TryGetValue(sha256, out var n) ? n : null;
	}
}
