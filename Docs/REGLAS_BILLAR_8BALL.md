# SphereShot VR — Reglas de Billar 8 (especificación v1)
**Fecha:** 4 de diciembre de 2026 · **Entrega objetivo:** 14 de diciembre de 2026.

## Alcance y precisión

Implementar una **partida 8-ball local por turnos para dos jugadores**, con 15 bolas objetivo y 1 blanca. Este modo comparte el mismo visor/controlador: los jugadores se alternan físicamente o un tester ejecuta ambos turnos en PC. **No implementar IA ni multijugador en red**. Dejar un modo opcional `DesafioSolo` para una persona si hay tiempo: debe embocar las 14 de colores antes de la 8; etiquetarlo como variante, no como 8-ball oficial.

Referencia de reglas: WPA *Rules of Play*, 8-Ball, edición efectiva 2025-09-15 disponible en https://www.wpapool.com/wp-content/uploads/2026/01/2026.01.02-WPA-Rules.pdf . **Regla particular exigida por este proyecto:** meter la 8 antes de que se habilite = **derrota inmediata, incluido el saque**. La WPA EXCEPTÚA la negra metida en un saque legal; no llamar a esa variante «oficial». Este comportamiento debe ser configurable mediante `BlackOnBreakPolicy`, valor inicial `ImmediateLossProjectRule`, con futura opción `WpaSpotOrReRack` únicamente si se decide implementarla bien.

## Bolas y armado
- 16 esferas físicas con identificadores estables `Cue`, `1..15`, no nombres como única identidad. 1–7 lisas, 8 negra, 9–15 rayadas. Materiales URP y números legibles sin necesitar texturas de internet.
- `BallDefinition`: número, grupo, material, diámetro/radio, visual, referencias a Rigidbody/SphereCollider. Un solo modelo físico reutilizable para todas.
- Rack triangular de **cinco filas** (1+2+3+4+5 = 15) mediante cálculo geométrico basado en diámetro real de la bola; disposición compacta evitando solapes. Bola 8 en el centro de la tercera fila; esquinas posteriores con grupos opuestos. En la cúspide, preferentemente bola 1. Blanca separada para el saque.
- Colocación orientada a los ejes locales y `FootSpot`/`HeadString` del *playfield*, nunca respecto del pivote arbitrario del FBX. Evitar colocar bolas dentro de troneras, bandas o de colisionadores invisibles.

## Estados de partida
`Setup -> Break -> OpenTable -> AssignedGroups -> BlackEligible -> Finished`.
La fase compartida `Planning -> Aiming -> ShotPreparing -> Moving/Settling` sigue siendo responsabilidad de la infraestructura ya existente, **no crear otra máquina de cámaras**. El resultado del tiro solo se resuelve cuando todas las bolas físicas relevantes se han detenido o se han dado por embocadas; aplicar timeout de seguridad sin adjudicar a mitad de rebotes.

### Turnos y grupos
- Jugador A y B (local por turnos). La mesa comienza abierta. El saque no asigna grupos automáticamente.
- Tras el saque, **asignar grupo** al embocar legalmente una bola llamada de lisas o rayadas. Si no existe selección de tiro cantado, crear una UI muy simple para elegir grupo/bola antes de ejecutar el siguiente tiro; no inferir grupos de un tiro ambiguo donde entraron ambos grupos.
- Turno continúa si emboca legalmente una bola de su grupo (o su 8 habilitada). Si no mete ninguna válida, falta o canta defensa, pasa al rival.
- Cuando todas las 7 bolas del grupo de ese jugador salen de la mesa, habilitar tiro a la negra. No esperar a limpiar las 14 bolas del rival en el modo clásico.
- Para la negra: antes del tiro, permitir seleccionar tronera objetivo mediante UI XR/PC. Embocarla legalmente en la tronera cantada con grupo limpio gana. Meterla antes de tiempo, en tronera no cantada, con falta, o enviarla fuera de mesa significa perder. Con `ImmediateLossProjectRule`, meterla durante el saque también significa perder (regla local, NO WPA).

### Faltas prioritarias (versión jugable)
1. Blanca embocada o fuera de mesa (scratch) -> falta.
2. Blanca no contacta ninguna bola objetivo -> falta.
3. Primera bola tocada no pertenece al grupo (una vez asignado), o toca primero la 8 antes de que esté habilitada -> falta.
4. Después del primer contacto válido, si ninguna bola se emboca ni ninguna bola alcanza banda -> falta (si ya puede detectarse robustamente).
5. Tiro cuando hay bolas en movimiento -> bloquear; nunca duplicar disparo.
6. Falta -> pasar turno, **blanca en mano** del siguiente jugador; ofrecer previsualización válida en la superficie de juego, evitando bolas, bandas y troneras. Confirmar colocación mediante XR y PC.
Para el saque, adaptar las faltas y restricciones de colocación al contexto. Detalles oficiales avanzados (frozen balls, doble toque físico del taco, torneo de tres faltas) fuera de alcance, documentarlos expresamente.

### Entradas y eventos
- Aprovechar `ShotCommand`, `BallShooter`, estado de reposo, `GameFlow`, `XRShotInput` y `DesktopShotInput`; solo añadir capa de reglas (`BilliardsRuleController`, `ShotObservation`, `BallRegistry`, `BallInHand` o equivalentes adaptados a clases existentes).
- `PocketTrigger` reporta evento `BallPocketed(number, pocketId)` **una sola vez**. No destruir bola antes de leer todos los eventos del tiro. Registrar primer contacto blanco->objetivo, cue scratch, contactos con bandas, objetos embocados y fuera de mesa.
- `ShotResult` es inmutable/consumible una vez y resuelve simultáneos sin depender del orden de callbacks de `OnTriggerEnter`.
- FEEL se activa vía eventos de juego existentes: `ShotPlayed`, `BallCollision`, `BallPocketed`, `Foul`, `TurnChanged`, `Victory`, `Loss`. NO duplicar `MMF_Player` ni alterar HMD para efectos.

## Modelo Blender de la mesa
- **No reemplazar el gameplay por un collider del mesh visual.** Importar la mesa del usuario como hijo `VisualRoot` y preservar `PhysicsRoot` con superficie, 6 áreas de tronera, bandas y triggers construidos con colliders simples.
- Auditar alineación del FBX con la mesa previa; preservar ancho de juego, longitud, transformaciones de bolas y referencias. Si los tamaños difieren, proponer calibración explícita de toda la geometría gameplay; NO escalar silenciosamente cada Rigidbody o perder referencias.
- Troneras: huecos físicos reales y/o triggers de detección controlada, sin bandas invisibles tapando la entrada. Comprobar borde/caídas y no contar bolas por rozar una tronera.
- Si la malla estática requiere un collider cóncavo, usarlo únicamente en partes estáticas y si realmente aporta algo; preferir BoxColliders segmentados. Las bolas dinámicas usan `SphereCollider`.

## UI (tema C ya elegido)
- Marcador de salón integrado + HUD flotante mínimo: jugador activo, grupo asignado, bolas restantes, estado de tiro, falta, tronera cantada y botón de pausa.
- El marcador debe poder funcionar con materiales/mesh actuales sin exigir nuevos modelos. Usar los widgets TMP/uGUI World Space ya existentes.
- Pantalla victoria/derrota identifica razón (ej. «Perdiste: bola 8 antes de tiempo»). Un modo de pruebas permite forzar/inyectar resultados sin simular decenas de golpes.

## Aceptación obligatoria
- Se ven 16 bolas correctas; posiciones sin interpenetración; no rebotes anómalos al cargar.
- Primera rotura/saque posible; cámaras y FEEL siguen funcionando.
- Turno, asignación de grupos y conteo correcto; nunca cuenta la bola 8 en el grupo lisas/rayadas.
- Bola 8 metida antes de limpiar el propio grupo => derrota inmediata **y no continúa el turno**.
- Bola 8 metida en saque => derrota en variante elegida; mostrar que es regla local.
- Bola 8 correctamente embocada al final => victoria; scratch y faltas pasan turno.
- Probar en Editor con panel PC y con XR Interaction Simulator, sin visor; dejar Quest físico pendiente.
