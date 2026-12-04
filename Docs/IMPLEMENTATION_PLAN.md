# SphereShot VR — Plan de implementación actualizado

**Fecha:** 19 de noviembre de 2026. **Entrega prevista:** finales de noviembre de 2026. **Restricción actual:** el usuario trabaja solo, no ha iniciado implementación y el visor Quest no estará disponible hasta aproximadamente una semana después. **Decisión:** comenzar YA con Unity Editor + XR Interaction Simulator y controles de debug, sin bloquear etapas por ausencia de visor.

## Reglas de alcance y prioridad

1. **P0 — jugabilidad sin casco:** la bola se puede disparar desde PC; ciclo de turnos y vistas funcionan; ambos minijuegos tienen una condición de victoria.
2. **P1 — configuración XR:** XR Origin, XRI, OpenXR, Input System, pruebas con XR Interaction Simulator; la interacción física XR tiene arquitectura lista para Quest.
3. **P2 — APK real y confort:** cuando haya Quest, validar tracking, input, transiciones, rendimiento y comodidad; corregir problemas.
4. **P3 — arte/expansiones:** Blender, sonido, háptica, segundo nivel, menú elaborado. No realizar P3 si P0 falla.

**MVP entregable:** un desafío de Billar_01 (blanca y tres objetivos), un Golf_01 (rampa, obstáculo, meta), un menú simple, tablero previo antes de cada disparo, vista desde bola, cámara de espectador estable predeterminada, debug PC funcional, interfaz legible. Se permite presentar assets provisionales si el tiempo es insuficiente; conservar diseño VR real.

## Etapa 0 — HOY: proyecto, simulador y prueba básica (19 de noviembre)

- [ ] Crear proyecto Unity 6.6 con plantilla VR/URP; abrir y confirmar Console sin errores.
- [ ] Inspeccionar Unity exacto, `Packages/manifest.json`, paquetes XRI/OpenXR/Input System, Game view, target Android; no actualizar versiones innecesariamente.
- [ ] Importar `Starter Assets` y `XR Interaction Simulator` (no Legacy) desde Package Manager > Samples.
- [ ] Configurar `Use XR Interaction Simulator in scenes` y `Instantiate in Editor Only` en XR Plug-in Management > XR Interaction Toolkit.
- [ ] Crear `XR_SmokeTest` con único XR Origin basado en Input System, suelo, esfera, cubos, iluminación.
- [ ] **Probar Play con teclado/mouse**: Tab, corchetes, WASD. Verificar HMD virtual y 2 controladores. Si hay conflicto con OpenXR Standalone, resolver SOLO provider Standalone.
- [ ] Guardar resultado VERIFICADO/PENDIENTE en `Docs/VALIDATION_NOTES.md`.

**Aceptación:** ver escena de Game y poder manipular por lo menos HMD y un controlador virtual en Play Mode, sin visor físico. Si falla la simulación, avanzar con prototipo PC clásico temporal sin bloquear toda la física.

## Etapa 1 — Núcleo de física + modo escritorio (19–20 de noviembre)

- [ ] `ShotCommand`, `BallShooter`, `BallRestDetector` y servicio que acepte una sola fuente de input.
- [ ] `DesktopShotInput` Editor-only: sliders de yaw/potencia y botón disparar (F5 opcional); permitir reinicio y salto de fase.
- [ ] Bola con Rigidbody, plataforma y paredes. Aplicar un impulso único, dejar que ruede y detectar reposo.
- [ ] `ShotGestureInterpreter` con fórmula pura y tests EditMode de clamps, límites y deadzones.
- [ ] Dibujar indicador de dirección/potencia y mostrar velocidad de bola/estado en panel de debug.

**Aceptación:** se puede apuntar/disparar/repetir al menos tres veces desde el PC sin usar Inspector ni visor, no hay dobles disparos ni fuerzas aplicadas continuamente.

## Etapa 2 — Ciclo completo y cámaras (20–22 de noviembre)

- [ ] Máquina de estados: Planning (10 s y Skip) → Aiming → ShotPreparing → Moving/Settling → Planning/Victory.
- [ ] `XRViewCoordinator` con `PlanningAnchor`, `BallAimAnchor`, `SpectatorAnchor`; una sola cámara XR y seguimiento HMD.
- [ ] Fundidos y reposicionamiento del XR Origin sin escribir la rotación de la cámara HMD; solo yaw artificial.
- [ ] Para StaticSpectator, al confirmar tiro: **fundido → mover XR Origin → terminar fundido → aplicar fuerza**; así se observa trayectoria completa.
- [ ] Modo `BallFollow` opcional: mover origen siguiendo posición suavizada de la bola sin adoptar su giro (sin rodar).
- [ ] Conectar una ruta XR simulada de disparo por poses/controlador y conservar el panel de escritorio como alternativa de desarrollo.

**Aceptación:** desde Editor funciona planificación previa en cada tiro, dos cámaras de observación, regreso estable a Aiming y detección de reposo. Sin tiros durante transiciones.

## Etapa 3 — Billar MVP (22–24 de noviembre)

- [ ] Una mesa low-poly basada en primitivas con bordes y 2–6 troneras funcionales según viabilidad; elegir 6 si no dificulta la construcción.
- [ ] Blanca y 3 bolas objetivo dinámicas con colliders; configuración de Physic Materials por modalidad.
- [ ] Detectar embocar, retirar objetivos, scratch de blanca, respawn y penalización clara.
- [ ] Esperar el reposo de **todas** las bolas activas; contar un golpe por tiro válido; victoria al embolsar 3 objetivos.
- [ ] Integración planificación/aiming/spectator, UI mínima y reinicio.

**Aceptación:** completar la partida desde `Billiards_01` usando `DesktopShotInput`; probar con simulador XR si está listo.

## Etapa 4 — Mini Golf MVP (24–26 de noviembre)

- [ ] Una pista modular con bordes, rampa, mínimo un obstáculo y meta con trigger.
- [ ] `GoalTrigger`, zona de riesgo/hazard, respawn en último punto seguro, penalizaciones y contador de tiros.
- [ ] Configuración de física por modalidad; no copiar coeficientes del billar sin calibración.
- [ ] Reutilizar los mismos estados y vistas; victoria al llegar a la meta.
- [ ] Menú simple que permita abrir Billar y Mini Golf y regresar, sin requerir cambios del Inspector.

**Aceptación:** completar ambos minijuegos desde menú con mouse/teclado y al menos una simulación XR de cámara/control.

## Etapa 5 — Integración Quest, si el visor llega (26–28 de noviembre)

- [ ] Instalar módulos Android del Editor, si faltan; seleccionar perfil Meta Quest; mantener OpenXR/Meta Quest Support e interacción Oculus Touch.
- [ ] Revisar Project Validation Android, Vulkan, IL2CPP, ARM64, permisos, perfil, firma y build.
- [ ] Conectarse con modo desarrollador y comprobar `adb devices`; Build And Run APK.
- [ ] Validar control derecho real, gesto lateral/atrás/trigger, modo espectador, comodidad, UI y reposo de bolas.
- [ ] Ajustar sensibilidad, distancias de cámara y rendimiento; documentar resultados reales.

**Si el visor llega tarde:** priorizar Build And Run y una partida mínima de cada juego. Si no llega antes de la entrega, entregar el proyecto preparado para Quest y **declarar claramente que el APK/confort real no se validaron**, sin atribuir validaciones inexistentes.

## Etapa 6 — Congelación y entrega (29–30 de noviembre)

- [ ] Verificar todas las escenas, tags/layers, referencias, guardas Editor y errores Console.
- [ ] Pruebas finales de Billar/Golf, planning y cámaras; reinicio/menú.
- [ ] Capturas y video breve de prueba (Editor y Quest si existe).
- [ ] Un mínimo de modelado propio Blender (p.ej. rampa u obstáculo) SOLO si el MVP ya funciona.
- [ ] Documentar controles PC / XR, limitaciones y pasos de build. Congelar funciones nuevas.

## Regla para Codex

Codex implementa **una etapa a la vez**, entrega scripts pequeños, explica los pasos exactos del Inspector en español, dice qué pudo o no ejecutar y actualiza `Docs/VALIDATION_NOTES.md` con evidencia. Nunca declarar **aprobado en Meta Quest** sin visor. No generar todos los niveles o un framework complejo antes del MVP.

**Prompts listos:** `Docs/CODEX_PROMPTS.md`. **Pruebas PC detalladas:** `Docs/DESKTOP_TESTING.md`.


## Apéndice de avance reportado — 25 noviembre 2026

El usuario indica que **ya ejecutó los prompts 0–4** con Codex. Esta declaración es un avance reportado, no una validación automática de escenas o APK. El prompt 5 (visor físico) se mantiene **pendiente**. Nueva prioridad: reemplazar primitives por modelos decorativos, implementar UI funcional en World Space y conectar feedback mediante FEEL sin alterar cámaras XR. Leer `ART_PRODUCTION_PLAN.md`, `VR_UI_FEEL_SPEC.md` y `CODEX_PROMPTS_POLISH.md`.

**Advertencia sobre la fecha:** si la entrega es el 30 de noviembre, desde el 25 solo hay ~5 días calendario. Preferir MVP estético por encima de intentar 10 días de modelado y pulido.
