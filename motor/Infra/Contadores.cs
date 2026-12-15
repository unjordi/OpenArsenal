using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

namespace OpenArsenal.Motor.Infra
{
	/// <summary>Registro de diagnóstico de los contadores de frontera del Motor (<c>FronteraCombate</c>, <c>FronteraOrdenes</c>, …, unidades congeladas,
	/// edificios con <c>Frontera</c> ≠ 0): cada subida queda con el método y la línea que la causó. Apagado por omisión (sin costo); la sonda
	/// del Motor lo enciende con <c>CONTADORES=1</c> e imprime <see cref="Resumen"/>.</summary>
	public static class Contadores
	{
		public static bool Activo;
		static readonly Dictionary<(string Contador, string Origen), int> cuentas = new();

		/// <summary>Anota una subida de <paramref name="contador"/> con el llamador del setter (el primer marco fuera de la propiedad).</summary>
		public static void Sube(string contador)
		{
			if (Activo)
				Anotar(contador, "", new StackTrace(2, true).GetFrame(0));
		}

		/// <summary>Igual que <see cref="Sube"/> desde un delegado: el origen es quien llamó al delegado y <paramref name="detalle"/> dice qué pidió.</summary>
		public static void SubeDe(string contador, string detalle)
		{
			if (Activo)
				Anotar(contador, detalle, new StackTrace(2, true).GetFrame(0));
		}

		static void Anotar(string contador, string detalle, StackFrame marco)
		{
			var metodo = marco?.GetMethod();
			var origen = marco == null ? "?" : $"{System.IO.Path.GetFileName(marco.GetFileName())}:{marco.GetFileLineNumber()} {metodo?.DeclaringType?.Name}.{metodo?.Name}" + (detalle == "" ? "" : " " + detalle);
			cuentas[(contador, origen)] = cuentas.GetValueOrDefault((contador, origen)) + 1;
		}

		public static void Reiniciar() => cuentas.Clear();

		/// <summary>Una línea por (contador, origen): «contador · valor · archivo:línea Clase.Método», ordenadas por contador y origen.</summary>
		public static IEnumerable<string> Resumen() =>
			cuentas.OrderBy(k => k.Key.Contador, System.StringComparer.Ordinal).ThenBy(k => k.Key.Origen, System.StringComparer.Ordinal)
				.Select(k => $"{k.Key.Contador} · {k.Value} · {k.Key.Origen}");
	}
}
