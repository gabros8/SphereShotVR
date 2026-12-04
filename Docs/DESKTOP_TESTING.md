# Probar SphereShot VR en computadora SIN Meta Quest

**Versión:** 1.0 — 19 de noviembre de 2026. **Motor previsto:** Unity 6.6 (`6000.6.x`). **Sistema de desarrollo:** Windows y Unity Editor (Play Mode). **Destino final:** Meta Quest standalone Android (esto NO es PCVR comercial).

## 1. Dos maneras complementarias de probar

**A. XR Interaction Simulator (oficial de Unity):** simula un HMD y dos controles mediante teclado/mouse; permite probar la posición de vista y las entradas XR. Al usar XRI 3.6, preferir el sample **XR Interaction Simulator**, NO **XR Device Simulator (Legacy)**. Debe funcionar dentro de Unity Editor, aunque no tengas un visor.

**B. Desktop Debug Input (código de SphereShot VR):** un panel de prueba con dirección (yaw), potencia, disparar, omitir planificación y reiniciar. Prueba físicas, reposo, reglas y cámara usando los mismos comandos que la ruta XR; permite pruebas rápidas sin obligarte a simular una secuencia complicada de gestos 6DoF cada vez.

La opción B **no verifica** calibración de movimiento físico del control. La opción A **no verifica** mareo, confort ni rendimiento standalone. Ambas requieren validación posterior con el visor real.

## 2. Crear un proyecto correcto desde cero

1. Abre **Unity Hub > New Project** y escoge Unity **6.6**.
2. Elige la plantilla **VR** si está disponible, ya que trae URP/OpenXR/XRI preconfigurados; si no aparece, selecciona **Universal 3D** y continúa con los pasos de paquetes abajo.
3. Usa un nombre de proyecto como `SphereShotVR`. Comprueba que compila al abrir y que no existen errores rojos en `Window > General > Console`.
4. En `Window > Package Management > Package Manager`, selecciona los paquetes instalados (In Project). Asegura compatibilidad de **Input System** (`com.unity.inputsystem`), **XR Interaction Toolkit** (`com.unity.xr.interaction.toolkit`), **OpenXR Plugin** (`com.unity.xr.openxr`) y **XR Plug-in Management** (`com.unity.xr.management`). Si la plantilla VR ya los instaló, no duplicar ni actualizar sin motivo.
5. Si Unity pregunta por entrada, activar `Input System Package (New)` en `Edit > Project Settings > Player > Active Input Handling` (o `Both` únicamente si es indispensable por otro plugin). Reiniciar cuando lo solicite.
6. En el mismo Package Manager, selecciona **XR Interaction Toolkit > Samples**. Importa `Starter Assets` y `XR Interaction Simulator` (nombres oficiales XRI 3.6). Evitar el sample `XR Device Simulator (Legacy)`.

**Importante:** los samples se copian a `Assets/Samples/XR Interaction Toolkit/<versión>/`. No moverlos sin necesidad ni duplicar muestras de versiones distintas.

## 3. Activar el XR Interaction Simulator SOLO en el Editor

**Ruta recomendada, activación global**:

1. Ve a `Edit > Project Settings > XR Plug-in Management > XR Interaction Toolkit`.
2. Activa **Use XR Interaction Simulator in scenes**.
3. Activa **Instantiate in Editor Only** (debe quedar activado para impedir que se instancie automáticamente en builds).
4. Deja desactivado **Use Classic XR Device Simulator**.
5. No arrastres adicionalmente el prefab del simulador a la jerarquía si utilizas la activación global; evita dos simuladores.

**Alternativa manual si tu versión no presenta el ajuste global:** arrastra el prefab `XR Interaction Simulator` del sample `Assets/Samples/.../XR Interaction Simulator` a la escena de prueba. **Retíralo o desactívalo antes del build para Quest**. No utilizar ambas rutas simultáneamente.

## 4. Escena `XR_SmokeTest`

1. Crea `Assets/_SphereShotVR/Scenes/XR_SmokeTest.unity`.
2. Agrega `XR Origin` que use **Input System / XRI**, preferentemente el prefab del sample Starter Assets o de la plantilla VR. Debe existir **una sola** cámara HMD etiquetada `MainCamera` y un `AudioListener`.
3. Verifica los controladores izquierdo/derecho bajo el rig. Si existe un `Input Action Manager` que habilita las acciones predeterminadas, consérvalo; si no, configúralo siguiendo el prefab/sample que importaste. No añadas dos managers o dos sets de acciones paralelos sin motivo.
4. Agrega suelo con `Plane` o `Cube`, a nivel de pies; agrega una esfera y cubos visibles a diferentes distancias. Si necesitas una referencia: rig en `(0,0,0)` y objetos aprox. a dos metros frente al origen, ajustando el eje delante del prefab.
5. Comprueba que la vista del `Main Camera` y el Game view pueden ver los objetos; asigna iluminación y material URP básico si hace falta.
6. Desactiva proveedores de locomoción continua/teleportación de la plantilla si interfieren. Para SphereShot VR, los cambios de punto de vista los controlará `XRViewCoordinator`; el simulador solo ofrece navegación de prueba.
7. Selecciona `Game` y pulsa **Play**. El simulador debe mostrar su overlay o controles de simulación y permitir manipular HMD y controladores.
8. Comprueba en Inspector, mientras Play está activo, que cambia la posición/orientación del HMD y de los controladores. Usa marcadores visuales si no aparecen sus modelos.

### Controles de referencia de XRI 3.6

Estos son los **controles predeterminados del sample**; pueden variar si editas sus Input Actions:

| Tecla | Acción del simulador |
|---|---|
| `Tab` | Alterna modo FPS/visor y controladores |
| `[` | Activa el control izquierdo |
| `]` | Activa el control derecho |
| `H` | Manipular solamente el HMD |
| `W`, `A`, `S`, `D` | Traslada el dispositivo activo |
| Flechas | Rota el dispositivo activo |
| `I`, `J`, `K`, `L` | Simula un eje 2D del controlador |
| `R` | Reinicia posición del dispositivo activo |
| Tecla `` ` `` y `Espacio` | Cambia/ejecuta acciones rápidas, según overlay |

**No atribuir por defecto una tecla fija al trigger** sin comprobar el overlay y el Input Action Asset `XR Interaction Controller Controls`; el simulador permite reasignar las acciones. Para probar tu gesto XR: selecciona control derecho, inicia `Trigger` según bindings visibles, simula movimiento lateral y hacia atrás, suelta `Trigger` y observa dirección/potencia calculadas. La posición del control simulado debe ser la fuente para el gesto XR, no el mouse directamente.

## 5. Si el Editor no inicia VR por no encontrar visor

En Windows, si el proveedor **OpenXR Standalone** busca un runtime físico que no existe:

1. Antes de instalar más SDK, inspecciona `Edit > Project Settings > XR Plug-in Management` **para Standalone (PC)**, por separado de **Meta Quest/Android**.
2. Para la ruta XRI Simulator, no se necesita conectar visor real. Mantén las acciones y el XR Origin de XRI. Ajusta únicamente el proveedor del target **Standalone** si este intenta cargar un runtime externo (por ejemplo, desactiva OpenXR Standalone durante pruebas de Editor), y vuelve a Play.
3. Mantén **OpenXR habilitado para Meta Quest/Android**; no cambies configuraciones de build Android solo para arreglar un error de Play Mode PC.
4. En caso de conflicto, registra en `Docs/VALIDATION_NOTES.md` el mensaje exacto de Console, estado de XR loaders y paquetes; pide a Codex reparar esa configuración concreta. No instales Mock HMD, Oculus XR Plugin ni Meta SDK sin identificar la necesidad.

**Alternativa:** si la simulación XR resulta incompatible temporalmente, primero implementa `Desktop_Prototype` para probar física de bola, cámara y reglas mediante entrada de escritorio y cámara normal. Luego vuelve a XRI; esto no debe generar una segunda mecánica de disparo ni alterar el destino final Android.

## 6. Modo Desktop Debug Input: contrato obligatorio para Codex

No intentar que cada prueba de tiro requiera fingir todo un movimiento de controlador. Crear un sistema con estas piezas:

- `ShotCommand`: estructura normalizada (`worldDirection`, `normalizedPower`, `source`/diagnóstico si corresponde). Los nombres son sugerencias; validar dirección unitaria, potencia `[0..1]`, bloqueo por estado.
- `IShotInputSource` o servicio de fuente de input: genera una solicitud de tiro sin depender de física/Quest.
- `XRShotInput`: interpreta botón trigger y desplazamientos 6DoF desde poses del controlador simulado o físico; usa `ShotGestureInterpreter` con parámetros editables.
- `DesktopShotInput`: solo en Editor/Development Build local. Ajusta `Yaw` (p.ej. -45 a 45 grados respecto al ángulo de referencia), `Power` (0 a 1), y emite el **mismo `ShotCommand`**. Usa UI debug simple, sin requerir shaders, assets externos ni red.
- `BallShooter` / `TurnCoordinator`: aceptan un único comando válido y aplican impulso una sola vez; sin saber si el input vino de desktop o VR.
- `DevDebugPanel`: mostrar estado actual (Planning/Aiming/...), contador de tiros, velocidad de bola y razones de bloqueo del tiro; botones `Disparar`, `Omitir planificación`, `Reiniciar nivel`, opción de cámara. Panel inactivo en APK final.
- Mecanismo de selección de fuente: **solo una fuente habilitada** a la vez; por Inspector o configuración explícita `EditorDesktop`, `XRSimulator`, `QuestDevice`, evitando que dos fuentes envíen el mismo comando.

**Propuesta de controles de escritorio que no chocan con el simulador:** sliders y botones visibles en Game view; `F5` = disparar (solo estando en Aiming), `F6` = omitir Planning, `F7` = reiniciar, `F8` = cambiar modo de cámara (opcional). NO reservar WASD, Tab, corchetes o flechas para el debug.

El panel debug puede ser IMGUI en Editor para empezar o un Canvas sencillo; el usuario debe poder disparar haciendo clic sin abrir Inspector. No dejar `UnityEditor` en scripts que se compilan para runtime Android.

## 7. Orden de pruebas sin visor

**T0 — XR básica:** en `XR_SmokeTest`, Play, HMD y 2 controles responden y Console sin errores.

**T1 — física básica:** en `Desktop_Prototype`, una esfera con Rigidbody y suelo; disparar con botón de debug y modificar fuerza. La bola se mueve y se detiene; no se dispara dos veces por clic.

**T2 — input XR simulado:** control derecho virtual con movimiento lateral y pullback + trigger; coincide razonablemente con dirección/potencia del debug.

**T3 — planificación y cámaras:** vista alta por 10 s (omitir con F6) -> acercamiento de bola -> disparo -> modo StaticSpectator fijo -> reposo -> nueva planificación. El HMD simulado sigue libre.

**T4 — billar:** tres bolas objetivo; colisiones; contar golpes; embocar; scratch; victoria.

**T5 — mini golf:** abre Golf_01 y comprueba que aparece el hoyo en la plataforma alta al entrar en Play Mode. Deja un tiro al lado del borde y confirma que vuelve a planificación. Acerca la bola al centro del hoyo y verifica que cae, se detiene y aparece el resultado con una sola confirmación. Sal por el borde abierto para comprobar que la caída ajena al hoyo penaliza y repone la bola. Reinicia y confirma que se mantiene el mismo hoyo.

**T6 — Quest cuando esté disponible:** APK independiente, tracking real, ambos modos jugables, haptics/confort/performance: **pendiente**, no fingir aprobado.

### UI espacial en Billar y Mini Golf

- Abre MainMenu y pulsa Play. Para probar con ratón, elige **Entrada: ratón** y haz clic directamente en los paneles del mundo. Para XR, selecciona **Entrada: XR simulado**, deja activo XR Interaction Simulator y apunta el controlador derecho al botón antes de pulsar y soltar T.
- En planificación, deja que expire una vez el contador de 10 s y usa **Omitir planificación** otra vez. En apuntado, comprueba el HUD a un lado de la vista. Prueba el gatillo sobre **Pausa** y luego apunta al juego. Un clic en el panel debe dejar en cero los tiros de la partida nueva.
- Abre **Pausa** con su botón, con Esc en Editor o con el botón primario izquierdo del control XR. En el Sample, prueba Shift + 1 para el botón izquierdo. Comprueba que se congela el contador o el movimiento y que **Continuar** lo retoma. Cambia la vista y el volumen desde **Configuración** y verifica la vista en el siguiente disparo.
- Completa una partida y comprueba **Victoria**, puntuación, **Reintentar** y **Volver al menú**. En Hierarchy, comprueba que hay un EventSystem activo con XR UI Input Module y un solo XR Origin activo en el modo XR. El modo de escritorio de los minijuegos usa su cámara de PC.
- Para editar la presentación, fuera de Play usa **SphereShot VR > UI > Crear prefab y temas provisionales**. El prefab y las variantes Neutral, Billiards y Golf quedan en Assets/_SphereShotVR/Resources/SphereShotUI. La UI también se construye con los valores provisionales cuando esos assets todavía no existen.

## 8. Errores frecuentes

| Síntoma | Comprobar |
|---|---|
| El mouse mueve Scene view pero no Game view | Dar foco a `Game` y activar Play; revisar overlay del simulador |
| La cámara no sigue el HMD virtual | XR Origin basado en Input System, Tracked Pose Driver, acciones activas |
| Solo un control se mueve | Seleccionar `[` o `]` y manipular dispositivo activo; revisar tracking en Inspector |
| El simulador aparece dos veces | Quitar prefab manual O desactivar auto-instancia (no ambos) |
| Error de runtime OpenXR al entrar Play | Provider OpenXR del target Standalone; no desactivar Android |
| Ningún tiro responde al botón debug | Estado debe ser Aiming, fuente desktop activa, Rigidbody asignado |
| Dos tiros por clic | XR y desktop activos simultáneamente o duplicación de callbacks |
| La cámara empieza a rodar | Se está heredando rotación del Rigidbody/bola o escribiendo `MainCamera.rotation` |
| Falla compilación Android por código de Editor | Aislar `UnityEditor` en carpeta `Editor` o guardas de compilación |

## 9. Enlaces oficiales

- Unity XRI 3.6, simulador: https://docs.unity.cn/Packages/com.unity.xr.interaction.toolkit@3.6/manual/xr-interaction-simulator-overview.html
- Configuración global del simulador: https://docs.unity.cn/Packages/com.unity.xr.interaction.toolkit@3.6/manual/xri-settings.html
- Samples de XRI: https://docs.unity.cn/Packages/com.unity.xr.interaction.toolkit@3.6/manual/samples.html
- Unity 6.6, ejecución XR y Mock HMD (alternativa, no requerido): https://docs.unity.com/en-us/engine/6000.6/manual/xr/run
- Meta, simulador independiente opcional: https://developers.meta.com/vr/documentation/unity/unity-simulate-xrsim/

**Aclaración:** el XR Interaction Simulator no reemplaza unas Quest reales; solo simula entrada y tracking dentro del Editor. Sin hardware no puedes concluir que la comodidad, estereoscopía, sensación del gesto físico o rendimiento de la versión Android sean satisfactorios.
