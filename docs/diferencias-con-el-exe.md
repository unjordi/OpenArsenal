# Diferencias deliberadas del remake con el exe

Cada entrada: qué hace el programa original («exe»), qué hace OpenArsenal («remake») y por qué.

## Intro y menús: escalados a la ventana, no 640 × 480 fijos

- **Exe:** la intro y los menús se pintan siempre a 640 × 480 (el modo de vídeo de los menús, `AnchoPantalla`/`AltoPantalla` = 0x280 × 0x1e0).
- **Remake:** las pantallas previas a la partida conservan la geometría del exe (640 × 480) y se escalan hasta caber enteras en la ventana, con la misma escala en los dos ejes (fraccionaria) y centradas; lo que sobra en el eje largo queda negro. El periscopio del menú principal (los cilindros 0x80 y 0x81) va pegado arriba a la izquierda de la ventana. El cursor recorre toda la ventana (sus coordenadas en el exe salen de 0…639 × 0…479 fuera del panel, sin efecto sobre los botones). La ventana no cambia de tamaño entre los menús y la partida.
- **Por qué:** decisión del proyecto: jugar en ventana o en un monitor grande sin el cursor encerrado en un 4:3; el fondo escalado con franjas negras y el periscopio arriba a la izquierda.

## Aviso de versión nueva en el menú principal

- **Exe:** no tiene.
- **Remake:** al abrir se pregunta a GitHub cuál es la última versión publicada; si es posterior, el menú en reposo lo dice con el cuadro de pregunta del exe (`OkPanel`) y, con «yes», la baja con su avance, la instala y vuelve a abrir (`AvisoActualizacion`, `Actualizador`). Con «no» no vuelve a preguntar por ella ese día. Nunca durante una partida.
- **Por qué:** los arreglos llegan sin reinstalar a mano.

## Custom Game sin red: On-Line Game y Network Game inactivos

- **Exe:** los dos botones abren la sesión de red (FUN_00441c3f → FUN_00450a38, FUN_00441c2a → FUN_0045068c); sin conexiones de DirectPlay vuelve solo al menú principal.
- **Remake:** mientras el juego no tiene red (versión 0.3), los dos botones quedan inactivos con el estado 0x10 del exe (texto gris, el ratón no los toca, su palanca tampoco): `IMenuCilindros.SinRed`. En la 0.3 esa señal detectará si hay salida a internet.
- **Por qué:** decisión del proyecto.

## 1. Pantalla, ventana y vídeo

### Full HD por omisión y píxel 1×1
- **Exe:** arranca en 640 × 480 si no hay `arsenal2.cfg`; el mapa se dibuja un píxel del juego por píxel de pantalla.
- **Remake:** sin configuración, la partida arranca en 1920 × 1080 (`ConfiguracionJuego`); si el modo no cabe en la pantalla, el mayor que quepa (`Principal.cs`; el exe cae a 640 × 480). La cámara de la partida es 1×1 (`--zoom n` lo cambia).
- **Por qué:** decisión del proyecto.

### Display Size: la lista de modos y la resolución interna
- **Exe:** los modos salen del callback de `EnumDisplayModes` (FUN_0047a3de) y elegir uno cambia el modo del monitor (FUN_0047aef9).
- **Remake:** los modos salen del sistema como en el exe (`ModosSistema`: EnumDisplaySettingsW, CoreGraphics o xrandr; sin ellos, los estándar), de al menos 640 × 480, y solo entran los que caben: en ventana, la ventana del modo con su barra de título dentro del área útil de su pantalla; a pantalla completa, la pantalla entera (`ModosVideo.Lista`, en píxeles físicos aunque Godot mida en otra escala). Elegir uno fija la resolución interna; la ventana conserva el tamaño que le dé el jugador y la imagen se escala para llenarla; solo al arrancar toma el tamaño del modo.
- **Por qué:** se juega en ventana (decisión del proyecto), así que un modo que no cabe dejaría la ventana fuera de la pantalla.

### Full Screen: pantalla completa o ventana
- **Exe:** siempre corre a pantalla completa (cambia el modo del monitor).
- **Remake:** al principio de la lista de Display Size, el renglón «Full Screen» alterna pantalla completa (la imagen del modo escalada al monitor, el ratón encerrado como en el exe) y ventana (del tamaño del modo); se guarda en `user://remake.cfg` (`[video] pantalla_completa`, falso por omisión) y se aplica al arrancar.
- **Por qué:** decisión del proyecto.

### Interfaz a 2×2 con el mapa a 1×1
- **Exe:** HUD, minimapa, carpetas y cuaderno se dibujan a 1× junto con el mapa.
- **Remake:** la interfaz de la partida se dibuja a `ModosVideo.EscalaUi` (2 por omisión; `[interfaz] escala` de `user://remake.cfg`, `--escala-ui n`; el editor a 1×) con la pantalla lógica = modo / escala; el ratón de los widgets se divide entre la escala; el mapa y la selección sobre el mapa siguen a 1×.
- **Por qué:** decisión del proyecto: en Full HD con el píxel 1×1 la interfaz queda diminuta; un zoom del mapa más fino queda para después.

### Jugar en ventana: puntero libre y desplazamiento al salir por un borde
- **Exe:** solo corre a pantalla completa; el ratón queda encerrado y oculto, y el borde de la pantalla (FUN_0041ea1a: x ≥ ancho − 2) desplaza la vista.
- **Remake:** en pantalla completa igual que el exe. En ventana el puntero sale libre (cursor transparente solo sobre el juego, que dibuja el suyo: `ModosVideo.Raton`, `InterfazPartida.ModoRaton`); al sacar el puntero de la ventana la vista deja de desplazarse (el borde solo desplaza con el puntero dentro). Con el ratón confinado, lo que queda a menos de 4 px del borde derecho o del de abajo cuenta como el último píxel (macOS no deja llegar a las últimas columnas: medido 2556 de 2560).
- **Por qué:** decisión del proyecto; el exe nunca corría en ventana. El margen de 4 px es inevitable (macOS).

### Profundidad de color: Godot pinta a color y un filtro la reproduce
- **Exe:** pinta en la profundidad elegida (256, 65 536, 24 o 32 bits) y elige entre las disponibles con una prueba de color de 200 cuadros por profundidad (FUN_00421bb1, FUN_00421d34, desde FUN_00409333).
- **Remake:** los tres radares (DAT_004c9178/80/88) salen siempre disponibles; se pinta a color y `FiltroProfundidad` recorta o cuantiza al color más cercano de la paleta (64 niveles por canal) o a 5-6-5. Los sprites se quedan en 24 bits (no hay conversión de color del exe).
- **Por qué:** inevitable (Godot) y decisión del proyecto: los selectores de profundidad debían hacer lo que el exe.

### Captura de pantalla (Ctrl + F1)
- **Exe:** vuelca la pantalla ya en la profundidad del modo (FUN_0045cc0d, FUN_0045c8ed).
- **Remake:** el rótulo se dibuja un cuadro y al siguiente se vuelca el viewport cuantizado al color más cercano de gamepal (`CapturaPantalla`).
- **Por qué:** inevitable (el dibujo es de Godot; el volcado no es síncrono).

### Retratos escalados
- **Exe:** los retratos salen de bancos pre-escalados (personae25/34/50) y lo demás se escala al dibujar (FUN_0046cbf2 y variantes).
- **Remake:** se escala la textura (vecino más cercano) recortada al recorte vigente (`PintorGodot`).
- **Por qué:** inevitable (Godot).

### La raíz de la interfaz y el menú
- **Exe:** la raíz de la interfaz es el panel del menú (FUN_004427d3 → FUN_0047da94: DAT_004d6764 = el panel 0x2a) y la vslot 0x140 de la raíz marca a sus hijos, no a sí misma.
- **Remake:** el menú es un hijo de la raíz y el marcado lo salta (`Win.Persiste`).
- **Por qué:** inevitable (estructura de los widgets en C#).

### Menú del recuadro de selección sin ventana enfocada
- **Exe:** con 0x73 no mira si hay una ventana enfocada (`Seleccion/Menu.cs`).
- **Remake:** sin enfocada no hay título.
- **Por qué:** sin ventana enfocada el exe leería un puntero nulo; el remake no pinta título.

### Cuadro de espera con el argumento explícito
- **Exe:** `OkPanel.Espera` lee su tercer argumento de la pila aunque los llamadores pasan dos (FUN_004752eb); vale lo que el llamador tenga ahí.
- **Remake:** el argumento es explícito (`Mensaje.Espera`).
- **Por qué:** inevitable (pila indefinida en el exe).

### Rótulo de arranque con el ritmo de la pantalla
- **Exe:** cada paso del arranque (carga de bancos, escenarios) deja su texto en verde mientras corre (FUN_0040119d).
- **Remake:** el arranque real lo hace Godot antes; la pantalla repite las líneas con su ritmo (una por cuadro; el ritmo de la lista del exe no está medido), bajando de 10 en 10 desde y = 0x14 (`FlujoJuego.PasosArranque`).
- **Por qué:** inevitable (el trabajo de cada paso ya está hecho cuando se muestra) y ritmo sin medir.

## 2. Partidas guardadas, escenarios y archivos

### Partidas sueltas y planas, sin el .far ni el tope de 50
- **Exe:** guardar empaqueta la partida como registro (FUN_004028c6) y la integra a `arsenal2.far` (FUN_00402e67, FUN_004036f4), recorta a 50 .agf (FUN_00403763) y limpia el .far (FUN_00402b23); Load Game lista el .far; al arrancar los empaquetados toman el nombre de su cabecera (FUN_00403674).
- **Remake:** Guardar y MAKE GAME escriben cada `.gam`/`.map` plano en `user://partidas`; Load Game lista esa carpeta y lee (sin escribir) el `arsenal2.far` del jugador; al arrancar, los archivos sueltos toman el nombre de su cabecera (`PartidasGuardadas.AlArrancar`). `IntegrarAlFar` y la rama `0x00402e67` del editor no hacen nada.
- **Por qué:** decisión del proyecto: si dejas caer un archivo de partida en la carpeta, al abrir el juego aparece en Load Game; sin el tope de 50. Criterio: fiel al juego, no a sus mecanismos de empaquetado.

### Escenarios desbloqueados en la carpeta del jugador
- **Exe:** al ganar un escenario de campaña copia «<nombre>.agf» dentro de `arsenal2.adf` (FUN_00402756) y Play → New Game lo lista.
- **Remake:** la copia va a la carpeta de escenarios del jugador (`EscenariosDesbloqueados`, paso 14 de `FinDePartida`), no al .adf.
- **Por qué:** el .adf del jugador es de solo lectura para el remake (mismo criterio que las partidas sueltas).

### Game Editor abre el selector de escenarios, no el generador
- **Exe:** FUN_00441c5d abre el generador de mapas (FUN_0043b1d9) y luego el editor.
- **Remake:** abre el selector con los escenarios originales (.agf) para editar uno; MAKE GAME escribe `nombre.map` suelto.
- **Por qué:** decisión del proyecto.

### Configuración y perfil: formato propio
- **Exe:** al purgar citaciones escribe cada línea con «%s %s %i %s», cuyo segundo argumento da FUN_004717a0 con los segundos de la citación (FUN_00471fd5, FUN_0045cfe8).
- **Remake:** escribe «jugador, segundos, puntos, ciudad» (`PerfilesJuego.Purgar`). `arsenal2.cfg` se lee y se escribe como el exe; `user://remake.cfg` ([interfaz] escala, [pruebas]) lo reemplaza para lo que el exe no tiene (ganchos de prueba en `BanderasPruebas.cs`, nunca por línea de comandos ni por variables de entorno).
- **Por qué:** inevitable (formato de texto del exe sin consumidor externo) y decisión del proyecto.

### Música de la rocola: solo alexel, leída del .adf del jugador
- **Exe:** la rocola toca las pistas del .adf (registros «00n alexel.mp3» y arsen2mp3_00n.adu), más las de Carcariass.
- **Remake:** solo las de alexel (000–003) que traiga el .adf del jugador (la V2.0D trae 001–003); nunca de archivos sueltos, del repo ni del instalador; las de Carcariass (004–006) no suenan; la carpeta de música del jugador se queda. Las pistas de audio del CD de la V1 (cd-track02…11) entran a la rocola desde la copia del jugador (BIN/CUE).
- **Por qué:** decisión del proyecto: no meter música de la que no se sabe la licencia.

## 3. Azar, aritmética y tiempo

### El azar al cargar
- **Exe:** el `rand()` del CRT trae un estado previo al cargar y la partida lo siembra después (FUN_0044f3be).
- **Remake:** al cargar se siembra con 0 (`Partida.Azar`); ese azar previo es el sembrado con 0 y las bolsas de nombres parten completas aunque las bases vengan de una partida anterior (`RestaurarBolsas`).
- **Por qué:** inevitable: el estado previo del CRT no es reproducible.

### Efectos del dibujo con su propio rand()
- **Exe:** los efectos que crea el dibujo (humo de edificios incendiados, escape del jet) usan el mismo `rand()` que la lógica y solo se crean con lo que se ve; el estado del juego dependería de la cámara y de los cuadros por tick.
- **Remake:** la presentación usa su propia instancia del `rand()` del CRT y su propia lista de efectos; el Motor no depende de la vista.
- **Por qué:** la partida no puede depender de la cámara.

### Trigonometría y precisión
- **Exe:** `b` de `RotarPorRumbo` con la precisión extendida de la x87; el seno y el coseno parten de tablas ×10 que FUN_00471c7f reescribe al arrancar.
- **Remake:** `double` (la prueba diferencial lo compara) y las tablas reescritas igual.
- **Por qué:** inevitable (aritmética).

### Mundo toroidal: una sola envoltura por eje
- **Exe:** suma o resta el ancho una sola vez (`FUN_00430e46`, `FUN_00430f08`).
- **Remake:** el módulo (igual dentro de ±1 mundo, que es lo que el exe pide) en `Mundo.Celda`.
- **Por qué:** inevitable (equivalente en el rango que el exe usa).

### La lógica pura no envuelve el mundo
- **Exe:** FUN_00467005 (el frente de un muelle) y FUN_00419d9b (el punto en un círculo) envuelven la celda resultante con FUN_0043111c / FUN_00431140.
- **Remake:** `Muelle.Frente`, `TrabajosCombate.PuntoEnCirculo` y `Reunion` devuelven la celda sin envolver; cada llamador del Motor envuelve con `Mundo.Envolver` (`Ferry.Frente`, `SitiosEdificio.FrenteDeMuelle`, `Partida.Muelle`, `Estacionado`, `Avion`, `Unidad` en sus dos usos); `RestaurarZonaMina` envuelve por el acceso del mapa (`MapaMundo`). Leído contra el decompilado: coincide con el exe, que envuelve una sola vez por eje.
- **Por qué:** `logica/` es C# puro sin mundo; el mundo toroidal vive en el Motor. No es una diferencia observable.

### Divisiones entre cero y memoria indefinida
- **Exe:** con el blanco a la velocidad del proyectil divide entre 0 (idiv en 0x406a91) y el juego se cae; con un archivo de menos de 0x300 bytes lee antes del búfer; con un registro suelto más corto que su cabecera, memcpy de tamaño negativo; `CleanAdf` usa un malloc sin limpiar; los textos de entrada de partida y su cadena sin cero siguen por la pila; un avión sin elegido escribe en +0x68 una variable local sin inicializar; el color +0x1d del proyectil no lo escribe nadie (memoria de `operator_new`).
- **Remake:** sin adelanto (`CombateAereo.Punteria`, `Partida`), error con `[Tag]` claro (`Sprites`, `ArchivoAdf`, `Adf`), búfer en ceros, textos en 0 y cadena cortada (`EntradaPartida`), `Punto68` queda con lo que dejó la última puntería (`Avion`, y el arnés), color 0 (`Proyectiles`).
- **Por qué:** inevitable (comportamiento indefinido o caída del exe); el remake no reproduce la caída.

### Compresión de registros
- **Exe:** comprime con su zlib 1.1.3 (FUN_004018a4).
- **Remake:** el zlib de .NET: los bytes comprimidos pueden diferir, lo descomprimido es igual (`ArchivoAdf.Registro`).
- **Por qué:** inevitable.

### Insertar al frente en el libro de carrera
- **Exe:** `Carrera.Anotar` inserta al frente, sin ordenar como FUN_0045d667.
- **Remake:** igual (conservado): no es una diferencia, solo estaba anotado.

### La opción DAT_004ca120 & 8
- **Exe:** `PantallaFin.CuentaComoGanador` descarta la victoria del jugador local con esa opción.
- **Remake:** su significado no está identificado; el remake no la tiene (= false).
- **Por qué:** sin identificar.

## 4. Sonido

### Mezcla al tamaño del marco libre del generador
- **Exe:** mezcla al tamaño del búfer de DirectSound que se liberó y solo en los cuadros con animación (DAT_004d4b6c) (FUN_0046b965 → FUN_0046b661; FUN_0046b829).
- **Remake:** la salida pide lo que le falta en cada cuadro, al tamaño de los marcos libres del generador (`Altavoz`, `Mezclador.Cuadro`); la espera de un canal cuenta bloques.
- **Por qué:** inevitable (Godot en lugar de DirectSound).

### Sin vista ni mezclador en el Motor
- **Exe:** la cercanía de una celda a la vista del jugador local (FUN_0047affc) y el enfriamiento de las voces (DAT_004c8e7a) salen de la vista y el mezclador.
- **Remake:** el Motor no tiene vista; sin `CercaniaVista` vale 0 (como el exe con DAT_004d6700 < 2) y la presentación pone la suya (`CanalSonidos.Vista`).
- **Por qué:** el Motor es headless.

### Canales del mezclador
- **Exe:** vacía nueve entradas de 0x2c bytes desde DAT_004d44b0.
- **Remake:** no modela la novena (DAT_004d4610), como `Mezclador.Desvanecer`.
- **Por qué:** sin medir; la novena entrada no se usa en el remake.

### Avisos que se callan a la vista, con la medida de la pantalla original
- **Exe:** FUN_00442f90 calla un aviso («Housing complete», «Truck available», «Tank lost»…) si su celda está cerca del centro de la vista, medido contra la mitad de sus columnas (FUN_0047affc).
- **Remake:** la distancia se mide con las 26 columnas de la pantalla de 640 px (`CanalSonidos.ColumnasAvisos`), sea cual sea el tamaño de la ventana.
- **Por qué:** con una ventana grande casi todo el mapa cuenta como a la vista y los avisos no se dirían nunca.

### Rocola: los discos de «Browse hard disk»
- **Exe:** lista las unidades de Windows.
- **Remake:** en Windows, sus unidades; en macOS y Linux `C:` es la carpeta personal y `D:` la raíz (`DiscosRocola`).
- **Por qué:** macOS y Linux no tienen letras de unidad.

## 5. Partida y vista

### Ritmo de los paneles y esperas de los menús
- **Exe:** todo lo que se desliza (carpetas, cilindros, listas, cámara en el borde) avanza a 25 pasos por segundo, igual en los menús que en la partida.
- **Remake:** 60 pasos por segundo fijos en las dos partes (`PulsoFijo.Paneles`) y las esperas de los menús al doble de rápido. Las animaciones del mapa siguen a 25.
- **Por qué:** decisión del proyecto.

### Teclado numérico en el panel de cantidades
- **Exe:** el teclado numérico siempre elige grupo.
- **Remake:** con el panel 1–9 de un edificio abierto elige la cantidad; sin él, el grupo.
- **Por qué:** decisión del proyecto.

### Selección en paquetes
- **Exe:** parte la selección en paquetes por el tamaño del búfer de red.
- **Remake:** va completa en uno y se ejecuta en el acto (`InterfazPartida.Seleccion.Ordenes`).
- **Por qué:** sin red en la 0.2 (la red es la 0.3).

### Rampa del portaaviones y del transporte
- **Exe:** con los rumbos 0/4/8/12 toma la dirección del objeto como cuadro de la rampa.
- **Remake:** sin rampa (la rampa solo se abre alineada) en `VistaUnidad`; `Alcance.BasePortaaviones` recibe direcciones del exe: quien llama decide qué pasar.
- **Por qué:** el exe toma ahí un valor que no es un cuadro de la rampa; el remake no lo arrastra.

### Reloj de la partida y pulso de la interfaz
- **Exe:** el reloj (horas, minutos, segundos) lo cuenta el reloj de cuadros (DAT_004c9130…); `DAT_004d4b60` es el pulso del reloj de la interfaz.
- **Remake:** el reloj sale de los ticks; el pulso es siempre verdadero y la partida sigue al callar el sonido (`PantallaDePartida`, `InterfazPartida.Guardar`).
- **Por qué:** el reloj sale de los ticks de la partida.

### Reloj de la interfaz sin milisegundos perdidos (partida, pausa, guardar y fin)
- **Exe:** el marcapasos (FUN_004718e2) tira en cada vuelta los milisegundos que no llegan a una centésima; como da una vuelta por centésima, casi no pierde.
- **Remake:** `RelojInterfaz` le da el reloj en múltiplos de 10 ms, así que a 60 cuadros por segundo tampoco pierde. Los menús (`Juego`) conservan el reloj que sí pierde y el doble de centésimas.
- **Por qué:** Godot da una vuelta por cuadro de pantalla; con el reloj tal cual se perderían 6,7 de cada 16,7 ms y los parpadeos irían a 60 % de su velocidad.

### Atraso de la partida: a lo más una décima de segundo
- **Exe:** corre a lo más un tick por vuelta; tras un tirón (otra aplicación, el disco) sigue donde iba.
- **Remake:** recupera hasta 0,1 s, o un tick si el tick es más largo (`Principal`).
- **Por qué:** Godot da menos vueltas por segundo que el exe; sin recuperar nada, la partida iría lenta en un equipo modesto.

### El número de versión del menú
- **Exe:** muestra su versión, «v2.D» (también junto al jugador en la sala).
- **Remake:** `v2.ÉPICA.BUILD` con la letra de la copia del jugador: v2.2.1D con los datos de la V2.0D, v2.2.1H con los de la V2.0H, sin letra si la huella del .adf no se conoce (`VersionJuego`). Es la versión de OpenArsenal (0.2.1) puesta como la siguiente del original; las dos van al registro.
- **Por qué:** decisión del proyecto: un reporte dice con qué build y con qué datos se vio el bug.

### Teclas: el carácter de la distribución del jugador
- **Exe:** traduce el código de la tecla con su propia tabla.
- **Remake:** en los textos y en los signos vale el carácter que da la distribución del teclado (`TeclasGodot`); letras, dígitos y teclas de función, por su código.
- **Por qué:** con un teclado en español la tabla del exe daría otros signos.

### Caída del avión
- **Exe:** el resto del tick de un avión que cae solo lo toca a él, que la cola saca del juego en ese mismo tick.
- **Remake:** no se modela (`Partida.TickCayendo`).
- **Por qué:** sin efecto visible.

### Perspectiva del mapa (PutMap/PutFog, «Deep View») conservada
- **Exe:** en la V2.0D es inalcanzable (FUN_00474e57 pone DAT_004d673c = 0 antes de preguntarlo; FUN_00409674 apaga el bit 0x10 al arrancar).
- **Remake:** `Perspectiva` y `CapaPerspectiva` quedan portadas y medidas aunque la V2.0D no las alcance.
- **Por qué:** decisión del proyecto.

