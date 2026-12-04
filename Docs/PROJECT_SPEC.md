# SphereShot VR — Especificación de proyecto y GDD técnico

**Versión del documento:** 0.3 — 19 de noviembre de 2026  
**Estado:** diseño acordado; implementación aún no iniciada; parámetros ajustables por pruebas en PC y Quest  
**Entrega objetivo:** finales de noviembre de 2026  
**Autoría:** proyecto individual  
**Plataforma de entrega:** **Meta Quest standalone (Android)** con controles físicos 6DoF. **Plataforma de desarrollo inmediata:** Unity Editor en PC sin visor, mediante XR Interaction Simulator y Desktop Debug Input. **Motor:** Unity 6.6 (6000.6.x), URP + OpenXR + XRI + Blender opcional.  
**Nombre:** SphereShot VR (provisional)

> Este archivo es la **fuente de verdad funcional** para el desarrollo. Codex debe leerlo junto con `AGENTS.md` y `IMPLEMENTATION_PLAN.md`, implementar incrementalmente y dejar explícitas las partes que requieren configuración manual o pruebas en visor real.

## 0. Contrato técnico de plataforma — Meta Quest / Unity 6.6

**Plataforma final: Meta Quest autónoma (Android APK), sin PC conectado para jugar.** **Desde el 19 de noviembre de 2026, SIN visor disponible temporalmente:** todo el desarrollo y prueba inicial ocurre en Editor Play Mode con XRI Simulator y Desktop Debug Input; el APK y confort real permanecen pendientes hasta que llegue el visor. No implementar una dependencia de Meta Horizon Link/PCVR. Compatible en diseño con Quest 2/3/3S/Pro, pero el modelo específico del visor para la validación queda pendiente; optimizar para hardware modesto hasta confirmarlo.

- Editor: **Unity 6.6, familia 6000.6.x**. Codex debe leer la revisión exacta en `ProjectSettings/ProjectVersion.txt` en lugar de suponer el último parche.
- Render pipeline: **Universal Render Pipeline (URP)**. Project template admisible: Universal 3D si se parte de un proyecto existente, o VR si se crea un proyecto desde cero.
- Plataforma de build: perfil **Meta Quest** en `File > Build Profiles` (Unity 6.1+), que se basa en Android.
- XR: **Unity OpenXR Plugin** y **XR Plug-in Management** con OpenXR habilitado para Meta Quest/Android. **Meta Quest Support** y perfil de interacción **Oculus Touch Controller Profile** habilitados según la UI de la versión instalada. Resolver advertencias en `OpenXR > Project Validation`.
- Interacción: **XR Interaction Toolkit (XRI)** + **Unity Input System** con Input Actions y sample **Starter Assets**. Un `XR Origin` con HMD, control izquierdo y derecho; prohibido duplicar `Main Camera`, `AudioListener`, `XR Origin` o `Input Action Manager`.
- Ajustes del perfil Meta Quest a validar, sin sobreescribir los predeterminados que funcionen: **Vulkan, IL2CPP, ARM64, Stereo Instancing, min API 29, target API 32** (son referencias de perfil Unity 6.6, NO garantías sobre requisitos futuros de publicación).
- SDK Meta All-in-One/Meta XR Core/Interaction/Meta XR Simulator: **no instalar por defecto**. Paquete `Unity OpenXR: Meta` (`com.unity.xr.meta-openxr`) es **opcional**, solo si una función Meta-specific lo justifica; la aplicación es VR inmersiva sin passthrough, hand tracking, avatares, login, compras ni redes.
- Requiere hardware real para la validación: cuenta desarrollador, Developer Mode, autorización USB y build instalado por Unity Build And Run/ADB. El simulador nunca sustituye la prueba con el visor.
- **No usar** `OVRCameraRig`, `OVRInput`, Oculus Integration antiguo o `Oculus XR Plugin` salvo aprobación expresa de migración. OpenXR + XRI constituye una única pila.
- El **seguimiento de cabeza 6DoF siempre permanece operativo**. Al cambiar de vista, mover/reposicionar el *rig/origin*, no la transform del HMD rastreado; no mezclar traslaciones artificiales con su rotación. Calcular el posicionamiento de ojos considerando offset de seguimiento del usuario y altura/escala del nivel.
- Los gestos del controlador se miden con poses de seguimiento XR en espacio de mundo (derivadas de tracked controllers), referencia congelada al iniciar el trigger. Proteger ante pérdida de tracking, HMD sin foco y cambio de escena. Los controles de giro con joystick no deben interrumpir el gesto.
- Efectos confort por defecto: espectador estático, fundidos, anchoring estable en vista de planificación, gesto corto. Render performance estable en visor prioritario; fijar refresco y perfil de calidad después de identificar el hardware.

Para procedimiento de simulación sin visor véase **`Docs/DESKTOP_TESTING.md`**; para configurar Quest real y versiones de referencia véase **`Docs/META_QUEST_SETUP.md`**. Este documento es normativo en la configuración de XR, pero `PROJECT_SPEC.md` sigue siendo fuente de verdad para las reglas del juego.


## 0A. Contrato de desarrollo SIN visor — prioridad de noviembre

**No existe todavía una implementación jugable ni Meta Quest física disponible.** No bloquear Codex esperando el hardware. La guía normativa de PC es `Docs/DESKTOP_TESTING.md` y la nueva secuencia de trabajo está en `Docs/IMPLEMENTATION_PLAN.md` (19-30 de noviembre).

- Preferir `XR Interaction Simulator` del sample de XR Interaction Toolkit 3.6 (NO el sample `XR Device Simulator (Legacy)`). Importar junto con `Starter Assets`; activar **Use XR Interaction Simulator in scenes** y **Instantiate in Editor Only** si esas opciones están disponibles. No duplicar prefab.
- Probar seguimiento virtual HMD y controladores en Play Mode, sin exigir OpenXR PCVR ni Meta Link. Si el provider **Standalone** intenta abrir un runtime real inexistente, solucionar solo Standalone; preservar OpenXR Android/Meta Quest.
- Crear `DesktopShotInput` independiente del input XR, limitado a Editor/Development PC: panel visible para configurar yaw, potencia, disparar, saltar planificación y reiniciar. Se reutilizan `ShotCommand`, `BallShooter`, reglas y estados. Solo **una fuente de input activa** por escena. No dejar debug input dentro del APK final.
- `XRShotInput` interpreta poses simuladas/Quest de controlador 6DoF + trigger, pasando el mismo comando normalizado. No confundir simulación XR con prueba de comodidad física.
- Construir `XR_SmokeTest` y `Desktop_Prototype`, luego `Billiards_01`, `Golf_01` y `MainMenu`; primero primitivas, después modelos Blender.
- La meta a corto plazo es **ambos modos funcionales en Editor** antes de que llegue Quest, reservando la última semana para build, ergonomía y correcciones si hay hardware.
- En toda la documentación de Codex, **responder en español**; identificadores y comentarios técnicos del código C# pueden permanecer en inglés.

## 1. Resumen del juego

SphereShot VR es un juego de física en realidad virtual con **dos minijuegos seleccionables desde un menú**:

1. **Billar / Pocket Challenge**: el jugador mira desde cerca de la bola blanca y trata de embocar bolas objetivo en troneras. Las colisiones entre bolas son físicas.
2. **Mini Golf / Puzzle**: el jugador controla una esfera a través de recorridos con paredes, rampas, superficies diferentes y obstáculos para alcanzar una meta con pocos golpes.

Ambas modalidades utilizan el mismo núcleo: vista elevada de planificación antes de cada tiro, regreso mediante fundido a una vista cercana a la bola, gesto físico del controlador para fijar dirección/potencia, lanzamiento con fuerza física, observación del movimiento y nuevo turno.

### Objetivos de diseño

- Demostrar el valor del medio VR a través de **control 6DoF**, profundidad espacial y exploración previa al tiro.
- Priorizar **comodidad y seguridad visual**. La cámara jamás hereda el *roll* ni el *pitch* de la rotación física de la esfera.
- Reducir alcance para que el proyecto sea realizable por **una persona en ~6 semanas**.
- Separar reglas y niveles de billar/golf de la mecánica compartida de entrada, cámaras, estados, HUD y audio.
- Utilizar geometría primitiva y sustituir paulatinamente por modelos sencillos creados en Blender.

## 2. Alcance acordado y prioridades

### Mínimo obligatorio (MVP para evaluación)

- Escena de menú principal con opción Billar, Mini Golf, Ajustes y Salir al menú.
- Una escena de juego **funcional para cada modalidad**, con al menos un nivel completo cada una.
- Vista elevada de planificación **antes de cada tiro**, temporizador inicial de 10 s, opción de omitir.
- Vista de apuntado desde la zona de la bola, sin cámara que ruede con ella.
- Dos modos **seleccionables** para observar la bola mientras se mueve: Seguimiento (sin rotación de rodadura) y Espectador fijo (valor inicial).
- Teletransiciones mediante fundido a negro entre planificación, apuntado y observación.
- Sistema de apuntado mediante **desplazamiento lateral del control** y potencia mediante **desplazamiento del control hacia atrás**; liberación del gatillo ejecuta el tiro.
- Física con Rigidbody, obstáculos, victoria, conteo de tiros y reinicio.
- Integración con OpenXR, acciones de entrada y **build Android/Meta Quest probado en visor físico desde la etapa 0** y de nuevo para pruebas finales.
- Documentación de escena/prefabs, configuración y controles.

### Objetivo razonable si el MVP ya funciona

- **2 niveles de Mini Golf y 1 desafío de Billar** pulidos; un segundo diseño de mesa o distribución de bolas sería opcional.
- Sonidos y vibración discreta en el control al disparar/colisionar.
- Indicador de trayectoria simple mediante `LineRenderer` o marcadores de predicción aproximada (no prometer precisión perfecta ante múltiples rebotes).
- Viñeta opcional durante movimiento para modo Seguimiento.
- Menú de confort persistente durante sesión.

### Fuera de alcance inicial

- Billar competitivo completo (8-ball / 9-ball, turnos de dos jugadores, faltas oficiales exhaustivas).
- Multiplayer o juego en red; IA; guardado en la nube; físicas de golpe con taco virtual articulado.
- Gráficos realistas, animaciones complejas, mundos abiertos, gran número de niveles, sincronización entre modos.
- AR/MR passthrough; soporte de seguimiento de manos como sustituto obligatorio de controles; PCVR como plataforma de entrega.

## 3. Flujo y máquina de estados común

Secuencia normal, para **ambos juegos**:

`MainMenu -> LoadLevel -> Planning -> Aiming -> ShotPreparing -> BallMoving -> Settling -> (Planning | Victory | GameOver) -> ...`

- `Planning`: se posiciona el **XR Origin** mediante fundido en un punto de observación elevado predefinido. Su posición es estable, la física ya está quieta, el contador arranca en 10 s. Se puede pulsar **Skip Planning**. No se puede disparar.
- `Aiming`: fundido a la posición cercana a la bola. El usuario dispone de tiempo **ilimitado** para preparar el tiro y puede recentrar el gesto o solicitar volver a revisar el mapa (si se habilita este botón). No se mueve la bola mientras se apunta.
- `ShotPreparing`: al liberar trigger con potencia válida, **congelar un ShotCommand (dirección e impulso)** y bloquear nuevos inputs. Si se usa `StaticSpectator`, hacer primero el fundido/reposicionamiento hasta `SpectatorAnchor`; si se usa `BallFollow`, preparar su anclaje sin mover la bola. **No aplicar fuerza durante el fundido**. Contar el golpe solo cuando se ejecuta efectivamente.
- `BallMoving`: al terminar `ShotPreparing`, aplicar el impulso **una sola vez** a la bola y mostrar el movimiento desde `StaticSpectator` (por defecto) o `BallFollow`. No se aceptan nuevos tiros.
- `Settling`: se determina que todos los cuerpos relevantes permanecen quietos durante una ventana continua. Se resuelven troneras/objetivo, penalizaciones y, si no hay victoria, se inicia **otra** planificación (nunca saltar directamente al apuntado).
- `Victory`: panel con golpes, opción Reintentar, Siguiente nivel (si existe) y Menú.
- `GameOver`: reservado a un modo opcional de máximo de golpes; no requerido para MVP.

Requisitos de estado: una sola autoridad para transiciones; evitar dobles disparos, corutinas simultáneas, reentradas y ejecuciones durante los fundidos. Ignorar entradas inválidas en estados no compatibles.

## 4. Especificación de cámaras y confort

**Regla fundamental:** la cámara XR final es manejada por seguimiento HMD. No escribir directamente cada fotograma su rotación global ni anular el movimiento natural de la cabeza. Las rotaciones programáticas del `XR Origin` pueden ajustar **solo yaw**, no hacer pitch/roll artificial. La rotación física del Rigidbody de la bola NUNCA se transfiere al rig.

### 4.1 PlanningView — vista superior

- **Perspectiva elevada** con el terreno o mesa visible debajo; punto seguro y fijo definido con un transform `PlanningAnchor` por nivel.
- La escena debe poder observarse desde arriba. El usuario mira hacia abajo **girando su propia cabeza**, sin forzar una inclinación del HMD. Para ganar claridad, se permite una representación del mapa en panel holográfico o marcas direccionales si la vista aérea no es suficiente.
- Fundido al entrar/salir (configurable, valor inicial 0.25–0.5 s), con black-frame durante reposicionamiento.
- Temporizador predeterminado 10 s; botón `Skip`. Si la posición elevada provoca sensación de altura, agregar marco/suelo de observación o probar un mapa flotante a altura cómoda.
- `PlanningAnchor` distinto para cada nivel si se requiere; nunca calcularlo suponiendo que un solo encuadre muestra todos los segmentos de un recorrido largo.

### 4.2 BallAimView — perspectiva cercana a la bola

- Situar el punto de vista próximo a la bola blanca (Billar) o bola activa (Golf) con un offset visual confortable por encima del radio: **no incrustar ojos/cámara dentro de la malla**.
- El rig se ancla **a la posición de la bola para iniciar cada turno**; no sigue la rotación de esta. En estado `Aiming`, como la bola está quieta, el rig también.
- Indicadores de dirección, objetivo y potencia de bajo impacto visual. Usar alineación horizontal/yaw de referencia, no pitch/roll automáticos.
- Corregir la diferencia entre pivote del `XR Origin`, posición local del HMD y centro de la vista: que el usuario llegue al punto de vista deseado sin depender de la altura real o posición inicial en su espacio físico.

### 4.3 StaticSpectator — observación de disparos desde cámara fija

- **Modo predeterminado.** Antes de que la bola empiece a avanzar, llevar mediante fundido al `SpectatorAnchor` del nivel (mesa completa en Billar; una sección segura/visible del circuito en Golf).
- Durante el disparo, el **punto base del XR Origin es estático**. El jugador conserva libertad para mirar con el HMD; el rig no rastrea ni persigue la bola.
- Volver por fundido a `PlanningAnchor` una vez quietos los cuerpos y resueltas las reglas. Si el circuito sale del campo visual, se permite incluir varios anchors seleccionados **entre golpes**, no saltos automáticos sin fundido durante el movimiento.

### 4.4 BallFollow — seguimiento sin rodar

- Mover suavemente el rig en **traslación** siguiendo la pelota (offset configurable); **no** copiar su rotación ni inclinar el horizonte con rampas.
- El rig mantiene orientación vertical estable; **solo yaw opcional** suavizado de forma conservadora o fijo al momento de disparo. No orientar automáticamente hacia velocidad si introduce giros bruscos.
- Opción de viñeta/túnel durante movimiento; volver a planificación con fundido.
- Advertencia: seguir un objeto acelerando puede provocar mareo incluso sin rodamiento. Este modo no se considera tan confortable como espectador fijo; probar con usuarios reales.

### 4.5 Reglas de confort adicionales

- Usar un solo HMD/cámara XR activa y reposicionar el **XR Origin** entre anchors; no sustituir la salida estéreo del HMD por cámaras planas arbitrarias.
- Preservar seguimiento posicional y rotacional real del HMD. No congelar la cabeza.
- Usar fade al teletransportar/ajustar orientación, evitar movimientos bruscos en `Planning` y `StaticSpectator`.
- Ofrecer snap-turn opcional (30° o 45°), recenter y botones grandes legibles. Sin locomoción libre continua en MVP.
- Proteger al jugador: límites seguros, no incentivar pasos físicos o tirones excesivos; gestos de control pequeños.
- Evitar flicker, frame drops, cámara clips, oclusión de bola y bordes demasiado cerca de los ojos. Medir FPS en el visor real.

## 5. Interacción VR y algoritmo de disparo

### 5.1 Controles propuestos (configurables / mapear a Input Actions)

| Acción | Entrada propuesta |
|---|---|
| Activar gesto | Mantener trigger del control dominante |
| Apuntar izquierda/derecha | Desplazar físicamente el control lateralmente mientras se mantiene trigger |
| Cargar potencia | Tirar físicamente del control hacia atrás respecto de la dirección de referencia del jugador |
| Disparar | Soltar trigger si potencia válida |
| Cancelar/recentrar gesto | Botón secundario durante apuntado |
| Omitir planificación | Botón primario o botón UI en `Planning` |
| Menú/Ajustes | Botón menu apropiado del dispositivo / UI |
| Giro opcional | Stick para snap-turn del rig; nunca afecta al tiro ya calibrado |

No hay interacción por movimiento del control si el gatillo no está presionado: previene tiros accidentales. Dar soporte a mano dominante seleccionable si el tiempo lo permite.

### 5.2 Marco de referencia para el gesto

Al entrar en `Aiming` y presionar trigger:

1. Capturar `P0`: posición 3D del control en coordenadas del mundo y `Yaw0`: yaw del rig o proyección horizontal de la dirección de visión de referencia en ese instante.
2. Definir vector horizontal normalizado `Forward0` y `Right0` ortogonal. **Congelar** estos vectores durante todo el gesto; girar la cabeza después no cambia la calibración.
3. Para la posición actual `Pt`, calcular `d = Pt - P0` y eliminar componente vertical (`d.y = 0`, o proyección sobre el plano de mesa/level up).
4. `lateral = Dot(d, Right0)`. Convertir linealmente con deadzone a `aimYaw` en rango inicial de **±45°** para desplazamiento de **±0.20 m**. `ShotDirection = RotateAroundUp(Forward0, aimYaw)`.
5. `pullback = max(0, -Dot(d, Forward0))`. Mapear deadzone inicial 0.03 m y pull máximo 0.30 m a potencia normalizada `[0,1]`.
6. Mostrar una flecha/retícula sobre el suelo en la dirección resultante y barra de carga en UI.
7. Al liberar trigger: si `powerNormalized >= 0.08` y juego está en `Aiming`, construir un `ShotCommand` inmutable y entrar en `ShotPreparing`; si no, cancelar sin consumir golpe. Una vez completada la transición al modo de observación, ejecutar el comando **una sola vez** mediante `Rigidbody.AddForce(ShotDirection * impulse, ForceMode.Impulse)` y entonces incrementar contador de golpes.
8. `impulse = Lerp(minImpulse, maxImpulse, powerNormalized)` con límites ajustables **por modo/bola**; no compartir una fuerza fija entre bolas de diferentes masas.

La relación lateral/dirección y atrás/potencia es un **valor inicial de prototipo**. El ajuste final requiere validar sensación física en el control. Si resulta difícil mezclar dos traslaciones, opción alternativa futura: apuntar con orientación/ray del control y cargar solo con tirón hacia atrás, conservando el gesto principal si resulta intuitivo.

### 5.3 Aclaraciones técnicas

- No usar la velocidad instantánea de la mano ni un golpe libre sin restricción como fuente principal; usar **desplazamiento limitado**, más reproducible.
- Desacoplar lectura de controles y cálculo puro (`ShotGestureInterpreter`) de aplicación de fuerza (`BallShooter`).
- Capturar inputs en `Update`, aplicar fuerza una vez a través de la física (`FixedUpdate` o cola controlada), registrar el golpe una sola vez.
- Cancelación segura si se pierde seguimiento del control, la aplicación pierde foco o hay cambio de estado.
- No aceptar nuevo impulso mientras no se declare reposo.

## 6. Física y detección de reposo

- Esferas físicas con `Rigidbody` dinámico, `SphereCollider`, `PhysicMaterial` según modalidad/superficie.
- Movimiento principal con impulsos reales y colisiones. No trasladar con `transform.position` durante un movimiento físico normal.
- Gravedad activada; mesa y pistas con colisionadores adecuados. Ajustar fricción y rebote experimentalmente.
- Activar interpolación para una apariencia más suave y un modo de detección de colisiones apropiado a la velocidad / tamaño.
- Evaluar `Rigidbody.linearVelocity.magnitude` y `angularVelocity.magnitude` (API de Unity 6, verificar versión local) con umbrales configurables durante **al menos 0.75 s continuos**.
- Billar: comprobar reposo de **todas las bolas activas**, no solo la blanca. Golf: bola activa y obstáculos móviles relevantes (si se incorporan).
- Añadir *timeout* de seguridad configurable para casos de movimiento perpetuo; en ese caso estabilizar con criterio claro, registrar aviso y permitir reinicio, sin permitir doble tiro.

## 7. Modalidad A: Billar — Pocket Challenge

### Concepto del MVP

- Mesa de billar sencilla con **6 troneras** y bordes con colisión; bola blanca que controla el jugador y **3 bolas objetivo** con posiciones conocidas.
- Objetivo: meter las 3 bolas objetivo en cualquier tronera usando el menor número de tiros.
- Una bola objetivo embocada se desactiva o se retira del tablero, aumenta el conteo y reproduce feedback.
- Bola blanca embocada = **scratch/falta simplificada**: añadir 1 golpe de penalización y restaurarla en una posición segura predeterminada, cuando termine la simulación del golpe. Nunca reposicionar dentro de otra bola.
- Todas las bolas se mueven físicamente después de cada golpe; no ofrecer el siguiente turno hasta que estén en reposo.
- Cuando todas las bolas objetivo están embocadas, `Victory`. Mostrar golpes realizados y penalizaciones.
- Se permiten múltiples tiros, sin límite rígido ni turnos adversarios para el MVP. Las reglas oficiales de billar no forman parte del MVP.

### Vista / retos particulares

- `BallAimView` sobre la bola blanca, no sobre una bola objetivo. Señalar orientación de disparo y troneras.
- `PlanningAnchor` y `SpectatorAnchor` elevados que permitan ver toda la mesa.
- Pockets: triggers colocados **debajo del plano de juego** o geometría equivalente; asegurar que solo se considere embocada cuando la bola realmente cae en la tronera.
- Proteger contra colisión accidental con una bola recién reposicionada.

### Extensiones opcionales

- Segundo desafío con 5 bolas y nueva distribución; puntuación por rango de golpes; rebotes especiales; colores y numeración.

## 8. Modalidad B: Mini Golf / Puzzle

### Concepto del MVP

- Bola controlada por un solo jugador, recorriendo un nivel hasta llegar a un hoyo físico en la plataforma alta.
- Física: paredes, rampas, plano de salida, superficies con fricción o rebote diferenciados y al menos un peligro (hueco / caída de plataforma).
- Al terminar el tiro, la bola debe quedar dentro del hoyo y completamente por debajo del borde para pasar a `Victory`.
- En caso de caída fuera del circuito: volver al **último punto seguro** predefinido y sumar un golpe de penalización; volver a `Planning` con fundido.
- Golpes ilimitados en MVP con puntuación basada en intentos; opcional par esperado.

### Niveles sugeridos

- **Golf_01 — Introducción:** recta, curva/pared lateral, rampa suave, meta. Enseña relación entre potencia y desplazamiento.
- **Golf_02 — Selección de trayectoria:** bifurcación entre ruta directa difícil y ruta larga segura; superficies de baja/alta fricción, obstáculo central y posibilidad de rebote.

Cada nivel declara `BallSpawn`, `PlanningAnchor`, `SpectatorAnchor`, `GoalTrigger`, `SafeRespawn`, zonas de caída y obstáculos en GameObjects/prefabs configurables. Desarrollar primero Golf_01.

## 9. UI, audio y feedback

### Pantallas

- `MainMenu`: Jugar Billar, Jugar Mini Golf, Ajustes, Salir (salir del juego en build, cerrar menú en editor).
- `GameHUD`: modo, golpes, estado/temporizador de planificación, barra de potencia, retícula o flecha de dirección.
- `PauseMenu`: Continuar, Reiniciar nivel, Ajustes, Menú principal.
- `VictoryPanel`: resultado, Reintentar, Siguiente nivel si existe, Menú.
- `ComfortSettings`: modo de observación `StaticSpectator` / `BallFollow`, viñeta opcional, tiempo de planificación (5, 10, 15 s; inicialmente 10), volumen.

Usar UI world-space con tamaño cómodo; evitar HUD pegado a la cara o información crítica demasiado periférica. Texto visible en español; nombres de clases, APIs y comentarios de código en inglés. No se requiere localización multilenguaje.

### Feedback mínimo

- Confirmación visual del inicio de gesto y dirección/potencia.
- Sonido corto en disparo, choque y objetivo. Vibración discreta opcional al disparar y embocar, con API XR compatible.
- Fundidos por transiciones. No usar sacudida de cámara para simular impactos.

## 10. Tecnología y configuración

- **Unity 6** en una versión estable instalada por el desarrollador (no actualizar automáticamente el proyecto). C#.
- **Universal Render Pipeline (URP)**, **OpenXR**, **XR Interaction Toolkit**, **Input System**; usar versiones compatibles con Unity instalado y verificadas en `Packages/manifest.json`.
- **XR Origin** del XRI, acciones input-based, Starter Assets si están disponibles y compatibles.
- **Blender** para assets low-poly/hard-surface sencillos; exportación FBX o glTF si existe pipeline configurado. Respetar escala, ejes, origen y pivotes. No exigir modelos para completar mecánicas.
- **Visor Meta Quest confirmado como plataforma objetivo**, modelo específico todavía desconocido. No sustituir Quest/Android por Vive o PCVR. Implementar ya con simulador del Editor; validar versión Android en hardware cuando esté disponible.
- Previsualización en Editor con **XR Interaction Simulator (XRI 3.6, no Legacy)** para HMD y controles simulados y, además, **Desktop Debug Input** con panel de ángulo/potencia/disparo para pruebas rápidas del núcleo de física. Ambos deben alimentar los mismos sistemas compartidos.
- Git con commits frecuentes. Carpetas `Library/`, `Temp/`, `Logs/`, `Obj/`, `Build/` fuera de control de versiones; conservar `Assets`, `Packages`, `ProjectSettings`, archivos `.meta`.

### Arquitectura deseada (orientativa, adaptar al repositorio)

```text
Assets/
  _SphereShotVR/
    Scenes/
      MainMenu.unity
      Billiards_01.unity
      Golf_01.unity
      Golf_02.unity             # solo si se llega a la expansión
    Scripts/
      Core/                    # estados, sesión, nivel, servicios
      XR/                      # seguimiento/orígenes, inputs, cámaras, fade
      Gameplay/                # ShotGestureInterpreter, BallShooter, BallRestDetector
      Billiards/               # troneras, bolas objetivo, reglas
      MiniGolf/                # meta, hazards, respawn, superficies
      UI/                      # menú, HUD, ajustes
      Data/                    # ScriptableObjects de configuración
      Editor/                  # utilidades para crear/configurar prototipos
      Tests/                   # EditMode, PlayMode si disponibles
    Prefabs/
      Shared/
      Billiards/
      MiniGolf/
    Materials/
    PhysicsMaterials/
    Models/
    Audio/
    Input/
    Settings/
Docs/
  PROJECT_SPEC.md
  IMPLEMENTATION_PLAN.md
AGENTS.md
```

**No obligar** a que todos los archivos existan en la fase inicial. Conservar nombres y separar responsabilidades cuando se creen.

### Responsabilidades sugeridas por componente

| Componente | Responsabilidad |
|---|---|
| `GameFlowController` | máquina de estados y autorización de entradas/transiciones |
| `GameModeController` / interfaz | reglas específicas de Billar/Golf |
| `TurnCoordinator` | planificación, apuntado, movimiento, reposo y puntuación |
| `XRViewCoordinator` | elección de modo de cámara, poses de anchors, traslaciones del XR Origin |
| `ScreenFadeController` | fade entre puntos de vista sin bloquear HMD tracking |
| `ShotGestureInterpreter` | convertir poses del control a dirección/potencia |
| `BallShooter` | aplicar impulso físico de forma validada |
| `BallRestDetector` | reposo estable, con soporte para varias bolas |
| `BilliardsRules`, `PocketTrigger` | conteos, embocar, scratch, victoria |
| `GolfRules`, `GolfCup`, `GolfZone` | meta, puntos seguros, caídas, victoria |
| `HUDController`, `SettingsController` | UI y opciones de confort |
| `LevelConfig` | valores serializables por modo y/o escena |

**Sugerencia:** usar `ScriptableObject` para parámetros del tiro y confort, componentes MonoBehaviour para elementos del mundo y eventos o interfaces para coordinación. Evitar `FindObjectOfType` en cada frame y referencias rígidas entre escenas.

## 11. Parámetros iniciales (provisionales, no valores finales)

| Parámetro | Inicial | Nota |
|---|---:|---|
| Tiempo de planificación | 10 s | permite omitir, opciones 5/10/15 |
| Fade de transición | 0.35 s | probar 0.25–0.5 s |
| Ventana de reposo | 0.75 s | después de cumplir umbrales de velocidad |
| Umbral velocidad lineal | 0.05 m/s | calibrar con escala/física |
| Umbral angular | 0.5 rad/s | calibrar sin bloquear rodadura ligera indefinida |
| Pullback mínimo (deadzone) | 0.03 m | evitar tiros accidentales |
| Pullback máximo | 0.30 m | gesto corto y accesible |
| Desplazamiento lateral máximo | 0.20 m | mapea a ±45° |
| Dirección lateral máxima | ±45° | respecto a yaw inicial, recentrar según sea necesario |
| Potencia mínima permitida | 0.08 | cancelación si inferior |
| Modo de observación | StaticSpectator | confort |
| Reintento/scratch Golf | +1 golpe penalización | más golpe efectuado previamente |
| Scratch Billar | +1 golpe penalización | más golpe efectuado previamente |

Impulsos, fricción, gravedad, tamaño de bolas y material físico se configuran **por modalidad** y deben calibrarse en el Editor. No copiar ciegamente física real de billar a la del golf.

## 12. Aceptación, pruebas y calidad

### Pruebas compartidas

1. Menú carga correctamente cada modalidad y regresa al menú sin excepciones.
2. Al iniciar y **antes de cada tiro** aparece Planning por ~10 s o hasta Skip.
3. El paso a Aiming ocurre mediante fade, mirando desde cerca de la bola.
4. El gesto lateral modifica dirección de forma monótona; pullback modifica potencia de forma monótona; trigger sin suficiente pull no dispara.
5. Un ciclo de trigger válido prepara el disparo, coloca primero la vista de observación, aplica **solo un** impulso y suma **solo un** golpe al marcador; nunca se mueve la bola durante el fundido.
6. Ningún tiro se acepta mientras se mueven los cuerpos ni durante cambios de vista.
7. `StaticSpectator` permanece en un punto base fijo durante movimiento y conserva tracking del HMD.
8. `BallFollow` sigue traslación, no hereda rotación de bola ni mueve artificialmente pitch/roll.
9. Todas las teletransiciones tienen fundido y no dejan cámaras/audio listeners duplicados.
10. Tras reposo, las reglas producen Victory o **nueva Planning**, no Aiming directo.
11. Pausar/reiniciar no duplica callbacks, efectos físicos ni listeners de input.

### Billar

- Las bolas chocan físicamente, troneras detectan caída real, blanco embocado regresa a un lugar seguro, puntuación se actualiza y 3 bolas objetivo embocadas producen victoria.
- Para el reposo se consideran todas las bolas aún activas.

### Mini Golf

- Colisiones/rampas funcionan, GoalTrigger finaliza, caídas restauran en SafeRespawn con penalización y el conteo de golpes no se duplica.

### Validación técnica

- Al menos pruebas de unidades EditMode para mapeo matemático del gesto, límites de potencia y reglas de puntuación.
- Al menos un recorrido completo por ambos modos en Play Mode.
- Al menos una sesión en visor real para comprobar: comodidad, UI legible, input 6DoF, fundidos, rendimiento y mareo. Anotar incidencias.
- Las clases deben compilar en la versión instalada; **si no se dispone de Unity Editor**, el agente debe decir qué NO pudo verificar y proporcionar instrucciones concretas de montaje manual.

## 13. Arte, Blender y alcance de assets

Estética: **low-poly / laboratorio de pruebas limpio**, materiales diferenciados para la mesa, pista y superficies; evitar texturas complejas.

| Asset | Herramienta / prioridad |
|---|---|
| Mesa, bordes y troneras | prototipo con primitivas Unity; Blender opcional para versión visual final; colisiones separadas |
| Bolas | Sphere de Unity; colores/números con material sencillo |
| Pistas y rampas Golf | cubos, planos y prismas extruidos en Blender o ProBuilder |
| Obstáculos estáticos | cubos, cilindros, plataformas, postes |
| Objetivo Golf | copa con paredes y fondo físicos; la meta de escena fija su posición |
| Plataforma de observación | geometría simple de referencia espacial |
| Menú/indicadores | Canvas world-space e iconos simples |

Aprender exclusivamente navegación, transformaciones, Object/Edit Mode, Extrude, Loop Cut, Bevel, modificadores básicos, origen/pivote, escalas, normales, export FBX y prueba en Unity. Preferir ~1–2 h de práctica por asset a tutoriales largos.

## 14. Decisiones pendientes (no deben bloquear fase 1)

- **Headset exacto** (Quest 2, 3, 3S o Pro) y revisión precisa `6000.6.x`: por confirmar inspeccionando `ProjectSettings/ProjectVersion.txt` y dispositivo. Plataforma final **confirmada: Meta Quest standalone (Android)**; no bloquear la configuración inicial por desconocer el modelo.
- Versiones concretas efectivamente instaladas y verificadas en `Packages/manifest.json` y `packages-lock.json`; la base objetivo es Unity **6.6**, con versiones estables de referencia en `Docs/META_QUEST_SETUP.md`.
- Mano dominante por defecto (propuesta: derecha).
- Punto exacto de vista cercano a la bola, escalas cómodas y máxima fuerza, a calibrar.
- Si el usuario prefiere la planificación vista desde arriba real o un tablero holográfico como alternativa de accesibilidad (MVP: anchor elevado).
- Si hay tiempo para Golf_02 y para un segundo desafío de Billar.

## 15. Referencias técnicas (oficiales, Unity 6.6 / Meta Quest)

La guía operativa con enlaces específicos y versiones se encuentra en `Docs/META_QUEST_SETUP.md`. Referencias principales:

- Unity 6.6 — Perfil Meta Quest: https://docs.unity.com/en-us/engine/6000.6/manual/xr/configuring-project-for/meta-quest-develop/build-profile
- Unity 6.6 — Valores predeterminados del perfil: https://docs.unity.com/en-us/engine/6000.6/manual/xr/configuring-project-for/meta-quest-develop/build-profile-settings
- Unity 6.6 — Escena XR: https://docs.unity.com/en-us/engine/6000.6/manual/xr/configuring-project-for/scene-setup
- Unity 6.6 — Entrada XR: https://docs.unity.com/en-us/engine/6000.6/manual/xr/configuring-project-for/scene-setup/input-overview
- Meta — Software/Quest/Developer Mode: https://developers.meta.com/vr/documentation/unity/unity-software-setup/
- Meta — Opciones de proveedor XR: https://developers.meta.com/vr/documentation/unity/unity-xr-plugin/
- Unity Learn — Reducing Motion Sickness with XRI: https://learn.unity.com/tutorial/reducing-motion-sickness-with-xri-toolkit
- OpenAI Codex — AGENTS.md: https://developers.openai.com/codex/guides/agents-md

---

**Criterio general:** entregar primero **un ciclo completo jugable de cada juego en Editor** usando simulación XR y controles de escritorio; después, en cuanto haya visor, validar e instalar el APK Quest. Solo al final aumentar arte o niveles. No sacrificar confort y estabilidad por features adicionales.
