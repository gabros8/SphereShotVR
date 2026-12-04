# SphereShot VR — Inicio inmediato SIN visor (Unity 6.6 + Codex CLI)

**Actualizado:** 19 de noviembre de 2026. **Objetivo de entrega:** finales de noviembre. Este paquete **reemplaza los documentos de diseño anteriores** y permite desarrollar/probar el proyecto en la computadora antes de recibir Meta Quest.

## Qué incluye el paquete

```text
SphereShotVR/                  <- raíz del proyecto Unity: NO es Assets/
  Assets/
  Packages/
  ProjectSettings/
  AGENTS.md                    <- instrucciones automáticas de Codex, en español
  README_INICIO.md
  Docs/
    PROJECT_SPEC.md           <- juego y arquitectura compartida
    DESKTOP_TESTING.md        <- PRIMERO: probar sin visor paso a paso
    META_QUEST_SETUP.md       <- configuración y validación física posterior
    IMPLEMENTATION_PLAN.md    <- hitos reordenados para la entrega
    CODEX_PROMPTS.md          <- prompts en español listos para copiar
    VALIDATION_NOTES.md       <- plantilla de pruebas sin inventar resultados
```

## Inicio recomendado (sin haber programado nada)

1. En Unity Hub utiliza Unity **6.6**, crea proyecto **VR** (si la plantilla está disponible) o **Universal 3D**. Si eliges Universal 3D tendrás que instalar/configurar XRI, OpenXR e Input System; la plantilla VR reduce trabajo. Conserva URP.
2. Abre el proyecto y deja que termine de importar. Comprueba que no hay errores de consola.
3. Abre `Window > Package Management > Package Manager`, selecciona `XR Interaction Toolkit` y, en `Samples`, importa **Starter Assets** y **XR Interaction Simulator**. Si faltan paquetes, sigue `Docs/DESKTOP_TESTING.md`.
4. Abre `Edit > Project Settings > XR Plug-in Management > XR Interaction Toolkit`. Activa **Use XR Interaction Simulator in scenes** y **Instantiate in Editor Only**; deja desactivado **Use Classic XR Device Simulator**. Si la interfaz de tu XRI es distinta, usa la alternativa manual detallada en el documento de pruebas.
5. Crea una escena mínima (`XR_SmokeTest`) con un `XR Origin` apropiado, suelo, cubo, esfera y luz; configura un `Input Action Manager` si el prefab no lo proporciona. Consulta `Docs/DESKTOP_TESTING.md` para el orden exacto.
6. Pulsa **Play**. Usa Tab para alternar modo del simulador, `[`/`]` para controladores y WASD para desplazamiento virtual (revisar las leyendas propias del simulador). Confirma que puedes mover el HMD y controles virtuales en Game view.
7. Copia este paquete de documentos a la **raíz** del proyecto. No sobrescribas código ni escenas por accidente.
8. Abre terminal en la raíz y ejecuta `codex`. Copia el **Prompt 0** de `Docs/CODEX_PROMPTS.md` en español. Pide una sola etapa por vez.
9. Tras comprobar la escena XR simulada, pide el **Prompt 1**: física y disparo por entrada de escritorio; después incorpora el gesto XR y las cámaras.
10. Si llega el visor, ejecuta en paralelo los pasos de `Docs/META_QUEST_SETUP.md`. No te detengas por ausencia de casco.

## Cómo probar cada día

- **XR simulada:** en el Editor, Play + `XR Interaction Simulator`; verifica poses, cambio de cámara y gestos de controlador simulados.
- **Depuración rápida del gameplay:** usa el panel de dirección/potencia de `DesktopShotInput` que Codex implementará; presiona `Disparar`. Prueba colisiones y fases sin simular el gesto de VR.
- **Quest real (posteriormente):** build Android ARM64 y pruebas de input, cámara, comodidad y rendimiento en visor. La prueba en Editor NO equivale a la validación física.

## Precauciones

- El simulador XR oficial es un *sample* de XRI; evita importar **XR Device Simulator (Legacy)** y agregar dos simuladores a la escena.
- No instales Meta XR All-in-One SDK, Mock HMD ni Meta XR Simulator por inercia. Son alternativas con requisitos diferentes, no son necesarias para la primera fase.
- No desactives OpenXR/Meta Quest del perfil Android para hacer funcionar el Editor. Si hay conflictos de runtime PC, revisa la pestaña **Standalone** separadamente.
- Si Codex no puede abrir Unity Editor, podrá escribir archivos C# pero no comprobará por sí mismo la jerarquía/Inspector. Sigue los pasos manuales que dé y envíale errores de consola.
- La prioridad es **un nivel de Billar y un nivel de Mini Golf funcionales**, no los efectos o modelos elaborados.


## Actualización 25 noviembre — pulido visual (paquete 0.4)

Los documentos originales se conservan. Se agregaron:

- `Docs/ART_PRODUCTION_PLAN.md` — objetos Blender, prioridades, exportación e importación.
- `Docs/VR_UI_FEEL_SPEC.md` — especificación VR UI/PC, alternativas visuales y eventos de FEEL.
- `Docs/CODEX_PROMPTS_POLISH.md` — instrucciones nuevas en español para Codex.

Se añadió información al `AGENTS.md` y un apéndice al plan de implementación. El prompt 5 de Quest sigue pendiente. Los prompts nuevos son 6, 7 y 8. Antes de reemplazar archivos que hayas editado con Codex, haz copia/commit y **compara las diferencias**. Puedes copiar solo los tres nuevos `Docs/` y agregar manualmente el apéndice de `AGENTS.md` si tu agente modificó los archivos originales.
