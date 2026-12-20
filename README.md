# CubeWorld — guía del proyecto

Juego de construcción con cubos inspirado en Unrailed. Todo el juego está programado en C#
y **se monta solo al pulsar Play**: no hay que colocar nada a mano en el editor de Unity.

---

## 1. Cómo abrirlo y jugar (primera vez)

1. Abre **Unity Hub**.
2. Pestaña **Projects** → botón **Add** (arriba a la derecha) → **Add project from disk**.
3. Elige la carpeta `Documentos\CubeWorld` (la que contiene este README y la carpeta `Assets`).
4. Si Unity Hub pregunta por la versión del editor, elige la que tengas instalada (Unity 6 o 2022/2023 sirven).
   Pulsa sobre el proyecto para abrirlo. La primera vez tarda unos minutos: Unity crea sus carpetas internas
   (`Library`, `ProjectSettings`, `Packages`...).
5. Cuando se abra, pulsa el botón **▶ Play** (arriba, en el centro). Ya estás jugando.
6. Para parar, vuelve a pulsar **▶**.
   ⚠️ Todo lo que cambies en el editor *mientras está en Play* se pierde al parar. Es normal en Unity.

Recomendado: menú **File → Save As...** y guarda la escena como `Assets/Scenes/Main.unity`
para que Unity no te pregunte cada vez.

### Controles

| Acción | Tecla / ratón |
|---|---|
| Moverse | WASD o flechas (velocidad ajustable en el engranaje) |
| Saltar | Barra espaciadora |
| Modo borde (no caerse de los cubos) | **C** para activar/desactivar. También se desactiva al saltar |
| Coger lo que tira la fuente (cubo o rail, 50 % cada uno) | Clic sobre él, o **E** estando cerca. El cubo blanco va a la mano; los rails (y todo lo que no sea cubo normal) van **directos al inventario** y la fuente suelta el siguiente |
| Poner un rail | Igual que un cubo, pero solo sobre el suelo o **encima** de un cubo. Se orienta hacia donde mira el personaje: al apuntar se ve un rail semitransparente (verde/rojo) con la dirección en la que quedará. Se puede pisar |
| Poner el cubo de la mano | Clic sobre la cara de un cubo o sobre la plataforma. Vista previa **verde** = se puede; **roja** = no (fuera de rango, pegado a la fuente...) |
| Destruir un cubo | Con la mano vacía, clic sobre un cubo de tu radio → **Destruir cubo** (si van a caer más de 20, te avisa antes) |
| Abrir / cerrar el inventario | **Q** o clic en el icono de la mochila (abajo en el centro) |
| Usar un objeto del inventario | Abrir el inventario y **hacer clic** en el objeto |
| Guardar en el inventario lo que llevas | Inventario → **Guardar lo que llevo en la mano** |
| Guardar partida | **E** (o clic) en el tótem dorado junto a la fuente |
| Comprar colores | Acércate a la tienda (a 1 cubo o menos) y pulsa **E** → elige la categoría → clic en un color para verlo en grande → **Comprar**. Mientras compras no te puedes mover; cierra con la **X** o Esc |
| Colorear un cubo | Clic en un cubo de tu radio → **Colorear cubo**. La paleta se queda abierta: clic en otro cubo y elige color. Se cierra con la **X** (o Esc) |
| Girar la cámara | **Clic derecho** mantenido + mover el ratón (siempre), o clic izquierdo **fuera de tu radio de 5 cubos** / en el vacío. Funciona mientras andas. Puede bajar casi al suelo para ver la parte de abajo de los cubos |
| Volver a la cámara normal | Tecla **R** |
| Zoom | Rueda del ratón |
| Ajustes (velocidad del personaje) | Botón del **engranaje** (abajo a la izquierda) |
| Ver los controles | Botón **i** (abajo a la izquierda, junto al engranaje) |
| Cerrar ventanas / cancelar | Esc |


---

## 2. Unity en 5 minutos (lo justo para entender este proyecto)

### Las ventanas del editor

- **Project** (abajo): los archivos del proyecto. Aquí verás `Assets/Scripts/...`.
- **Hierarchy** (izquierda): los objetos que existen *ahora mismo* en la escena.
  Con el juego en Play verás aparecer `CubeWorld (GameRoot)`, `Player`, `Fountain`, `SaveTotem`, etc.
- **Inspector** (derecha): al seleccionar un objeto, muestra sus *componentes* y sus valores.
- **Scene**: vista libre para mirar la escena (puedes moverte con clic derecho + WASD).
- **Game**: lo que ve el jugador.
- **Console** (pestaña junto a Project): mensajes y **errores**. Si algo no va, mira aquí primero.

### Los conceptos clave

- **GameObject**: cualquier "cosa" de la escena (el personaje, un cubo, la cámara). Por sí solo no hace nada.
- **Component**: piezas que se le pegan a un GameObject para darle comportamiento o aspecto
  (`Transform` = posición, `MeshRenderer` = dibujarlo, y **tus scripts**).
- **MonoBehaviour**: la clase de la que heredan los scripts que se pegan a GameObjects. Unity llama
  automáticamente a ciertos métodos si existen:
  - `Awake()` → al crearse (aquí se monta el juego, en `GameRoot`).
  - `Update()` → una vez por fotograma (movimiento, teclas).
  - `LateUpdate()` → después de todos los `Update` (la cámara, para seguir al personaje ya movido).
  - `OnGUI()` → para dibujar la interfaz (monedas, botones...).
  - `OnDestroy()` → al destruirse.
- **ScriptableObject**: archivo de datos editable desde el Inspector (aquí, `GameConfig`).
- **Clases normales de C#** (sin MonoBehaviour): para datos y lógica pura (el mundo, el inventario,
  las reglas). No aparecen en la Hierarchy, viven en memoria.

### ¿Dónde se edita el código?

Doble clic en cualquier `.cs` en la ventana **Project** lo abre en tu editor (Visual Studio o VS Code).
En Unity: **Edit → Preferences → External Tools → External Script Editor** para elegirlo.
Al guardar un `.cs`, vuelve a Unity: recompila solo (verás una ruedecita abajo a la derecha).

---

## 3. Estructura del proyecto

```
CubeWorld/
├── README.md                    ← este archivo
├── .gitignore                   ← por si usas Git (excluye Library/, Temp/...)
└── Assets/
    └── Scripts/
        ├── Core/                ← el "esqueleto"
        │   ├── GameBootstrap.cs   Crea el GameRoot al pulsar Play (en cualquier escena)
        │   ├── GameRoot.cs        ★ PUNTO DE ENTRADA: crea y conecta todos los sistemas en orden
        │   ├── GameContext.cs     Caja con las referencias a todos los sistemas
        │   ├── GameConfig.cs      Todos los números y colores ajustables
        │   └── GameEvents.cs      Avisos globales (cubo puesto, cubos destruidos, mensajes...)
        │
        ├── Voxels/              ← el mundo de cubos
        │   ├── BlockType.cs       Tipos de bloque (blanco, fuente, rail...) + catálogo BlockRegistry
        │   ├── BlockShapes.cs     Cómo se dibuja cada tipo: CubeShape, RailShape (futuro: modelos de Blender)
        │   ├── VoxelWorld.cs      DATOS: qué cubo hay en cada celda; destruir con derrumbe
        │   ├── StructuralIntegrity.cs  Qué cubos se caen al quitar uno
        │   ├── VoxelRaycaster.cs  Qué cubo/cara hay bajo el ratón
        │   ├── VoxelRenderer.cs   DIBUJO: crea/quita el objeto visual de cada cubo
        │   └── PlatformBuilder.cs La plataforma azul con la cuadrícula
        │
        ├── Building/            ← reglas para poner cubos
        │   ├── PlacementValidator.cs  Pasa una lista de reglas + mensajes de error
        │   └── PlacementRules.cs      Cada regla: dentro del mapa, celda libre, pegado,
        │                              zona reservada, radio de 5, no encima del jugador
        │
        ├── Characters/          ← el personaje
        │   ├── PlayerController.cs   Movimiento, colisiones, subir escalones, caer
        │   ├── PlayerInteraction.cs  Ratón y teclas de acción: poner, destruir, coger, inventario
        │   ├── CharacterModel.cs     Construye un muñeco de cubos (jugador, tendero, vista previa)
        │   ├── CharacterVisual.cs    Animación del muñeco del jugador al andar
        │   └── ReachZone.cs          Círculo azul del radio de alcance
        │
        ├── Progression/         ← progreso (preparado, aún sin misiones activas)
        │   ├── ProgressStats.cs   Contadores: cubos colocados, pintados, destruidos, monedas ganadas...
        │   ├── Stages.cs          Misiones, etapas, catálogo (ProgressionCatalog) y ProgressionManager
        │   └── Zones.cs           Zonas desbloqueables (p. ej. "magma")
        │
        ├── Painting/            ← colores
        │   └── ColorCatalog.cs       Colores de la tienda (ColorCatalog), comprados (ColorCollection)
        │
        ├── Structures/          ← objetos del mapa
        │   ├── IInteractable.cs      "Algo con lo que se puede interactuar" + lista global
        │   ├── Fountain.cs           La fuente roja (torre 5x1) y su zona reservada
        │   ├── FountainLootTable.cs  Qué cubo sale y con qué porcentaje
        │   ├── LooseCube.cs          El cubo suelto que cae de la fuente
        │   ├── SaveTotem.cs          El tótem de guardado
        │   └── Shop.cs               La tienda con su tendero
        │
        ├── Items/               ← lo que llevas
        │   ├── Inventory.cs       Inventario con límite por tipo (20 cubos blancos) + ItemSource
        │   └── PlayerHand.cs      El cubo que tienes en la mano
        │
        ├── Economy/
        │   └── Wallet.cs          Monedas de oro (Add, TrySpend para la futura tienda)
        │
        ├── Persistence/         ← guardar / cargar
        │   ├── SaveData.cs        Qué se guarda (formato JSON)
        │   ├── SaveSystem.cs      Escribe y lee el archivo de partida (solo desde el tótem)
        │   └── SettingsStore.cs   Ajustes del jugador (settings.json, se guardan solos)
        │
        ├── CameraSystem/
        │   ├── CameraRig.cs       Cámara estilo Unrailed, giro, reinicio (R), zoom
        │   └── OcclusionFader.cs  Vuelve transparente lo que tapa al personaje (tejados, paredes)
        │
        ├── UI/
        │   ├── HudGUI.cs          Interfaz: monedas, mano, inventario, botones, ayuda, menú contextual
        │   ├── HudGUI.Windows.cs  Ventanas grandes: tienda + vista previa, paleta Colorear, confirmación
        │   ├── ColorPreviewStage.cs  Mini escena escondida que "fotografía" el personaje + 3x3 cubos
        │   ├── BlockIconRenderer.cs  Hace al arrancar una "foto" de cada tipo de bloque → iconos del inventario
        │   └── Minimap.cs         Minimapa: cubos cercanos, fuente (siempre visible) y personaje
        │
        ├── InputHandling/
        │   └── InputAdapter.cs    ÚNICO sitio que lee teclado/ratón (funciona con el Input antiguo y el nuevo)
        │
        ├── Rendering/
        │   ├── MaterialFactory.cs Crea materiales por código (Built-in o URP)
        │   ├── PrimitiveFactory.cs Atajos para crear piezas de cubos
        │   └── ScaleTween.cs      Animación de aparecer/desaparecer
        │
        └── Editor/
            └── CubeWorldMenu.cs   Menú "CubeWorld" en la barra de Unity (solo en el editor)
```

### Cómo encontrar cada cosa

| Quiero... | Mira en |
|---|---|
| Entender qué pasa al pulsar Play | `Core/GameRoot.cs` (método `Awake`) |
| Cambiar colores, radio, monedas, velocidad... | `Core/GameConfig.cs` (o el archivo GameConfig, ver §5) |
| **Color del suelo** | `Core/GameConfig.cs` → `platformColor` (se aplica en `Voxels/PlatformBuilder.cs`) |
| Luz de la escena (si los colores claros se ven blancos) | `Core/GameConfig.cs` → `sunIntensity` y `ambientLight` (se aplica en `GameRoot.SetupLighting`) |
| Colores verde/rojo de la vista previa | `Core/GameConfig.cs` → `previewValidColor` / `previewInvalidColor` |
| Cómo se pone un cubo | `Characters/PlayerInteraction.cs` → `HandlePlacement` / `PlaceHeldCube` |
| Por qué no me deja poner un cubo | `Building/PlacementRules.cs` |
| Cómo se destruye y se derrumba | `PlayerInteraction.DestroyCube` → `VoxelWorld.DestroyWithCollapse` → `StructuralIntegrity` |
| Cómo funciona la fuente | `Structures/Fountain.cs` |
| Qué sale de la fuente y con qué probabilidad | `GameRoot` (busca `FountainLootTable`) + `GameConfig.fountainWeightNormal/Rail`; lógica en `Structures/FountainLootTable.cs` |
| Ver a través de tejados/paredes | `CameraSystem/OcclusionFader.cs` (qué se atenúa) + `VoxelRenderer.SetFadedCells` (cómo) |
| Curvas de los rails | `Voxels/BlockShapes.cs` → `RailShape.ResolveVariant` (cuándo es curva) y `BuildCurve` (dibujo) |
| Añadir un tipo de bloque u objeto nuevo | `Voxels/BlockType.cs` (`BlockRegistry`) + su forma en `Voxels/BlockShapes.cs` (su icono de inventario se genera solo) |
| Misiones, etapas y zonas | `Progression/Stages.cs` → `ProgressionCatalog` (hay ejemplos comentados) |
| Cómo camina, sube escalones y cae | `Characters/PlayerController.cs` |
| El aspecto del personaje | `Characters/CharacterVisual.cs` |
| La cámara (seguir, girar, zoom) | `CameraSystem/CameraRig.cs`; quién decide si un clic gira: `PlayerInteraction.Update` |
| Qué se guarda y dónde | `Persistence/SaveSystem.cs` |
| Colores y categorías (añadir más, cambiar tonos) | `Painting/ColorCatalog.cs` (constructor de `ColorCatalog`: `AddCategory`, `AddFamily`); precio: `GameConfig.colorPrice` |
| La tienda (aspecto, tendero, posición, sólida, alcance de la E) | `Structures/Shop.cs` (`IsSolid`, `Reach`); posición: `GameConfig.shopOffsetFromFountain` |
| Ventana de la tienda y vista previa | `UI/HudGUI.Windows.cs` (`DrawShopWindow`) + `UI/ColorPreviewStage.cs` |
| Colorear cubos | `PlayerInteraction` (`SelectPaintTarget`, `PaintSelected`) + `HudGUI.Windows.cs` (`DrawPaintPalette`); el color de cada cubo se guarda en `VoxelWorld` (`SetPaint`) |
| Aviso al destruir muchos cubos | `PlayerInteraction.RequestDestroy`; umbral: `GameConfig.destroyWarningThreshold` |
| Menú de Ajustes | Datos: `Persistence/SettingsStore.cs`; ventana: `HudGUI.DrawSettings`; límites de velocidad: `GameConfig.playerSpeedMin/Max` |
| Cambiar teclas | `InputHandling/InputAdapter.cs` |
| El salto | `Characters/PlayerController.cs` (busca `Jump`) y `GameConfig.jumpSpeed` |
| El modo borde (tecla C) | `Characters/PlayerController.cs` → `EdgeGuard` y `HasGroundBelow`; agacharse: `CharacterVisual.cs`; aviso: `HudGUI.DrawEdgeGuardIndicator` |
| Minimapa (qué dibuja) | `UI/Minimap.cs`; tamaño y alcance: `GameConfig.minimapSize` / `minimapRadius`; dónde va en pantalla: `HudGUI.DrawMinimap` |
| Botón i, inventario | `UI/HudGUI.cs` (`DrawMinimap`, `DrawInfo`, `DrawInventoryWindow`) |

### Cómo fluye una acción (ejemplo: poner un cubo)

1. `PlayerInteraction.Update` lanza un rayo desde el ratón con `VoxelRaycaster` → sabe qué cara apuntas.
2. Calcula la celda de al lado y pregunta a `PlacementValidator` si se puede (todas las reglas).
3. Muestra la vista previa verde (o roja si no se puede).
4. Al hacer clic: `VoxelWorld.SetBlock(...)` guarda el dato → `VoxelRenderer` lo oye y dibuja el cubo.
5. `Wallet.Add(2)` y `GameEvents.RaiseCubePlaced(...)`.
6. `Fountain` escucha ese evento: si el cubo venía de la fuente, saca uno nuevo.

Esta separación **datos ↔ dibujo ↔ reglas ↔ eventos** es lo que hace el proyecto fácil de ampliar.

---

## 4. Decisiones que he tomado (revísalas)

- **Cuadrado = 3x3 cubos.** El cubo mide 1 unidad; un cuadrado mide 3x3. La plataforma tiene
  100x100 cuadrados = 300x300 cubos. La textura del suelo marca los cuadrados (líneas fuertes) y sus
  9 posiciones (líneas suaves). En tu texto ponía "9 cubos" y también "5 cubos"; he tomado 9 (3x3).
- **Radio de 5 cubos**: distancia desde los pies del personaje al centro del cubo. Con eso se cumple
  tu ejemplo: en una torre de 5 no llegas al 6º desde el suelo; con un cubo de escalón, sí.
- **Personaje**: unos 1,6 cubos de alto y algo menos de 1 de ancho (más "chiquito", como pediste).
  Cabe por huecos de 2 cubos de alto.
- **Lo que sostiene un cubo**: un grupo de cubos pegados se mantiene si alguno toca la plataforma.
  Si al destruir uno un grupo se queda sin contacto con el suelo, cae entero (tus dos ejemplos de torre
  funcionan así).
- **Monedas**: +2 al poner cualquier cubo; +1 por cada cubo destruido **que entra en el inventario**
  (si se pierden por estar lleno, no dan monedas).
  ⚠️ Ojo: poner un cubo del inventario (+2) y destruirlo (+1) da monedas infinitas. Cuando haya tienda
  querrás decidir, por ejemplo, que solo den monedas los cubos de la fuente.
- **Fuente**: en x = 1, centro del lado izquierdo. El cubo cae a 2 cubos de ella (dentro de su zona
  reservada, así nunca lo tapa una construcción).
- **Tótem**: a 3 cubos de la fuente, a su derecha mirando hacia la plataforma. Tampoco se puede
  construir en su columna. Ajustable con `totemOffsetFromFountain`.
- **Guardado**: solo con el tótem. Si guardas con un cubo de la fuente en la mano, al cargar la fuente
  saca uno nuevo; si es del inventario, vuelve al inventario.
- **Salto**: salta algo más de 1 cubo. El radio de 5 cubos se mide desde el último suelo pisado,
  así que saltar no sirve para llegar más alto: para eso siguen haciendo falta escalones.
- **Rail**: es un objeto, no un cubo: se pisa (no se choca con él), va sobre el suelo o encima de un cubo,
  no se le puede pegar nada encima ni sirve para sostener cubos, no se pinta y cae si quitas el cubo de debajo.
  En el inventario caben **sin límite** (solo los cubos blancos tienen el límite de 20). Al cogerlo de la fuente
  va directo al inventario. Su orientación se guarda con la partida.
- **Curvas de rail**: un rail con un vecino delante/detrás y otro a un lado (formando esquina) se dibuja
  como curva. Un vecino solo cuenta si **apunta hacia él** (se colocó en esa dirección), para que dos vías
  paralelas pegadas no se curven entre sí. Con 3 o 4 vecinos (cruces) se queda recto. Al poner o quitar
  un rail, los de al lado se recalculan solos, y el rail "fantasma" ya muestra la curva antes de colocarlo.
- **Ver a través**: si algo construido tapa al personaje desde la cámara (tejado, pared delante...), los bloques
  cercanos a la línea cámara→personaje, entre ambos y a la altura de sus pies o más arriba, se vuelven
  semitransparentes. Fuera de la casa se ve entera; dentro, se ve el interior. Los bloques transparentes se
  atraviesan con el ratón (puedes construir dentro). Radio y opacidad: `GameConfig.occlusionRadius` / `occlusionAlpha`.
- **Fuente**: sortea con pesos (`FountainLootTable`). Hoy: cubo blanco 50 / rail 50. Cada entrada puede exigir
  una zona desbloqueada (`requiredZone`): mientras no lo esté, no sale y el resto se reparte la probabilidad.
- **Progreso (preparado)**: se cuentan estadísticas desde ya (se guardan con la partida). Las etapas son grupos
  de misiones ("coloca 50 cubos", "colorea 200 cubos"...) que se completan en orden; al terminar una etapa se
  puede desbloquear una zona. De momento no hay etapas definidas (ver ejemplos en `ProgressionCatalog`) ni
  ventana de misiones: es el siguiente paso cuando quieras.
- **Tienda**: a la izquierda de la fuente (mirando desde ella hacia la plataforma), ocupa un cuadrado de
  3x3 y no se puede construir en ella ni a 1 cubo de distancia. Es **sólida** (no se atraviesa) y solo se
  abre con **E** estando a 1 cubo o menos de su borde (no con clic). Con la tienda abierta, el personaje,
  la cámara y el resto de acciones quedan bloqueados hasta cerrarla.
- **Colores**: organizados por **categorías** (pestañas en la tienda, secciones en la paleta). De momento
  solo existe "Primarios": rojo, amarillo y azul en tono claro, normal y oscuro (9 colores, 20 monedas
  cada uno). Para añadir una categoría: `AddCategory` + `AddFamily` en `Painting/ColorCatalog.cs`.
  En la vista previa, el cuadrado de 3x3 cubos está de pie (como una pared) para que se vea grande junto
  al personaje. Los colores comprados y las monedas gastadas se guardan con la partida, es decir,
  **al usar el tótem** (si cierras sin guardar, se pierde la compra igual que los cubos).
- **Colorear**: la paleta tiene siempre "Original" para quitar la pintura. Con la paleta abierta, el clic
  en un cubo lo marca para pintar (no abre el menú de destruir); para destruir, cierra la paleta.
  Un cubo pintado que destruyes vuelve al inventario como cubo blanco (pierde la pintura).
- **Aviso de destrucción**: si al destruir un cubo van a desaparecer más de 20 (él + los que se caen),
  aparece: "Al quitar este cubo, X cubos más se destruirán. El máximo actual de espacios en el inventario
  es de 20 cubos. ¿Estás seguro de destruir este cubo?" con **Destruir** / **Cancelar**.
- **Ajustes**: se guardan solos en `settings.json` (misma carpeta que la partida), separados de la partida:
  no hace falta el tótem. La velocidad se elige con una barra deslizante de 4 niveles (1 a 4), que corresponden a las
  velocidades 4 a 7. Para añadir un ajuste nuevo: un campo en
  `UserSettings`, una propiedad en `SettingsStore` y su control en `HudGUI.DrawSettings`.
- **Modo borde (C)**: como agacharse en Minecraft. Mientras está activo, no se da ningún paso que deje
  al personaje sin nada debajo: se para en el borde del último cubo (puede asomarse un poco, porque basta
  con que parte de los pies pise el cubo). Subir escalones no lo desactiva; saltar o pulsar C otra vez sí.
  El muñeco se agacha un poco y aparece un aviso verde en pantalla. Ojo: con el modo activo tampoco
  puedes bajar un escalón de 1 cubo andando (igual que en Minecraft).
- **Inventario**: la tecla Q solo abre la ventana; los objetos se cogen con clic (preparado para tener
  muchos tipos de objetos).
- **WASD relativo a la cámara**: si giras la cámara, "W" sigue siendo "hacia arriba en pantalla".
- **Minimapa** (arriba a la derecha, semitransparente): muestra los cubos en un radio de 32 cubos alrededor
  del personaje (más claros cuanto más alta la columna), el personaje como punto marrón en el centro y la
  fuente como punto rojo; si la fuente está lejos, el punto rojo se queda en el borde señalando su dirección.
  Gira con la cámara: arriba en el mapa = hacia delante en pantalla.
- **Cámara baja**: puede inclinarse hasta -35° (`cameraMinPitch`); si fuera a meterse bajo la plataforma,
  se queda a ras de suelo mirando hacia arriba, al personaje.
- **Girar la cámara**: el clic derecho siempre gira. Además, un clic izquierdo que no sirve para nada en el mundo (fuera de tu radio, en el vacío, sobre una
  celda ocupada) se convierte en giro si arrastras. Hay que mover unos píxeles antes de que gire
  (`cameraDragThreshold`), para que un clic suelto no la mueva.
- **Vista previa**: verde si el cubo se puede poner; roja si estás fuera de rango o incumple otra regla
  (en este último caso, al hacer clic te dice por qué).

---

## 5. Ajustar valores sin tocar código

Menú superior de Unity → **CubeWorld → Crear archivo de configuración (GameConfig)**.
Se crea `Assets/Resources/GameConfig.asset` y se selecciona: en el **Inspector** puedes cambiar
colores, radio, monedas, velocidad, cámara... Pulsa Play y se aplican.

Otros comandos del menú **CubeWorld**:
- **Borrar partida guardada** → para empezar de cero.
- **Borrar ajustes** → vuelve a los ajustes por defecto.
- **Abrir carpeta de guardado** → ver el archivo `cubeworld_save.json`
  (en Windows: `C:\Users\User\AppData\LocalLow\DefaultCompany\CubeWorld\`).

---

## 6. Cómo ampliar el juego (lo que tienes en mente)

| Idea futura | Dónde y cómo |
|---|---|
| **Nuevos tipos de cubo** | `BlockRegistry` en `Voxels/BlockType.cs`: `Register(new BlockType("cristal", ...))`. Se guardan y cargan solos por su `Id`. |
| **Porcentaje de aparición en la fuente** | En `GameRoot`: `new FountainLootTable().Add(Normal, 90).Add(Cristal, 10)` |
| **Colorear cubos** | Añadir un color al dato del cubo en `VoxelWorld` (hoy guarda solo el tipo) y nueva opción `ContextMenuOption("Pintar cubo", ...)` en `PlayerInteraction`. |
| **Objetos colocables** | Nueva clase que implemente `IInteractable` (como `SaveTotem`). Los objetos se atraviesan. |
| **Tienda** | `Wallet.TrySpend(precio)` ya existe. Una nueva estructura `Shop : IInteractable` que abra una ventana en la UI. |
| **Más terreno** | `GameConfig.platformSquares` + guardar el tamaño en `SaveData`. |
| **Aldeanos con diálogos** | Escuchar `GameEvents.CubePlaced`, contar cubos y, al llegar a N, crear un `Villager : IInteractable` que abra un diálogo. Un booleano en `GameConfig` para desactivarlos. |
| **Online** | Toda la construcción pasa por `VoxelWorld.SetBlock/RemoveBlock`: es el punto a sincronizar por red. Las reglas (`IPlacementRule`) se pueden validar en el servidor. |
| **Mando (Switch, etc.)** | Solo `InputHandling/InputAdapter.cs`. |
| **Mundos enormes** | Cambiar `VoxelRenderer` por un sistema de "chunks" (mallas que agrupan cubos). El resto no cambia. |

---

## 7. Modelos y texturas externos (Blender, imágenes...)

Hoy todo se dibuja con cubos creados por código (como el rail). Para traer cosas hechas fuera:

1. **Dónde dejarlos**: dentro del proyecto, en `Assets/Resources/Models/` (modelos `.fbx` u `.obj` exportados
   de Blender) y `Assets/Resources/Textures/` (imágenes `.png`). Lo que está en una carpeta `Resources`
   se puede cargar por código por su nombre: `Resources.Load<GameObject>("Models/rail")`.
2. **Desde Blender**: *File → Export → FBX*, con *Apply Scalings: FBX All*, *Forward: -Z Forward*, *Up: Y Up*.
   Medida: 1 cubo del juego = 1 metro en Blender. El origen del modelo en el centro de su cubo.
3. **En el código**: una clase nueva que implemente `IBlockShape` (en `Voxels/BlockShapes.cs`) que, en `Build`,
   haga `Instantiate` del modelo cargado; y un `BlockType` que la use. Para un cubo con textura:
   `MaterialFactory` + `material.mainTexture = Resources.Load<Texture2D>("Textures/magma")`.
4. **Animaciones simples** (magma que brilla, agua que se mueve): un pequeño componente que cambie el color
   o desplace la textura en `Update`, añadido desde la forma (`Build`).

## 8. Programar el juego: Visual Studio

Sí, puedes usar **Visual Studio 2022** (ya tienes el paquete de Unity para Visual Studio instalado en el proyecto).

1. En el **Visual Studio Installer** → *Modificar* → marca la carga de trabajo
   **"Desarrollo de juegos con Unity"** (Game development with Unity) e instálala.
2. En Unity: **Edit → Preferences → External Tools → External Script Editor** → elige **Visual Studio 2022**.
   Pulsa **Regenerate project files**.
3. Para abrirlo: en Unity, **Assets → Open C# Project**, o doble clic en cualquier `.cs` de la ventana Project.
   ⚠️ Ábrelo siempre así, **no** con *Archivo → Abrir* del archivo `.slnx`/`.sln` a mano: Unity regenera la
   solución y los `.csproj` cada vez que añades o quitas scripts.
4. Flujo de trabajo: editas en Visual Studio → guardas (Ctrl+S) → vuelves a Unity → recompila solo →
   pulsas Play. Los errores aparecen en la **Console** de Unity y también subrayados en Visual Studio.
5. **Depurar con puntos de interrupción**: en Visual Studio pon un punto rojo (F9) en una línea, pulsa
   **"Asociar a Unity"** (Attach to Unity, en la barra de arriba) y luego Play en Unity. El juego se parará en esa línea
   y podrás ver los valores de las variables.

Reglas importantes:
- **Crea, mueve y renombra scripts desde Unity** (ventana Project), no desde el Explorador de Windows:
  cada archivo tiene un `.meta` al lado que Unity necesita.
- **El nombre del archivo debe coincidir con el de la clase** si hereda de MonoBehaviour
  (`PlayerController.cs` → `class PlayerController`).
- Pon cada script nuevo en la carpeta que le toque según la tabla de §3.

(También vale **VS Code** con la extensión "Unity" de Microsoft, o **Rider**: el proyecto tiene sus paquetes.)

---

## 9. Ponerlo en Git

### Una sola vez

1. Instala Git: https://git-scm.com/download/win (opciones por defecto). Comprueba en una terminal: `git --version`.
2. Abre una terminal (PowerShell) en la carpeta del proyecto:
   ```powershell
   cd $HOME\Documents\CubeWorld
   git init
   git config user.name "Tu Nombre"
   git config user.email "tu@email.com"
   git lfs install          # opcional: para imágenes, sonidos y modelos grandes en el futuro
   git add .
   git commit -m "Primera versión de CubeWorld"
   ```
   El archivo `.gitignore` ya está preparado: deja fuera `Library/`, `Temp/`, `Logs/`, `UserSettings/`
   y los `.csproj`/`.sln` (Unity los regenera).
   Lo que **sí** se sube: `Assets/` (con todos los `.meta`), `Packages/` y `ProjectSettings/`.
3. En Unity, comprueba **Edit → Project Settings → Editor → Asset Serialization = Force Text**
   y **Version Control = Visible Meta Files** (en Unity 6 vienen así por defecto).

### Subirlo a GitHub (opcional, recomendado como copia de seguridad)

1. En github.com → **New repository** → nombre `CubeWorld`, privado, **sin** README ni .gitignore.
2. En la terminal:
   ```powershell
   git remote add origin https://github.com/TU_USUARIO/CubeWorld.git
   git branch -M main
   git push -u origin main
   ```

### Día a día

```powershell
git status                      # qué ha cambiado
git add .
git commit -m "Añade salto"     # guarda un punto al que volver
git push                        # súbelo a GitHub
```

Consejo: cierra Unity o guarda la escena (Ctrl+S) antes de hacer commit, para que los cambios de escena
estén escritos en disco. Si prefieres no usar la terminal, **GitHub Desktop** o la ventana
*Git Changes* de Visual Studio hacen lo mismo con botones.

---

## 10. Si algo falla

- **Errores rojos en la Console** al abrir el proyecto: cópiamelos tal cual y los arreglo.
- **Todo sale rosa**: el material no encuentra su shader. Pasa si el proyecto usa HDRP; usa una plantilla
  3D normal o URP.
- **"You are trying to read Input using the UnityEngine.Input class..."**: no debería pasar (el juego
  detecta el sistema de entrada), pero si pasa: **Edit → Project Settings → Player → Active Input
  Handling → Both**.
- **No pasa nada al pulsar Play**: comprueba en la Console que no haya errores de compilación; con
  errores, Unity no ejecuta ningún script.
- **El juego va lento en el editor**: es normal que el editor vaya más lento que un juego compilado
  (File → Build Profiles / Build Settings → Build).
