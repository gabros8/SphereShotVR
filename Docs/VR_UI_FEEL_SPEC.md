# SphereShot VR — Especificación de UI espacial y game feel

**Versión:** 0.4 · **Fecha:** 25 noviembre 2026 · **Estado:** estilos visuales por escoger, arquitectura funcional acordada. **No tocar mecánicas de prompts 0–4 salvo integración mínima.**

## Principios de UI para VR

1. **UI final de juego = Unity uGUI Canvas World Space**, con TextMeshPro/SDF para tipografía legible. Prohibido depender de `Screen Space Overlay` como HUD final en HMD. Si la app ya usa otros sistemas, auditarlos antes de cambiar.
2. Un **solo EventSystem**, con `XR UI Input Module` y `Tracked Device Graphic Raycaster` en cada Canvas interactivo; interacción con `XR Ray Interactor`/Near-Far Interactor según versión instalada de XRI. No duplicar Input Modules o `XR Origin`.
3. Ubicación de paneles: comenzar probando una distancia de **1.2–2.0 m** del usuario para menús de lectura; no poner texto extenso <0.5 m del HMD. Los valores deben ajustarse con Quest real; no son garantía automática. Colocar el centro cerca del eje visual, con paneles grandes y botones espaciados.
4. Menús **anclados al mundo al abrirse**, no siguiendo rígidamente la cabeza en cada frame. Si hace falta recenter, hacerlo manualmente o con transición suave/fade, no con teletransportes espontáneos.
5. El seguimiento físico completo del HMD (yaw/pitch/roll) se mantiene intacto. Jamás rotar, inclinar, sacudir, hacer zoom ni animar el FOV del rig/cámara para UI o impactos.
6. Usar un solo flujo de datos de juego (`GameFlowController`, reglas de billar/minigolf, opciones de confort, score) y presentadores UI desacoplados. `DesktopShotInput` conserva su panel de depuración exclusivamente Editor; UI real no debe depender de él.
7. Compatibilidad de pruebas: XR Interaction Simulator (raycast 6DoF) **y** ratón para pruebas editor. Mostrar foco/hover/pressed claramente; prevenir que click en UI genere un disparo simultáneo. No modificar Input Actions compartidas de forma unilateral.
8. No usar UI flotante durante movimiento de bola que tape la escena. En `Moving/Settling`, ocultar controles de disparo; permitir pausa/configuración sin interferir con física/cámara.

## Interfaz requerida y dónde colocarla

| Vista/pantalla | Contenido | Posición recomendada | Interacción |
|---|---|---|---|
| Menú principal | Billar, Mini Golf, Ajustes, Salir | Gran panel World Space frontal en cuarto/vestíbulo | Rayo control + click PC |
| Planning | Texto `Planifica tu tiro`, cuenta atrás 10 s, `Continuar` | Panel World Space cerca de zona visible desde vista alta; no en bordes | Botón, conteo; no bloquear exploración |
| Aiming | Golpes, objetivo, indicador direccional, potencia (sin bloquear visión frontal) | Indicador ligero en mundo/objeto o panel desplazado, no HUD pegado al HMD | Valores del `ShotCommand` y eventos de input |
| Pause / Opciones | Reanudar, Reiniciar, Menú, modo cámara, audio, temporizador | Panel World Space anclado al mundo al abrir | Botón dedicado y click XR/PC |
| Resultado | Completado, tiros, objetivo, repetir, volver | Panel World Space centrado al terminar | Botón XR y mouse |
| Marcador diegético | Billar: pequeña pizarra cercana; Mini Golf: letrero o juguete | Objeto del escenario como referencia opcional | Solo lectura, no sustituye menú legible |

**Criterios de aceptación de navegación:** el jugador inicia ambos juegos, ve el estado de cada tiro, consulta puntuación, pausa/reanuda, cambia opción StaticSpectator/BallFollow, reinicia, termina y vuelve al menú tanto en PC como con XR Simulator; menús nunca bloquean botones de otras escenas; ninguna pantalla requiere buscar objetos de Inspector.

## Propuestas de estética (no seleccionar automáticamente)

### A — Diegética / temática

- **Billar:** marcador de pizarra, botones de madera, bordes metálicos oscuros, tipografía clara y pocos colores.
- **Mini Golf:** señaléticas tipo juguetes, botones de bloques, tarjeta de cartón/papel, colores pastel.
- Ventaja: gran integración con el entorno. Riesgo: muchas variantes y pequeños elementos, menos tiempo de test. Mantener panel de pausa accesible.

### B — Panel flotante minimalista

- Fondo neutral oscuro semitransparente, tarjetas planas, botones grandes, texto blanco, acento verde para billar y turquesa/amarillo para mini golf.
- Ventaja: rápido, legible, reutilizable, simple de portar a Quest. Riesgo: menos personalidad si se deja sin sonidos ni microinteracciones.

### C — Híbrida (recomendación inicial, pendiente de aprobación)

- **Menú, pausa y resultados:** panel limpio World Space estilizado.
- **Marcador de tiros y objetivos:** objetos temáticos en escena (pizarra para billar, cartel de bloques para golf).
- **Apuntado/potencia:** indicador minimalista específico de cada modo; se oculta al disparar.
- Ventaja: equilibrio entre identidad y funcionalidad. Riesgo: algo más de trabajo que B, menos que A.

### Reglas visuales comunes

- Máximo 2 tipografías; tamaño en metros/ángulo legible en visor (probar, no confiar en preview de monitor).
- Botones grandes, relieve/estados hover/pressed/disabled, contraste alto, iconos con texto, nunca solo color para estado.
- Animaciones cortas de escala/alpha en el **elemento de UI**, no en la cámara; transiciones con fade preexistente cuando reposicionar el rig.
- Evitar transparencias acumuladas, bloom agresivo, movimiento constante y elementos en periferia.
- Paletas iniciales: Billar madera nogal / verde tapete / crema; Golf verde menta / azul pastel / coral / crema. No tomar colores como definitivo hasta que el usuario elija estilo.

## FEEL — Alcance y seguridad XR

El usuario compró FEEL (More Mountains). Puede estar importado o pendiente: **Codex debe inspeccionar el proyecto**; si el asset no existe, preparar un adaptador sin dependencia, listar pasos para importarlo legítimamente desde la cuenta del usuario y terminar sin errores. FEEL documenta `MMF_Player`, efectos de audio, partículas, transform de GameObject/UI, luz, fade, etc. La versión del asset y compatibilidad se verifican en el proyecto y con la documentación actual, no se suponen.

### Eventos y efectos recomendados

| Evento de gameplay | FEEL recomendado | Evitar | Prioridad |
|---|---|---|---|
| Inicio de carga de tiro | Pulso leve del indicador y sonido suave de preparación | Cambio FOV, vibración constante | P1 |
| Potencia lista | Actualizar indicador de barra/color, audio corto opcional | Destellos repetidos | P1 |
| Disparo válido | Audio espacial breve en bola/mesa, pulso del indicador/objeto, partículas discretas en punto de contacto | Camera Shake / Zoom HMD | P0 |
| Colisión bola-bola/banda | Sonido espacial con intensidad proporcional a la velocidad relativa; emisión mínima si fuerte | Sonar en cada microcolisión, partículas masivas | P0 |
| Bola embocada | Sonido distinto, partículas/pulso corto alrededor tronera, marcador actualizado | Alterar la cámara | P0 |
| Objetivo Mini Golf | Sonido alegre, pequeñas estrellas/confeti cerca del hoyo, pulso del banderín | Burst grande y persistente | P0 |
| Hover / botón UI | Pequeña animación en **botón**, sonido opcional; pressed confirmación | Desplazar panel/cámara | P0 |
| Victoria | Secuencia corta: audio + pulsación/escala en panel de resultado + partículas muy escasas | Flashes intensos y pantalla llena | P1 |
| Reinicio/Pausa | Sonido y transición alpha breve del menú | Pausar audios globales sin limpiar | P1 |

### Arquitectura de integración

- Mantener evento de juego independiente de FEEL. Ej.: `ShotFired`, `BallCollision`, `BallPocketed`, `GolfGoalReached`, `UIHover`, `UIClick`, `Victory`.
- Añadir `GameFeedbackAdapter` o `FeedbackDirector` serializable que reciba esos eventos y active referencias `MMF_Player` desde Inspector (sin modificar `GameFlowController` más de lo indispensable). Si el asset no está instalado, usar interfaz + implementación NoOp para no romper compilación; se puede usar asmdef condicional si realmente conviene.
- Prefabs `Feedbacks/Shot`, `Feedbacks/Collision`, `Feedbacks/Pocket`, `Feedbacks/Goal`, `Feedbacks/UI_Click`, `Feedbacks/Win`.
- Configurar **AudioSource espacial** en objetos del mundo; AudioListener único en cámara XR. Variar 2–4 clips y pitch/volumen moderadamente para evitar monotonía; limitar instancias simultáneas y cool-down para bola-banda.
- Efectos gráficos mediante partículas simples de Unity o FEEL manejándolas; no exigir VFX Graph. Preferir pooling si un efecto se repite. Guardar presets/prefabs, no recrear un sistema por cada objeto.
- **Hápticos Meta Quest:** usar capa propia `IXRHapticService`/API XR u OpenXR que verifique soporte. Los feedbacks Nice Vibrations de FEEL se documentan para móviles/gamepads y NO se asume que son plug-and-play con Quest Touch. Hasta tener visor: API disponible pero prueba física pendiente.

### Prohibiciones VR / rendimiento

- No Camera Shake, Cinemachine Impulse aplicado al rig HMD, Zoom, FOV feedback, Dutch, roll, tilt ni animaciones de transform de la cámara HMD durante gameplay.
- Evitar por defecto Motion Blur, Chromatic Aberration, Depth of Field y flashes de pantalla; reducir bloom si se usa. El propio autor de FEEL advierte que postprocesado puede ser costoso en móviles y FEEL no abarata efectos nativos.
- Sin explosiones de partículas grandes, luces dinámicas frecuentes, materiales transparentes apilados, audio que se dispara decenas de veces por segundo ni generación/destrucción constante de prefabs para cada microimpacto.
- Objetivo rendimiento: mantener cadencia de visor (p. ej. 72 Hz según dispositivo), y medir FPS/frametime **en Quest real**; no certificar 72/90 FPS basándose en Play Mode de PC.

## Pruebas mínimas de regresión

1. Abrir MainMenu y navegar a ambos modos con XR Interaction Simulator y con mouse (cuando sea posible con la configuración existente), sin EventSystems duplicados.
2. En Planning, ver contador y activar `Continuar`; al pasar a Aiming, panel de potencia, orientación y puntaje legibles.
3. Al disparar, UI no ejecuta click/disparo accidental, feedback de impacto reproducible, sin movimiento de cámara añadido.
4. Ver a la bola mientras corre StaticSpectator; al terminar mover a vista Planning. Alternativa BallFollow sigue sin heredar roll/pitch.
5. Bolas embocadas incrementan score adecuado; Golf finaliza; victoria abre resultados accesibles.
6. Pausar/reanudar no deja secuencias FEEL huérfanas; reiniciar limpia FX y conserva física correcta.
7. FEEL ausente/import incompleto: el proyecto sigue compilando en una rama o configuración preparada; si no se puede garantizar, reportar el bloqueo con exactitud.
8. APK, haptics, claridad estereoscópica, confort y rendimiento físico: solo **validado** cuando se prueba con Quest.

## FEEL 6.4 en Billar y Mini Golf

SphereShot crea los `MMF_Player` en Play Mode al detectar FEEL. No hace falta editar las escenas ni crear un prefab. El objeto persistente `Game Feedback` contiene los emisores. En el Inspector, sus hijos para impacto, tronera, meta y victoria aparecen al reproducirse por primera vez. Las animaciones se crean en el widget correspondiente. [MMF_Player](https://feel-docs.moremountains.com/mmf-player.html) · [Catálogo de feedbacks](https://feel-docs.moremountains.com/list_mmfeedbacks.html)

| Evento | Feedback en FEEL | Prueba en Game view |
|---|---|---|
| Disparo | `AudioSource` 3D, `Particles Play` y `Scale` en la barra de potencia | El golpe y las partículas coinciden con el impulso. El pulso aparece al aceptar el tiro. |
| Impacto | `AudioSource` 3D con intensidad según la componente normal de la velocidad relativa. `Particles Play` desde 2.4 m/s | Tira contra una banda o contra otra bola. Compara dos tiros a distinta potencia. El mínimo sonoro es 0.8 m/s y hay 0.10 s entre efectos de este tipo. |
| Bola objetivo embocada | `AudioSource` 3D y ráfaga ámbar en la tronera. `Scale` en el texto del marcador | El efecto se repite por cada bola objetivo confirmada y el texto refleja el conteo actual. |
| Meta de Mini Golf | `AudioSource` 2D al mostrar el resultado, `Particles Play` en la meta y `Scale` en el título | La bola debe caer y terminar dentro de la copa. La confirmación de Golf usa un solo sonido. |
| Victoria de Billar | `AudioSource` 2D para la secuencia breve y `Scale` en el título de resultados | Emboca el último objetivo. Espera a que aparezca el panel y comprueba la secuencia. |
| Botón espacial | Escala local acotada a +1 % en hover y -1.5 % al pulsar. `AudioSource` 2D de FEEL al confirmar | Apunta, pulsa y suelta con mouse o XR simulado. La transición de color sigue la configuración de uGUI por tema. |

Los emisores y sistemas de partículas se reutilizan. Cada efecto espacial tiene un solo emisor y se limpia al reiniciar o cambiar de escena. La amplitud de volumen se calcula a partir de la velocidad de impacto y se pasa como intensidad al `MMF_Player`. La detección de bola objetivo y de victoria sigue en las reglas. El servicio de hápticos sigue separado y pendiente de validar en Quest.

### Inspector y diagnóstico en Play Mode

1. Entra en Play Mode desde `MainMenu`. Comprueba que `Mute Audio` esté apagado en Game view y que el volumen del juego esté por encima de 0 % en Ajustes.
2. Ejecuta `SphereShot VR > Feedback > Probar audio y partículas`. Busca `Salida del disparo: MMF_Player` y `Salida del clic: MMF_Player` en Console. El diagnóstico reproduce los efectos de muestra y deja los contadores de eventos de juego intactos.
3. Haz un tiro en cada juego y comprueba los efectos de la tabla. Selecciona `Game Feedback` en la escena `DontDestroyOnLoad` durante Play Mode para ver los `MMF_Player` y sus referencias. Repite un tiro y reinicia durante el movimiento para comprobar la limpieza de efectos.
4. Los clips provisionales se encuentran en `Assets/_SphereShotVR/Resources/SphereShotFeedback`. Si ya tienes un `Feedback.prefab` allí, sus eventos de disparo y clic enlazados se respetan. Para probar la configuración automática completa, deja esos dos campos vacíos. Si FEEL falta, siguen disponibles los sonidos y partículas nativos, la animación base de botones y el pulso nativo de potencia.

## Referencias oficiales

- Unity XRI UI ejemplo: https://github.com/Unity-Technologies/XR-Interaction-Toolkit-Examples/blob/main/Documentation/UI-2D.md
- Unity XR UI setup: https://docs.unity.cn/Packages/com.unity.xr.interaction.toolkit%403.0/manual/ui-setup.html
- Meta Comfort: https://developers.meta.com/vr/design/comfort/
- Meta Display: https://developers.meta.com/vr/design/display/
- Meta Typography: https://developers.meta.com/vr/design/styles_typography/
- Feel documentation: https://feel-docs.moremountains.com/
- Feel feedback catalogue: https://feel-docs.moremountains.com/list_mmfeedbacks.html
- Unity OpenXR haptics input: https://docs.unity.cn/Packages/com.unity.xr.openxr%401.14/manual/input.html
