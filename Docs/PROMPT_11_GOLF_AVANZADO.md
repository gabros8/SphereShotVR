# PROMPT 11 — Crear circuito de Mini Golf de juguetes (pegar a Codex CLI)

```text
Responde en ESPAÑOL. Proyecto SphereShot VR: Unity 6.6, URP, OpenXR/XRI, Meta Quest y pruebas sin visor en Editor. Fecha límite 14/12/2026. Ya hay prototipos, interfaz híbrida C y FEEL funcionando de modo aceptable; respeta TODOS estos sistemas. Lee AGENTS.md, Docs/PROJECT_SPEC.md, Docs/LEVEL_DESIGN_GOLF_TOY_ROOM.md, y revisa la implementación real antes de editar. EN CASO DE CONFLICTO, el documento nuevo actualiza el alcance antiguo de Mini Golf de nivel corto; conserva el contrato vigente de VR/cámaras/input.

OBJETIVO: crear un recorrido de Mini Golf/Puzzle MÁS LARGO Y ENTRETENIDO, en una sola escena continua, con curvas suaves, subidas, bajadas, plataformas elevadas, aberturas al vacío, dos atajos de alto riesgo y tres checkpoints. La ambientación futura será un CUARTO INFANTIL, así que toda la geometría debe poder ser reemplazada por modelos de LIBROS, REGLAS, BLOQUES y JUGUETES que estoy creando en Blender. NO generes mallas artísticas complejas ni dependencias nuevas.

Haz una copia/variante `Golf_Advanced` de la escena de prueba actual (respetar .meta y referencias) y preserva `Golf_01` como respaldo. Si la escena ya cambió de nombre, detecta la existente y usa nombres consistentes. Construye en capas separadas:
- `GameplayGeometry`: colliders físicos, suelo, rampas, paredes, triggers de meta, huecos de suelo REALMENTE ausentes, KillVolume y checkpoints;
- `ArtGeometry`: placeholders sencillos (colores/meshes removibles) con slots claros para modelos futuros;
- `Logic`: controlador y estados compartidos ya presentes;
- `ViewAnchors`: puntos estáticos de planificación/espectador, sin nuevas cámaras XR.

Sigue exactamente las seis secciones del documento LEVEL_DESIGN_GOLF_TOY_ROOM.md: (1) codos de bloques, (2) subida de libros + CP1, (3) bifurcación ruta segura vs puente-regla de riesgo + CP2, (4) slalom con hueco central, (5) bajada en L y segundo atajo + CP3, (6) meseta final con rebote y hoyo. NO hagas una pista recta con obstáculos aleatorios. Todas las rutas son físicamente transitables sin saltos: los atajos tienen mayor dificultad por anchura, giros y exposición a caídas, nunca por una mecánica de salto inexistente. Dos atajos y al menos dos vacíos/precipicios. Curvas por segmentos rectos de 20–35°, rampas en torno a 8–12° iniciales, corredores parametrizados según diámetro real D de la pelota (ancho seguro 7–9 D, atajos 3.5–5 D). Ajusta tras pruebas; NUNCA inventes escala que contradiga la física que ya tiene el proyecto.

Checkpoints: secuenciales y en lugares planos, con feedback, activados una sola vez, guardando posición segura de respawn y dirección. Al caer, penaliza +1 golpe adicional al tiro ya contado, restaura velocidad a cero, hace fade cómodo, recoloca en el último CP o inicio y vuelve a Planning. Evita respawns dentro de colliders, repetición de fallos y activación de CP mientras cae o salta. La bola debe poder llegar por la ruta segura sin caer y por atajos con puntería correcta.

Cámara: conservar SOLO un XR Origin, tracking del HMD y sistemas Planning/Aiming/Moving. Como el nivel es más largo, crea anclas de espectador por tramo y elige la adecuada ANTES de aplicar fuerza y DURANTE un fundido, nunca cambies la cámara en pleno movimiento por perseguir la bola. El modo BallFollow sigue disponible, sin roll/pitch del cuerpo físico. Vista superior debe abarcar o encuadrar el tramo relevante de una forma comprensible.

Integra con la interfaz C (golpes, CP 0/3 a 3/3, penalizaciones y meta), FEEL existente para checkpoint/caída/victoria, sin cámara shake. En Quest standalone usa colliders sencillos, objetos instanciados limitados, sin posprocesados costosos ni luces dinámicas excesivas. No crear efectos de audio nuevos si ya existen: reutiliza eventos/adaptadores.

ENTREGABLE TECNICO: escena jugable con nombres por tramos `S01..S06`, `StartAnchor`, `EndAnchor`, `SpectatorAnchor`, `ArtRoot` y `PhysicsRoot` o equivalentes integrados a lo que ya hay; un esquema de jerarquía; prefabs modulares de 5–7 tipos (suelo, muro, rampa, puente, bloque, checkpoint, vacío/trigger); atributos expuestos en Inspector; documentación en español con las dimensiones elegidas y lista de futuros FBX necesarios.

TRABAJA POR SUBFASES, SIN MODIFICAR TODO A CIEGAS: A) audita y crea geometría de prueba para S01-S02 verificando tiro y cámara; B) S03-S06, caminos seguros y atajos; C) checkpoints, respawn, HUD y eventos; D) prueba física, dificultad y regresiones. Si no puedes editar escenas automáticamente, usa un Scene Builder de Editor claramente aislado y NO destructivo, con botón de reconstrucción que preserve las referencias de gameplay ya conectadas o pídeme acciones exactas en Inspector.

CRITERIOS de aceptación: una ruta segura completa, dos atajos de riesgo, tres CP, al menos dos huecos reales, reinicio controlado, penalización una sola vez, hoyo válido, cámara confortable, continuidad de inputs PC/XRI, UI y FEEL. Si no puedes jugar desde Codex, no afirmes haber medido dificultad ni que es 100% completable: entrega un procedimiento de pruebas manuales repetible con potencia/dirección para verificar cada tramo. Diferencia lo verificado de lo pendiente para Meta Quest.
```
