# Prompts nuevos de Codex — Fase de pulido visual, UI y FEEL

**25 noviembre de 2026** · Unity 6.6 + XRI + OpenXR + URP · **en español**.

**Progreso reportado:** prompts 0–4 de `CODEX_PROMPTS.md` ejecutados. Prompt **5** de Quest pendiente por falta de visor. Estos prompts **6–8 son independientes** del prompt 5: ejecutar uno a la vez. Antes de ejecutarlos en tu proyecto real, hacer respaldo/commit y cotejar los documentos existentes, porque Codex pudo haberlos actualizado durante los prompts anteriores.

## Prompt 6 — UI XR funcional, sin decidir todavía estilo visual

```text
Lee AGENTS.md, Docs/PROJECT_SPEC.md, Docs/VR_UI_FEEL_SPEC.md, Docs/DESKTOP_TESTING.md y Docs/VALIDATION_NOTES.md. Responde y explica todo en ESPAÑOL.

Ya ejecuté los prompts 0–4: Billar, Mini Golf, entrada por PC, cámaras y menú básico deberían existir. El prompt 5 de visor físico está PENDIENTE. Primero inspecciona los scripts, escenas y prefabs reales y dime qué componentes de UI ya existen y cómo se conectan; no reemplaces el proyecto ni rehagas reglas/cámaras/input que ya funcionan.

Necesito adaptar TODAS las interfaces de gameplay a VR y mantener pruebas con PC/simulador:
- Menú principal: Billar, Mini Golf, Configuración y Salir/volver según contexto.
- Planificación: temporizador 10 s, omitir y explicación corta.
- Apuntado: número de tiros, objetivo y dirección/potencia sin tapar el juego.
- Menú Pausa: Continuar, Reiniciar, Configuración, Volver al menú.
- Resultado: victoria, resumen, Reintentar, Volver al menú.
- Ajustes: StaticSpectator / BallFollow, volumen de audio, opciones de confort ya existentes. No inventar persistencia ni parámetros que el proyecto aún no tenga sin comentarlo.

Implementa primero arquitectura y comportamiento, NO el aspecto visual definitivo: reutiliza Canvas World Space + TextMeshPro (uGUI), XR UI Input Module, Tracked Device Graphic Raycaster y XR Ray/ Near-Far Interactor compatible con XRI de este proyecto. Comprueba que solo haya un EventSystem y un XR Origin por escena. Diseña prefabs y un estilo intercambiable por tema (Billar, Mini Golf, neutro), pero NO elijas unilateralmente la estética A/B/C; usa provisionales neutrales.

Los paneles VR deben ser legibles y ubicarse a distancia cómoda frente al usuario cuando se abren, quedarse estables en el mundo y no seguir la cabeza rígidamente en cada frame. Nunca cambies la rotación/posición rastreada del HMD directamente ni alteres el sistema de cámaras. El HUD de apuntado se oculta al disparar; la UI de pausa y configuración no debe activar accidentalmente el ShotCommand.

Permite navegar y pulsar en el XR Interaction Simulator y en PC con mouse (sin romper DesktopShotInput ni su panel de depuración). Si el EventSystem existente obliga a configurar un modo específico, explica la razón y usa la menor modificación posible; evita dos Input Modules activos en conflicto.

Prefiero componentes pequeños, referencias Inspector claras, sin duplicar controladores ni crear un UI Toolkit que no interactúe con XRI. Si no puedes probar Unity, ofrece pruebas manuales precisas sin afirmar que las corriste. Al final resume archivos/escenas modificados, pasos manuales, fallos, criterios validados y pendientes de Quest.
```

## Prompt 6B — Elegir y aplicar estilo visual SOLO después de mi decisión

Sustituir `[ESTILO]` por A, B o C. El usuario puede aportar referencias y paleta; el agente debe respetarlas.

```text
Lee Docs/VR_UI_FEEL_SPEC.md y revisa la UI ya implementada con el Prompt 6. Elijo la propuesta visual [ESTILO]:
A = interfaz diegética de madera/pizarra para billar y juguetes para golf,
B = paneles flotantes minimalistas,
C = híbrida con menús flotantes y marcadores diegéticos.

Primero presenta una propuesta concreta (paleta, tipografías TMP disponibles, disposición de cada menú, tamaños aproximados en metros, jerarquía de canvas y prefabs que modificarás) y después implementa solo el aspecto y las animaciones UI básicas. No cambies flujo de estados, reglas físicas, Input Actions ni transiciones de XR Origin. Usa superficies de alto contraste, botones grandes con texto e icono, estados normal/hover/pressed/disabled, legibilidad a la distancia de visor y no pongas información importante fija sobre la cara. Conserva una forma de probar todas las pantallas con mouse y XR Interaction Simulator. Evita texturas/efectos pesados y comprueba referencias; responde en español.
```

## Prompt 7 — Importar y colocar modelos Blender SIN cambiar la física

```text
Lee AGENTS.md, Docs/ART_PRODUCTION_PLAN.md, Docs/PROJECT_SPEC.md y Docs/VALIDATION_NOTES.md. Responde en español. Ya existen Billiards_01 y Golf_01 jugables según mi avance reportado; inspecciona la implementación real y no asumas que están perfectos.

Ayúdame a integrar los FBX/modelos 3D que yo vaya creando en Blender. Primero crea SOLO una estructura organizada para prefabs/materiales de arte y explícame paso a paso el pipeline Blender→FBX→Unity 6.6 URP, escala 1 unidad = 1 m, pivotes, ejes, normales, materiales y colliders. No inventes ni descargues modelos. No generes un script que destruya o reconstruya las escenas jugables.

Antes de reemplazar una malla de la mesa de billar, campo, rampa, aro, bola u obstáculo, identifica `Rigidbody`, colliders, triggers, scripts, layer y referencias de Inspector que deban preservarse. Integra modelo visual como hijo separado cuando sea viable, respetando forma/tamaño de colisionadores previos. No cambies físicas, reglas, cámaras ni puntuaciones. No añadas MeshColliders complejos como solución automática. Para props de habitación crea prefabs reutilizables con materiales URP baratos y colisiones solo si son necesarias.

Si todavía no he creado o adjuntado los FBX, prepara únicamente las carpetas y una checklist de exportación/importación; no simules que integraste archivos inexistentes. Valida con pasos manuales ambas escenas: tiro, colisiones, troneras/meta, reinicio, cámara y transición al menú.
```

## Prompt 8 — Integrar FEEL para efectos, audio y objetos del mundo

```text
Lee AGENTS.md, Docs/VR_UI_FEEL_SPEC.md, Docs/PROJECT_SPEC.md y Docs/VALIDATION_NOTES.md. Responde en español.

Compré FEEL de More Mountains en Unity Asset Store, pero no asumas que lo importé todavía. Inspecciona el proyecto, su instalación, versión y errores de compilación; si FEEL NO está instalado, enséñame a importarlo LEGÍTIMAMENTE desde `Window > Package Manager > My Assets` y prepara únicamente una capa de integración que no rompa compilación sin él. Haz respaldo/commit antes de modificar prefabs/escenas o importar paquetes.

Quiero feedback para:
- Disparo: un sonido corto desde el punto de contacto, efecto visual discreto y pulso del indicador de potencia.
- Colisiones importantes: sonidos con variación de intensidad según velocidad relativa y limitación de frecuencia; partículas mínimas en impacto si es útil.
- Embocar bola: sonido específico, destello/pulso en la tronera y animación breve del contador.
- Mini Golf al completar: sonido distintivo, partículas discretas alrededor de meta/bandera y animación pequeña del panel.
- UI: hover/pressed en botones con cambio de escala/color del botón, clic sutil y confirmación.
- Victoria: secuencia breve de sonido y animación de panel; nada que sacuda la cámara.

Usa la API actual `MMF_Player` si FEEL está instalado, no ejemplos antiguos de MMFeedbacks. Diseña `GameFeedbackAdapter` desacoplado de las mecánicas; reutiliza eventos/prefabs y no dupliques triggers ni física. Configura el AudioListener único del XR Origin y fuentes 3D donde corresponda; limita el número de efectos simultáneos y evita instanciar partículas continuamente.

SEGURIDAD VR: nunca Camera Shake, Cinemachine Impulse sobre HMD, variación FOV/zoom, rotación o desplazamiento de HMD, motion blur, depth of field, chromatic aberration, ni flashes fuertes. FEEL debe afectar objetos del mundo, emisores de audio, partículas pequeñas y widgets de UI. No presumas que Nice Vibrations soporta Quest Touch: crea o deja un servicio de hápticos XR/OpenXR desacoplado y márcalo pendiente de prueba en visor físico. Meta Quest funciona como Android autónomo y FEEL no reduce el costo GPU de sus efectos.

Implementa primero UN ejemplo funcionando (disparo + UI click), comprueba dependencias y referencias, y deja indicaciones para conectar los otros eventos sin reescribir el sistema de juego. Registra resultados realmente comprobados en VALIDATION_NOTES.md. Proporciona listas exactas de `MMF_Player` y feedbacks que deba crear desde Inspector.
```

## Prompt 9 — Auditoría final pre-Quest y regresión (sin fingir hardware)

```text
Inspecciona SphereShot VR y verifica por revisión de archivos y, si puedes, por ejecución real del Editor, que ambas escenas funcionen con UI VR World Space, simulación XR, entrada de depuración PC, materiales URP y efectos FEEL (solo si está presente). No implementes funciones nuevas grandes. Genera una lista priorizada de errores y recomendaciones, comprueba duplicados de AudioListener/EventSystem/XR Origin, referencias rotas, zonas de collider desalineadas, cámaras usadas, colisiones, estados Planning/Aiming/Moving/Win y que todos los menús se puedan cerrar. Diferencia claramente pruebas observadas, solo revisión estática y pendientes de visor Quest (APK, rendimiento, tamaño de textos, hápticos, comodidad). Explica cómo ejecutar cada prueba manualmente desde Unity 6.6 sin visor. No anuncies la entrega como lista si quedan bloqueantes.
```

## Recomendación de orden

- Si urge la entrega: **Prompt 6 (funcional)** → **Prompt 8 (primeros efectos)** → **Prompt 6B (estilo seleccionado)** → **Prompt 7 (modelos ya hechos)** → **Prompt 9 (regresión)**; Prompt 5 cuando llegue Quest.
- El diseño artístico de Blender puede avanzar en paralelo a Codex, pero no modificar escenas al mismo tiempo sin commits y revisión de diferencias.
- Antes de cambiar un archivo con modificaciones específicas hechas por Codex, comparar diffs; no sustituir a ciegas el `AGENTS.md` actual.
