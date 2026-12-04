# SphereShot VR — Prompt 6B definitivo (interfaz C)

## Antes de ejecutarlo

1. Copiar `Docs/UI_STYLE_C_FINAL.md` a la carpeta `Docs` del proyecto Unity.
2. Revisar si el **Prompt 6** (arquitectura/funcionalidad UI) fue ejecutado; si no, hacerlo antes de este.
3. Crear commit de respaldo. No sobrescribir `AGENTS.md` ni otros documentos de Codex modificados sin comparar cambios.
4. La maqueta `UI_C_preview.html` sirve como referencia de composición y color, **no** como código para copiar a Unity.

## Prompt para Codex CLI — pegar completo

```text
Quiero ejecutar el Prompt 6B de SphereShot VR. Responde siempre en español.

Lee AGENTS.md, Docs/PROJECT_SPEC.md, Docs/VR_UI_FEEL_SPEC.md, Docs/UI_STYLE_C_FINAL.md y Docs/VALIDATION_NOTES.md. Consulta también el estado y estructura reales del proyecto Unity 6.6: escenas, prefabs, scripts, Canvas, fuentes TMP, Input System y componentes XRI.

CONFIRMACIÓN: elijo definitivamente la opción C, interfaz HÍBRIDA, según la especificación UI_STYLE_C_FINAL.md. La maqueta UI_C_preview.html es SOLO una referencia estética; la implementación final debe ser nativa de Unity uGUI World Space con TMP e interacciones XRI.

PASO 1 — INSPECCIÓN (antes de modificar): confirma si el Prompt 6 (interfaz funcional) está implementado y qué pantallas funcionan realmente. Si no está completo, NO ejecutes 6B ni reconstruyas el proyecto: indícame qué falta, qué pantallas ya existen y el orden mínimo para completar el Prompt 6. No cambies todavía física, estados, cámaras ni Input Actions.

PASO 2 — PLAN CORTO: presenta nombres de prefabs/canvas que conservarás o crearás, esquema de temas, posición/tamaño aproximado en metros, plan de fuentes TMP y sprites de 9-slice y el listado exacto de archivos a modificar. Prioriza reutilizar componentes ya existentes. No descargues assets ni instales SDKs adicionales. Si ya existe FEEL, su uso para animaciones de UI es opcional; si no, implementa animaciones básicas con Unity sin dependencia externa.

PASO 3 — IMPLEMENTACIÓN VISUAL, incremental:
- Sistema visual común Playful Modern: fondo #16232C, panel #223440, texto #F7F4EC y secundario #C7D3DA.
- Billar: #49C4A0 esmeralda + botón primario #D8B56C con texto oscuro; marcador tipo pizarra/madera, sin assets 3D obligatorios.
- Mini Golf: #79DACE menta para acción primaria con texto oscuro, #FFAA90 coral y #F4CF78 amarillo pastel; marcador tipo juguete/bloques, sin assets 3D obligatorios.
- Menú principal: dos tarjetas grandes Billar/Mini Golf, Ajustes, Salir solo si ya existe.
- Planning: contador real, mensaje contextual y Continuar/Omite si existe; no tapar el tablero.
- Aiming: indicador compacto de dirección/potencia y golpe; ocultarlo durante ShotPreparing/Moving/Settling.
- Pause: Reanudar, Reiniciar, Ajustes, Menú; no superponer input del disparo.
- Settings: Espectador fijo / Seguir bola, audio y confort solo si ya existen; ninguna opción ficticia.
- Results: título adecuado por modo, golpes/resultados reales, Reintentar, Menú, Siguiente nivel solo si realmente existe.
- Marcadores diegéticos separados por modo, alimentados por los mismos datos reales, sin replicar lógica.
- Botones: normal, hover, pressed y disabled con texto + icono; ligeras animaciones de escala/color solo de widgets, jamás del HMD.

PASO 4 — CONSTRAINTS VR:
- Usar Canvas World Space + TextMeshPro + Tracked Device Graphic Raycaster + XR UI Input Module compatibles con las versiones instaladas, y un solo EventSystem por escena.
- Panel frontal inicial de 1.10 x 0.70 m a ~1.5 m del jugador; pausa/ajustes ~0.9–1.05 x 0.6–0.7 m; botones grandes de al menos ~0.28 x 0.09 m como referencia a probar, no valores universales.
- Ubicar paneles al abrir, dejarlos fijos en mundo, permitir recenter opcional. No UI permanente pegada a la cámara ni a menos de 0.5 m.
- No modificar la transform del HMD, su seguimiento, FOV, XR Origin, lógica de cámara, ShotCommand, colliders o física.
- No usar desenfoques, bloom intenso, motion blur, transparencias apiladas ni Camera Shake. FEEL no puede bloquear la compilación si está ausente.
- Mantener XR Interaction Simulator y mouse operativos en Editor, con DesktopShotInput exclusivo para depuración, sin clicks dobles ni disparos accidentales al tocar UI.

PASO 5 — VERIFICACIÓN: comprueba escenas y referencias disponibles; explica qué se verificó realmente en Editor y qué queda pendiente en Quest. Entrega lista de archivos modificados y guía paso a paso para asignar componentes en Inspector. Si no puedes ejecutar Unity, no declares pruebas que no hiciste. Actualiza Docs/VALIDATION_NOTES.md con evidencia real. No asumas que las escenas tienen nombres exactos si difieren.

IMPLEMENTA ÚNICAMENTE EL ESTILO Y LA PRESENTACIÓN. Conserva el resto de funcionalidades que ya funcionan. Trabaja por pantalla/prefab para que pueda revisar los cambios y revertirlos si hace falta.
```
