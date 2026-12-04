# Prompts en español para Codex CLI — SphereShot VR

**Uso:** colocar este paquete en la raíz del proyecto Unity y abrir `codex` desde dicha raíz. Ejecutar **un prompt a la vez**. Codex deberá consultar `AGENTS.md` automáticamente, pero cada prompt recuerda leer los documentos pertinentes. Los nombres de clases C# se mantienen en inglés.

## Prompt 0 — Inspección y escena XR simulada (EJECUTAR PRIMERO)

```text
Lee AGENTS.md, Docs/PROJECT_SPEC.md, Docs/DESKTOP_TESTING.md y Docs/IMPLEMENTATION_PLAN.md.
Estoy trabajando con Unity 6.6, en un proyecto nuevo para Meta Quest, pero NO tengo acceso a las gafas todavía. Responde siempre en español.

Implementa SOLO la etapa 0: primero inspecciona lo que ya existe (versión exacta de Unity, paquetes, escenas, URP, XR Origin y configuración OpenXR). No inventes que tienes acceso al Editor. Si el proyecto está vacío, prepara únicamente lo mínimo para una escena XR_SmokeTest, preferiblemente con una herramienta de Editor de Unity que cree la escena de forma segura. Necesito usar XR Interaction Simulator de XR Interaction Toolkit para simular HMD y controles con teclado/mouse en Play Mode.

NO instales Meta XR All-in-One SDK, NO uses XR Device Simulator (Legacy), NO modifiques paquetes ni ajustes globales sin explicar primero por qué, NO requieras un visor real para dar por válida la simulación de Editor.

Al terminar, dame instrucciones exactas en español de los menús, Samples, componentes, Input Actions y configuraciones del Inspector; dime cómo reproducir el movimiento del HMD y del control derecho en Game view, qué errores revisar y qué comprobaste realmente.
```

## Prompt 1 — Física y disparo desde PC (SIN esperar al visor)

```text
Lee AGENTS.md, Docs/PROJECT_SPEC.md, Docs/DESKTOP_TESTING.md y Docs/IMPLEMENTATION_PLAN.md. Implementa SOLO la etapa 1.

Necesito poder jugar y probar disparos HOY sin Meta Quest: crea la arquitectura mínima ShotCommand / interfaz de fuente de input / BallShooter / BallRestDetector y un DesktopShotInput limitado al Editor con un pequeño panel para variar ángulo horizontal y potencia, botón Disparar, reiniciar y estado visible. No necesito que el teclado emule físicamente cada gesto de controlador para estas pruebas.

La física de la bola y la detección de reposo deben ser únicas y reutilizables por el futuro input del controlador XR. Evita colisiones de atajos con XR Interaction Simulator (WASD, Tab, flechas, corchetes). Propón F5/F6/F7 solo como atajos opcionales; el panel con mouse debe bastar. No dispares dos veces ni crees dependencias de UnityEditor en runtime Android.

Crea el prototipo más pequeño con suelo, bola y paredes; explícame paso a paso cómo montarlo o ejecútalo mediante un script de Editor seguro, y qué hacer para probar tres disparos seguidos. No avances a Billar o Mini Golf todavía.
```

## Prompt 2 — Cámaras y ciclo de turnos

```text
Lee AGENTS.md y PROJECT_SPEC.md (en Docs), y la guía DESKTOP_TESTING.md. Trabaja SOLO la etapa 2 y conserva lo ya implementado.

Añade un ciclo Planning (10 segundos y opción de omitir) -> Aiming -> ShotPreparing -> Moving/Settling -> Planning o Victory, y el coordinador de cámaras para XR Origin: vista alta para planear, vista cercana a la bola para apuntar, vista fija de espectador por defecto durante movimiento y seguimiento de bola como alternativa.

El traslado del rig debe hacerse con fundido, sin cambiar directamente la rotación local del HMD rastreado. En StaticSpectator, primero cambia la vista y TERMINA el fundido y DESPUÉS aplica el impulso de física; evita perder la primera parte del tiro. No heredes el roll ni pitch de la bola, ni hagas giros automáticos fuera de yaw.

El sistema debe poder probarse completamente en Unity Play Mode desde el panel Desktop Debug Input, sin Quest. También intégralo para el XR Interaction Simulator sin duplicar lógica. Incluye jerarquía de escena, Inspector y pruebas verificables.
```

## Prompt 3 — Billar jugable

```text
Lee los archivos del proyecto y la etapa 3 de IMPLEMENTATION_PLAN.md. Implementa SOLO el modo Billar MVP en Billiards_01: mesa sencilla con límites y troneras, blanca, tres bolas objetivo, física de colisiones, detección de bolsillos, scratch, respawn de blanca, contador de golpes y victoria al embocar las tres bolas. Reutiliza totalmente ShotCommand, BallShooter, reposo, Planning y cámaras.

Crea objetos provisionales con primitivas y materiales simples, sin assets externos ni modelado complejo. Asegúrate de que el turno termine cuando estén en reposo TODAS las bolas activas. Permite iniciar, disparar y completar una partida en Game view sin visor usando el panel de PC. Describe el montaje manual exacto y verifica en qué casos no se pudo ejecutar una prueba.
```

## Prompt 4 — Mini Golf y menú

```text
Lee AGENTS.md y la etapa 4 de IMPLEMENTATION_PLAN.md. Implementa SOLO Mini Golf MVP y un menú simple: una pista con rampa, obstáculo, bordes, meta, zona de caída/hazard, respawn seguro, penalización por caída y puntuación basada en golpes. Debe utilizar exactamente los sistemas compartidos de entrada, física, planificación y cámaras que Billar.

El menú debe permitir abrir Billiards_01 y Golf_01 y regresar, sin usar el Inspector durante el juego. El objetivo es completar ambos modos desde Unity Play Mode con teclado/mouse antes de validar Quest. Explica los pasos del Inspector y conserva las escenas existentes.
```

## Prompt 5 — Visor real (CUANDO LLEGUE)

```text
Ya tengo disponible el visor Meta Quest. Lee AGENTS.md, META_QUEST_SETUP.md, DESKTOP_TESTING.md y VALIDATION_NOTES.md. Ayúdame a revisar el proyecto Unity 6.6 para Meta Quest standalone Android: Android SDK/NDK/OpenJDK, Build Profile, OpenXR para Android, interacción de Oculus Touch, Vulkan, IL2CPP, ARM64 y Project Validation.

NO elimines el modo de pruebas PC; solo asegúrate de excluirlo de builds finales, y que XR Interaction Simulator sea Editor-only. Proporcióname instrucciones precisas para activar Developer Mode/USB debugging y ejecutar Build And Run. Después de que te comparta pruebas reales, ayúdame a calibrar gesto lateral, pullback y confort de cámaras. Nunca des por verificado un APK ni un visor que no hayas observado mediante registros.
```

## Prompt de solución de errores

```text
Estoy siguiendo las instrucciones de SphereShot VR. Lee AGENTS.md y la guía DESKTOP_TESTING.md. Tengo este error (a continuación te pego la consola completa). Identifica primero la causa más probable y el cambio mínimo necesario. No cambies paquetes ni la arquitectura entera a la vez. Dime qué archivo/componente afecta y cómo verificar el arreglo desde Play Mode sin visor. Si el error involucra OpenXR, distingue Standalone PC de Meta Quest/Android.
```

## Prompt de documentación de avance

```text
Revisa el estado actual de SphereShot VR frente a Docs/IMPLEMENTATION_PLAN.md. Sin escribir nuevas mecánicas, actualiza Docs/VALIDATION_NOTES.md con los cambios que realmente pudiste comprobar, pruebas pendientes y errores conocidos. No declares pruebas en Quest como superadas porque aún no hay visor. Dime cuál es la siguiente tarea pequeña de mayor impacto para tener Billar y Mini Golf jugables.
```
