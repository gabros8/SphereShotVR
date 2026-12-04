# Instrucciones del proyecto para Codex CLI — SphereShot VR

**Idioma de trabajo:** responde al usuario en ESPAÑOL. Escribe las explicaciones, planes, informes, pasos del Inspector, mensajes de Git y preguntas en español. Mantén **nombres de clases, métodos, variables y comentarios XML/C# en inglés** para consistencia técnica; la interfaz del jugador será en español.

**Fecha de revisión:** 25 de noviembre de 2026. **Entrega objetivo:** finales de noviembre de 2026 (confirmar fecha exacta). Proyecto individual, Unity 6.6, Meta Quest como destino final; sin visor disponible todavía. **El usuario reporta que ejecutó los prompts 0 a 4**: NO asumir que cada función está verificada sin inspeccionar el proyecto. El prompt 5 (Quest real) se pospone. Ahora priorizar ARTE, UI XR Y GAME FEEL, sin romper las mecánicas existentes.

## Archivos que debes consultar antes de empezar

1. `Docs/PROJECT_SPEC.md`: reglas de ambos juegos y contrato funcional.
2. `Docs/DESKTOP_TESTING.md`: pruebas inmediatas SIN visor, simulación XR y entradas de depuración.
3. `Docs/IMPLEMENTATION_PLAN.md`: plan actualizado, etapas priorizadas y criterios de aceptación.
4. `Docs/META_QUEST_SETUP.md`: requisitos diferidos del APK de Meta Quest.
5. `Docs/CODEX_PROMPTS.md`: solicitudes por etapas que utilizará el usuario.
6. `Docs/ART_PRODUCTION_PLAN.md`: inventario prioritario de modelado Blender e importación.
7. `Docs/VR_UI_FEEL_SPEC.md`: arquitectura de UI VR/PC, estilos pendientes de elección y restricciones FEEL.
8. `Docs/CODEX_PROMPTS_POLISH.md`: prompts nuevos para la etapa de pulido.

Si alguno falta, informa y continúa con lo disponible. No inventes configuraciones ni resultados de ejecución.

## Prioridad máxima: jugabilidad hoy sin visor

- **No bloquear ninguna etapa de desarrollo por no tener Meta Quest física**. La validación en visor será una tarea separada, pendiente hasta que llegue el hardware.
- **Ruta A — XR Interaction Simulator** (XRI 3.6, sample oficial): simular HMD y controles 6DoF con teclado/mouse en Play Mode; utilizar el `XR Origin` y Input Actions compatibles con XRI.
- **Ruta B — Desktop Debug Input** (propia del juego): poder disparar, reiniciar y saltar planificación con parámetros de dirección/potencia configurables sin gestos XR, para depurar la física y lógica de juego rápidamente. La ruta B debe compartir `ShotCommand`, `BallShooter`, control de turnos y reglas con la ruta XR; NO crear una segunda lógica de juego.
- Para el modo escritorio, usar como propuesta un panel de depuración con sliders de yaw/potencia y botones `Disparar`, `Saltar planificación`, `Reiniciar`, además de atajos opcionales F5/F6/F7. Evitar atajos WASD, flechas, Tab y corchetes porque pertenecen al simulador XR. No crear controles que compitan o disparen dos veces.
- Los controles de escritorio existen **solo en Editor o Development Build para PC**; no deben habilitarse en el APK final Quest. Proteger con `#if UNITY_EDITOR` o `DEVELOPMENT_BUILD` de forma revisable y sin dejar referencias rotas en prefabs.
- Asegurar que el simulador se instancia **solo en Editor** en `Edit > Project Settings > XR Plug-in Management > XR Interaction Toolkit`, opción `Use XR Interaction Simulator in scenes` + `Instantiate in Editor Only`; no colocar además otra copia del prefab en escenas si ya se inyecta automáticamente.
- No usar `XR Device Simulator (Legacy)` como primera elección; tampoco instalar Meta XR All-in-One SDK, Meta XR Simulator o Mock HMD si XRI Simulator ya funciona.

## Requisitos funcionales (no negociar sin hablar con el usuario)

- Dos juegos: billar individual simplificado (blanca + tres objetivos y troneras) y mini golf/puzzle con rampa, obstáculos, meta y penalizaciones.
- En cada tiro: **Planning** en vista superior durante 10 s (omitir permitido), **Aiming** desde cerca de la bola, **ShotPreparing**, **Moving/Settling**, y nueva planificación o victoria.
- Control Quest definitivo: gesto físico del controlador 6DoF, desplazamiento lateral = dirección, desplazamiento hacia atrás = potencia, soltar gatillo = tiro válido. Usar pose relativa congelada al iniciar el gesto.
- Cámara de movimiento predeterminada: **StaticSpectator**, con traslado a punto fijo **antes** de aplicar el impulso. Alternativa: `BallFollow`, traslación sin heredar rotación de la bola. Fundidos entre posiciones.
- **Nunca bloquear seguimiento físico del HMD** ni forzar el `transform` de la cámara rastreada. Las rotaciones artificiales del XR Origin son solamente yaw; el visor conserva pitch, roll y yaw reales.
- Reutilizar un único conjunto de física, estados, HUD, input y transiciones para los dos minijuegos.

## Stack y límites técnicos

- Unity 6.6 (familia `6000.6.x`, leer `ProjectSettings/ProjectVersion.txt`), C#, URP, Input System, XR Plug-in Management, OpenXR, XR Interaction Toolkit, Meta Quest standalone Android como destino de entrega. Blender opcional para arte sencillo.
- En `Packages/manifest.json` y `packages-lock.json` inspeccionar versiones instaladas. No inventar número exacto de Unity, no imponer upgrades de paquetes sin autorización y no cambiar de render pipeline.
- Un solo XR Origin, una sola cámara HMD y un solo AudioListener por escena; tracking de controles por Input Actions. No incorporar Oculus Integration, `OVRCameraRig`, `OVRInput` ni SDK propietario si la funcionalidad se puede hacer con OpenXR/XRI.
- No convertir el proyecto final a PCVR: el simulador de Editor es una herramienta de desarrollo, no la plataforma de entrega.
- Mantener OpenXR activo para **Meta Quest/Android**. Si OpenXR en **Standalone/Windows** intenta inicializar un runtime XR físico inexistente y bloquea Play Mode, revisar **solo** la configuración de Standalone; no desactivar la configuración Android.
- Un `Rigidbody` dinámico para la bola, impulso `AddForce(..., ForceMode.Impulse)` en `FixedUpdate` o cola física consistente, detección de reposo robusta, validaciones de un solo tiro.
- Construir primero con primitivas Unity y materiales sencillos. Blender y modelos definitivos no bloquean las pruebas.
- Separar lectura de entrada (`IShotInputSource` o interfaz similar), interpretación de gesto XR, comando normalizado de disparo, aplicación de fuerza y máquina de estados. No mezclar teclado de depuración con el código de física.
- Los requisitos de prueba real (confort, estereoscopía, hápticos, gestos físicos, rendimiento térmico, APK ARM64) siguen **PENDIENTES** hasta probar con Meta Quest.

## Flujo de trabajo obligatorio

1. Inspecciona la estructura real antes de cambiar archivos. Si aún no hay proyecto, guía a crear uno con plantilla **VR** en Unity Hub (o Universal 3D + configuración XR), sin asumir escenas previas.
2. Explica qué archivos cambiarás y trabaja **solo en la etapa solicitada**. Pide autorización antes de añadir dependencias grandes o tocar `Packages`, `ProjectSettings` o sobrescribir escenas existentes.
3. Crea código compilable y pequeño. Si creas escenas/prefabs, prefiere scripts `Editor` fiables o instrucciones exactas en el Inspector en lugar de YAML manual frágil. Conserva `.meta`.
4. Tras implementar, proporciona pasos concretos en español: jerarquía de objetos, componentes, asignación de referencias, Input Actions, activación del simulador, acciones de prueba y errores a revisar.
5. Ejecuta únicamente las pruebas que tu entorno permita. Separa siempre los resultados **VERIFICADO EN EDITOR**, **REVISIÓN ESTÁTICA** y **PENDIENTE EN VISOR**. Nunca afirmes que probaste Unity o Quest sin hacerlo.
6. Actualiza `Docs/VALIDATION_NOTES.md` solo con evidencia real, errores encontrados y fecha. Mantén consistentes los documentos si una mecánica cambia.
7. Prioriza que Billar_01 y Golf_01 sean jugables antes de arte extra, más niveles, red, IA o características opcionales.

## Organización sugerida

```text
Assets/_SphereShotVR/
  Scenes/                 # XR_SmokeTest, Desktop_Prototype, MainMenu, Billiards_01, Golf_01
  Scripts/
    Core/                 # GameFlowController, estado y sesiones
    XR/                   # seguimiento, ShotGestureInterpreter, XRViewCoordinator, fade
    Input/                # IShotInputSource, XRShotInput, DesktopShotInput, ShotCommand
    Gameplay/             # BallShooter, BallRestDetector, física compartida
    Billiards/            # reglas y troneras
    MiniGolf/             # objetivo, peligros, respawn
    UI/                   # HUD, menú y panel de depuración
    Data/                 # configuraciones ScriptableObject
    Editor/               # scene builders, diagnóstico, solo Editor
    Tests/                # EditMode y PlayMode
  Prefabs/
  Materials/
  Input/
Docs/
  PROJECT_SPEC.md
  DESKTOP_TESTING.md
  IMPLEMENTATION_PLAN.md
  META_QUEST_SETUP.md
  CODEX_PROMPTS.md
  VALIDATION_NOTES.md
AGENTS.md
```

No crear toda la estructura de golpe si la fase no la necesita. `Assets`, `Packages`, `ProjectSettings` y `.meta` sí van en Git; excluir `Library`, `Temp`, `Logs`, `Obj`, `Build`, etc.

## Contrato de respuesta de Codex

Al terminar cada solicitud, responde en español con: **Resumen**, **Archivos creados/modificados**, **Configuración manual en Unity**, **Cómo probar hoy sin visor**, **Qué verificaste realmente**, **Qué queda pendiente para Quest** y **Próximo paso pequeño**. Evita generar cientos de líneas adicionales o funciones no solicitadas.


## Estado de la fase de pulido (25 de noviembre de 2026)

- El usuario **reporta** haber ejecutado prompts 0, 1, 2, 3 y 4. Antes de cualquier trabajo inspeccionar escenas, scripts y prefabs reales; **no reconstruir** el MVP desde cero ni dar por comprobadas todas las funciones por esta declaración.
- Prompt 5 de Quest real: **pendiente por ausencia temporal del visor**. No bloquear el arte ni la UI por ello.
- Nuevo trabajo: prompts independientes disponibles en `Docs/CODEX_PROMPTS_POLISH.md`; ejecutarlos por separado, explicar alcance y respetar escena/prefabs.
- UI para VR: `Canvas` de Unity uGUI **World Space**, raycast para dispositivos XR con `Tracked Device Graphic Raycaster` y `XR UI Input Module` dentro de **un solo EventSystem** (revisar prefabs ya instalados antes de crear otro); texto TMP; botones grandes y legibles; probar tanto con XR Interaction Simulator como con mouse en PC. Mantener herramientas de depuración separadas de UI final.
- Nunca convertir `Screen Space Overlay` en menú de juego VR. No ubicar menús persistentemente pegados a HMD ni sacudirlos; situarlos a distancia cómoda, bloquearlos en el mundo mientras están abiertos y reposicionarlos solo al abrir/transicionar mediante fade. No forzar seguimiento/tracking del HMD.
- La **estética UI aún NO está decidida por el usuario**. Crear en primera instancia estructura compartida y temas intercambiables, no escoger unilateralmente paleta definitiva. Ofrecer tres temas: sala clásica, juguetería pastel, híbrido neutro con acentos por juego.
- FEEL es un asset **comprado por el usuario**, puede necesitar importación manual desde Asset Store en Unity. NO descargarlo por otros medios ni reescribir su código fuente; usar `MMF_Player` si está presente. Primero respaldo/commit y revisión de compilación, luego integrar mediante adaptador desacoplado para que el juego funcione incluso si FEEL falta temporalmente.
- En XR **prohibido sacudir, inclinar, rotar, modificar FOV, zoom, motion blur o desplazar rápidamente la cámara HMD como feedback de impactos**; FEEL solo debe controlar elementos 3D, UI, audio y partículas de baja carga (y fade de transición si es seguro y ya existe infraestructura).
- No asumir que los `Nice Vibrations`/haptics de FEEL sirven automáticamente para Quest Touch. Mantener API XR/OpenXR propia con interfaz de vibración; validar únicamente en visor real.
- No usar postprocess costoso o docenas de partículas/luces dinámicas en Quest standalone. Limitar emisiones en colisiones, reutilizar efectos y materiales, iluminación preferentemente baked.
- Arte: importar FBX low-poly modular, aplicar transformaciones, crear collider simplificado por objeto, distinguir la mesa/pistas físicas de sus mallas decorativas, no modificar parámetros/funciones de física salvo que el usuario lo solicite y se justifique.
