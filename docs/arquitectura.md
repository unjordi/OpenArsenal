# Arquitectura

Las dependencias van solo hacia abajo:

```
godot/  ──►  presentacion/  ──►  motor/  ──►  logica/
  └────────►  importador/   ──►  motor/
```

| Carpeta | Qué contiene | Qué no puede hacer |
|---|---|---|
| `logica/` | Las reglas como C# puro: economía, producción, experiencia, combate, IA, diplomacia, terreno. El azar entra por `IAzar`. | Depender de nada de arriba; leer archivos, el reloj o la plataforma. |
| `motor/` | La partida: objetos (`Unidades/`), `Partida` (tick y órdenes), mundo toroidal, rutas, archivos del juego, generador y editor. Corre sin ventana. | Saber de Godot, de pantallas o de entrada. |
| `presentacion/` | Lo numérico de la interfaz: widgets, selección, vista, sonido. Calcula rectángulos, estados y orden de dibujo. | Depender de Godot. |
| `godot/` | Dibuja lo que calcula `presentacion/`, suena, lee la entrada y arma las pantallas (`Juego/FlujoJuego.cs`). | Reglas del juego: van abajo. |
| `importador/` | Convierte el `arsenal2.adf` del jugador a lo que lee el juego. | — |
| `*-pruebas/` | La suite xUnit de cada proyecto. | — |
| `herramientas/` | Exportar, armar y probar los instaladores. | — |

## Por dónde empezar
- **Una regla del juego** (cuánto cuesta, cuánto daña, cuándo se rinde la IA): `logica/`.
- **Algo que pasa en la partida** (una unidad no obedece, un edificio no termina): `motor/Partida*.cs` y `motor/Unidades/`.
- **Algo que se ve mal o no responde al clic:** la lógica del widget en `presentacion/`; quién lo dibuja y le pasa el ratón, en `godot/Vista/`.
- **Al abrir o importar:** `godot/Instalacion/` e `importador/`.

## Las referencias `FUN_…`, `DAT_…` y vslot
Señalan la función, el dato o el método virtual del programa original (V2.0D) cuyo comportamiento se reproduce. Sirven para saber contra qué se comparó cada pieza.

## Al arreglar un bug
Además de la función, mira su unión: quién la llama y cuándo, con qué datos, y quién se entera del resultado. Muchos bugs están ahí y no en la función.
