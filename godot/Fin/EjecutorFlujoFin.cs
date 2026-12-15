using System;
using System.Collections.Generic;
using Godot;

namespace OpenArsenal.Godot.Fin;

/// <summary>Ejecuta los pasos codificados de <c>Logica.Puntuacion.FlujoFin</c> (lo que cada función del flujo del fin y de los diálogos del menú
/// agenda o llama, en orden: FUN_00465757, FUN_0046542b, FUN_0040872d, FUN_004410fc, FUN_004410d8…): cada código se asocia a la pantalla o acción de
/// Godot que ya hace ese efecto y los pasos de una función se corren en el orden en que la función los da. Un paso sin acción asociada se avisa
/// (no se salta en silencio).</summary>
public sealed class EjecutorFlujoFin
{
	readonly Dictionary<int, Action> acciones = new();

	/// <summary>Cada ejecución, «origen → [pasos]», en orden.</summary>
	public readonly List<string> Registro = new();

	public EjecutorFlujoFin Paso(int codigo, Action accion)
	{
		acciones[codigo] = accion;
		return this;
	}

	/// <summary>Corre los pasos que dio <paramref name="origen"/> (el nombre de la función del exe) en su orden.</summary>
	public void Ejecutar(string origen, IReadOnlyList<int> pasos)
	{
		Registro.Add($"{origen} → [{string.Join(",", pasos)}]");
		if (pasos.Count > 0) GD.Print($"[flujo-fin] {Registro[^1]}");   // las teclas sin efecto (lista vacía) no llenan el log
		foreach (var p in pasos)
		{
			if (acciones.TryGetValue(p, out var a))
				a();
			else
				GD.PrintErr($"[flujo-fin] {origen}: el paso {p} no tiene acción en esta pantalla");
		}
	}
}
