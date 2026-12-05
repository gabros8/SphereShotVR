# Golf_Advanced — Circuito de juguetes

Entrega objetivo: 14 de diciembre de 2026. El trazado sigue [LEVEL_DESIGN_GOLF_TOY_ROOM.md](LEVEL_DESIGN_GOLF_TOY_ROOM.md) y usa la bola existente de `Golf_01`.

## Generación y configuración en Unity

1. Sal de Play Mode. Cuando terminen de compilar los scripts, ejecuta **SphereShot VR > Mini Golf > Generar o actualizar Golf_Advanced**. El generador copia `Golf_01` la primera vez y guarda únicamente la variante.
2. Desde `MainMenu`, selecciona **Mini Golf**. El menú usa `Golf_Advanced` cuando el asset existe. También puedes abrir `Golf_Advanced.unity` por separado para inspeccionarlo. Evita abrir las dos pistas simultáneamente al probar en Play Mode.
3. En `Logic > GolfAdvancedCourse`, revisa anchos en D, pendientes y tiempo de contacto con CP. Para aplicar cambios de trazado, guarda la variante y ejecuta de nuevo el comando. Los campos `Sections` y `Checkpoints` muestran anclas, triggers, soportes y poses de reposición.
4. Para un build, agrega `MainMenu`, `Billiards_01` y `Golf_Advanced` en la lista de escenas del **Build Profile** que vayas a usar. El generador conserva la lista actual del proyecto y permite probar navegación desde el Editor sin cambiarla.

## Jerarquía

```text
GameplayGeometry
└─ Generado
   ├─ S01 … S06 · superficies y bandas
   └─ KillVolume · trigger de recuperación
ArtGeometry
├─ Generado / S01 … S06 · placeholders
└─ FBX / S01 … S06 · sitio para añadir modelos propios
Logic
├─ GolfAdvancedCourse · CP, selector de tramo y referencias del hoyo
└─ Bola · Rigidbody, GolfRules, BallShooter, TurnCoordinator, input
ViewAnchors
└─ Generado / S01 … S06
   ├─ StartAnchor / EndAnchor
   ├─ PlanningAnchor / SpectatorAnchor
   └─ Poses de reposición en S01, S02, S03 y S05
Vistas y cámara de escritorio del prototipo
```

El generador reemplaza los hijos `Generado`. Guárdate el arte futuro bajo `ArtGeometry/FBX` u otro hijo fuera de `Generado`. Puedes apagar un tramo visual para comprobar sus colliders. Los módulos se guardan en `Assets/_SphereShotVR/Art/GolfAdvanced/Modules`: **Suelo, Muro, Rampa, Puente, Bloque, Checkpoint y Vacio**. Son prefabs físicos de caja. Los codos y el rodeo utilizan tiras trianguladas sencillas con una sola línea de unión compartida por módulo. Los meshes se regeneran en su archivo y mantienen sus GUID. El hoyo físico reutiliza `GolfCup`.

## Dimensiones de partida

El diámetro del prototipo es **D = 0,28 m**. El generador obtiene D del SphereCollider en la copia. El ancho nominal seguro es **8 D (2,24 m)** y el de los atajos **4 D (1,12 m)**. El centro de S04 deja un hueco de **3 D (0,84 m)** y carriles laterales de **4,2 D (1,18 m)**. La subida de libros usa dos piezas de **10°** y gana unos **0,59 m**. La caída en L usa **9°** y la rampa final **8°**. Los rodeos S03 y S05 miden aproximadamente **1,89×** y **1,70×** sus respectivos atajos entre los puntos de trazado.

| Tramo | Ruta y modelos futuros |
|---|---|
| S01 | Dos codos de 30°. Libros planos y bloques para guías. |
| S02 | Dos rampas de libros y plataforma de descanso CP1. |
| S03 | Rodeo ancho y regla en diagonal sin barandillas. Libros/plataformas, regla plana y marca de CP2. |
| S04 | Tres módulos de slalom, hueco interior de 3 D y carriles de borde. Bloques alternos, libros bajos y marcas de peligro. |
| S05 | Bajada en L, banda de contención, rodeo de borde y diagonal expuesta. Libros inclinados, tablas, bloques y plataforma CP3. |
| S06 | Ese acceso sube a una meseta ancha con bloque de rebote, copa física y bandera. Meseta de libro o caja, inserto de copa y banderín. |

Coloca cada FBX con colliders de presentación desactivados. Alinea las superficies visibles contra la física y deja las juntas y bocas despejadas. Los modelos de muebles o habitación se añaden aparte.

## Prueba manual repetible

Las potencias son **semillas de prueba**, pendientes de calibración en el Editor. Registra en cada intento el tramo, la posición inicial, el ángulo, la potencia y la posición de parada. En el panel desktop, +Z corresponde a 0° y +X a 90°. Desde una posición distinta, recalcula el ángulo hacia el siguiente centro en `Scene` o la vista de planificación. Ajusta potencia en saltos de 3–5 puntos porcentuales y vuelve a probar.

| Tramo | Secuencia inicial para PC |
|---|---|
| S01 | Prueba cerca de **0°, +30°, 0°** sucesivamente con **8–13 %**, apuntando a las salidas de los codos. Haz primero una pasada sin tocar banda y luego prueba un rebote. |
| S02 | Desde el pie apunta a **0°** y empieza en **35 %**. Si paras en la rampa, continúa al centro plano. Verifica **CP 1/3** tras contacto estable. |
| S03 | Desde CP1 coloca la bola hacia la derecha, alinea la flecha con el acceso desplazado y cruza a **−16,5°** con **12–20 %** como punto de partida. Un tiro a 0° por el centro apunta al vacío antes de alcanzar la regla. Para el rodeo, apunta a los centros de cada segmento con **8–14 %** y termina en CP2. Prueba cada ramal en partidas separadas. |
| S04 | Entra por la zona plana y apunta al carril izquierdo o derecho. Usa **6–12 %** y cruza paralelo al hueco. Para probar caída, dirige deliberadamente a su centro. |
| S05 | Descenso inicial a **0°**, con **6–10 %**. Después prueba el rodeo en L por la guía exterior. En otra partida entra a la diagonal con aproximadamente **76°** y **10–14 %**, ajusta por cada quiebre y termina en CP3. |
| S06 | Desde CP3 apunta hacia +X, por ejemplo **90°** para acceder a la rampa, con **18–25 %**. Bordea el bloque y apunta desde la meseta al hoyo con **4–8 %**. Confirma que la bola cae y se estabiliza. La copa debe cerrar la partida aunque queden CP sin registrar. |

**Regresiones**. Antes del CP1 provoca dos caídas en intentos separados. Tras cada una, el tiro original cuenta, se añade una penalización, la bola vuelve al inicio con velocidad cero y aparece Planning. Repite desde cada CP y comprueba la misma orientación y la puntuación conservada. Reinicia y confirma **CP 0/3**, bola al inicio y penalizaciones en cero. Comprueba que un CP posterior visitado antes del esperado no se activa.

**Cámaras e input**. En PC repite un tiro corto de cada tramo en vista fija. Revisa que la transición ocurra antes del impulso y que la vista permanezca anclada si la bola pasa a otro tramo. Repite con **Seguir bola**. En el simulador usa el controlador configurado en el prototipo y comprueba el gesto, la selección UI y los fundidos de avance y caída. Revisa que solo la cámara activa tenga AudioListener. Repite un tiro y un reinicio en `Golf_01` y Billar.

**Test Runner**. Después de generar, ejecuta `GolfAdvancedPlayModeTests.GeneratedSceneHasContinuousRoutesAndRealVoids` desde EditMode. Entra temporalmente en Play Mode y comprueba suelo en ambos ramales, tres vacíos reales, tres CP, una cámara y el fondo del hoyo. La dificultad, la finalización física y el confort con Quest requieren las pruebas manuales.
