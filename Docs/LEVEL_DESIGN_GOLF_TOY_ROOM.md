# SphereShot VR — Mini Golf / Puzzle: «Circuito de juguetes»
**Fecha:** 4 de diciembre de 2026 · **Entrega objetivo:** 14 de diciembre de 2026.

## Visión
Un **único nivel continuo** de 5–8 minutos objetivo, ajustable tras pruebas, dividido en 6 tramos. La pelota se desplaza por una pista elevada dentro de una habitación infantil. El jugador planifica desde arriba antes de cada tiro y decide entre rutas seguras (más largas) y atajos arriesgados (más cortos, estrechos o con mayor requisito de precisión). El diseño debe ser legible en VR, no castigar por sorpresas invisibles.

La estética se construye después: libros, regla de juguete, bloques de construcción, tablas, cajas, túneles de bloques y banderita. **Primero colisionadores y primitivas independientes del arte**. Evitar curvas Bézier, loops verticales y esculturas complejas; simular curvas con segmentos rectos que giren suavemente.

## Medida paramétrica
Usar `D = diametroFisicoPelotaGolf` medido del SphereCollider del prototipo; TODAS las magnitudes son relativas a D; Unity 1 unidad = 1 m. Los valores son **puntos de partida a calibrar por física**, no medidas irrevocables:

- Ruta segura: ancho 7–9D, reducir a 6D solo para un desafío marcado.
- Atajo: ancho 3.5–5D, visible desde planificación y siempre alternativo (nunca obligatorio).
- Carril al lado de un vacío: mínimo 3.5–4D de superficie transitable + borde claro donde sea seguro.
- Huecos en suelo: al menos 2.5–3D de ancho para que el jugador entienda el riesgo; evitar que los atraviese accidentalmente por colisionadores invisibles.
- Rampas: inclinación inicial 8–12°; dividir subidas largas en 2-3 piezas. Bajada inicial 6–10°. Reducir si la potencia disponible no las supera.
- Curvas: aproximar cambios de dirección con módulos de 20–35° y uniones lisas, sin escalones entre BoxCollider/meshes.
- Radios libres junto a checkpoints y posiciones de respawn: suficiente para bola+colisiones y apuntar sin quedar atrapado.

## Esquema de recorrido (vista superior conceptual, NO posición exacta)

```text
 [INICIO]
    |
 [1] S de bloques / codo ancho (aprendizaje del rebote)
    |
 [2] Libros-rampa de subida (8-12°)
    |
  [CP1]  plataforma plana segura
    |
     +-----------------------+
     |                       |
 [3A] Rodeo ancho        [3B] Atajo de regla
      alrededor de           puente estrecho
      vacío central          sin barandilla
     |                       |
     +------------+----------+
                  |
                [CP2]
                  |
 [4] Zig-zag de bloques con hueco central visible
                  |
 [5] Bajada en L con rebote / segunda bifurcación
         /                          \
    Ruta segura              AtaJO diagonal corto
         \                          /
          +------------------------+
                  |
                [CP3]
                  |
 [6] Meseta final + último rebote + HOYO
```

**Tramo 1 — Curva de bloques (introducción):** 2 codos de 25–35° con paredes exteriores, ancho 8D; permitir golpe contra pared para corregir dirección. Sustitución futura: bloques rectangulares grandes y libros planos. La trayectoria debe poder completarse en 1–2 golpes sin precisión extrema.

**Tramo 2 — Subida de libros:** rampa hecha con 2–3 tablones inclinados, descansillo plano y paredes de borde. La pelota debe poder subir con un tiro de potencia razonable; nunca exigir salto. CP1 solo en la plataforma horizontal posterior.

**Tramo 3 — Primera decisión real:** un vacío rectangular central o franja sin suelo entre dos alternativas: (A) rodeo ancho de 8D y aproximadamente 1.6–2.0× la longitud del atajo; (B) puente estrecho de 3.5–5D tipo regla de madera, girado en planta y sin paredes laterales. Los dos caminos confluyen físicamente antes de CP2. Es posible llegar por ambos sin saltar.

**Tramo 4 — Zig-zag y peligro interior:** zig-zag en 3 módulos con bloques alternos. Incluir 1 hueco visible en el centro del tramo, dejando al menos una vía de borde de 4D por cada lado, o un rodeo claro. Los bloques pueden representarse como piezas de construcción y nunca deben cerrar por completo el avance.

**Tramo 5 — Descenso con segunda elección:** 1 bajada moderada en L, un muro de rebote ancho y una ruta segura que rodea un hueco de borde. Atajo diagonal por plataforma angosta de 4D; no requiere saltar. CP3 en plataforma grande donde se fusionan ambas rutas. Después de descender, añadir una zona de contención para que la inercia no provoque caídas inevitables.

**Tramo 6 — Final de precisión:** plataforma amplia y ligeramente elevada con el hoyo, algún bloque que obligue a un rebote leve o tiro angulado (evitar solución única milimétrica). Colocar bandera visible sin tapar el hoyo; completar cuando la bola entra y se estabiliza/cae en trigger auténtico. Se puede alcanzar en 1–2 tiros desde CP3 tras practicar.

## Checkpoints y fallos
- `CP1`, `CP2`, `CP3` en superficies planas, estables, seguras y **después de los obstáculos**. No colocar puntos de reaparecer sobre rampas, precipicios o colisionadores ajenos.
- Activar solo secuencialmente (CP1 -> CP2 -> CP3) con contacto real de la bola jugable, detección válida y sin que un rebote o una caída fugaz active un punto por accidente. Los dos ramales alternativos pasan a la misma meta de checkpoint.
- Si cae al vacío: detener tiro y física de forma segura, penalizar **+1 golpe adicional** (el tiro original ya se contabilizó), fundido de cámara, reaparecer en el último checkpoint activo con velocidad/angularVelocity 0, verificar no solape, transitar a `Planning` y mostrar aviso corto. Si aún no hay CP, volver al inicio.
- Evitar cadenas de caída/reaparición con cooldown y zonas de seguridad. No disparar simultáneamente evento «completado» y «caída».
- Al volver a intentar desde checkpoint, no resetear el contador ni los checkpoints ya conseguidos. Los atajos confluyen en las plataformas de checkpoint. Los checkpoints guardan reposición y la bola dentro de la copa decide la victoria.
- Una bola que sale por lado visible del circuito debe caer realmente; usar triggers `KillVolume` muy por debajo del suelo solo como recuperación, sin piso invisible que simule protección.

## Arquitectura y reemplazo por modelos de Blender
`Golf_Advanced` es copia o variante aislada de `Golf_01` actual. `GameplayGeometry` (floor, rails, ramp, triggers, checkpoints) separado de `ArtGeometry` (FBX, materiales, decorados). Cada tramo = prefab o GameObject independiente con `StartAnchor`, `EndAnchor`, `SpectatorAnchor` y nombre estable `S01..S06`. No editar geometría de arte ya modelada ni reutilizar colliders de muebles decorativos para gameplay sin autorización.

- Pista -> libros abiertos/plataformas de madera; rampas -> libros inclinados; paredes -> bloques Lego-like genéricos (sin logos), lápices grandes, lomos de libros.
- Puente estrecho -> regla plana; túnel opcional -> arco de bloques; slalom -> cubos y cilindros de juguete; banderín -> pieza simple.
- Materiales URP, colores pastel acordes a UI híbrida C; iluminación barata para Quest. Sin assets descargados automáticamente.
- Deben poder desactivarse las mallas de arte sin modificar físicas o pruebas.

## Cámara y usabilidad VR
- Reutilizar planificación `Planning` por tiro (10s u omitir), apuntado desde bola, espectador estático durante desplazamiento por defecto, modo seguimiento sin roll ni pitch forzado. Nunca forzar orientación del HMD.
- Anclas de espectador **por tramo** (S01..S06) elegidas según zona de la bola al preparar tiro. Recolocar con fade **antes del disparo**, no a mitad de recorrido. Permitir ver pelota y zona de riesgo; si un disparo cruza varios tramos, el modo espectador estático puede no mostrar el final, pero no mover la cámara abruptamente: mostrar aviso de posición/usar vista panorámica para la siguiente planificación.
- HUD compacto: tiros, checkpoint actual, penalizaciones, modo cámara y meta. FEEL en choques y checkpoints, sin sacudidas ni FOV; guardar la estética C existente.

## Criterios de aceptación
1. Ruta segura completa desde inicio hasta hoyo sin usar atajos, sin saltos obligatorios.
2. Dos atajos transitables y realmente más cortos, con peligro visible y mayor exigencia.
3. Al menos dos huecos/precipicios funcionales, uno interior o entre ramales y otro al borde.
4. Tres CP en orden, cada uno con feedback + spawn seguro.
5. Caída incrementa penalización solo una vez, restaura estado de cámara y deja jugar otra vez.
6. Ni la física, ni las mallas FBX, ni la UI, ni FEEL se pierden al cargar/recargar escenas.
7. Completar con pruebas PC y XRI Simulator; señalizar toda prueba pendiente con Quest.
8. Mantener la visibilidad del camino en planificación, sin trampas fuera de cámara o giros de vértigo.

## Investigación y precedentes
- Rutas seguras vs atajos difíciles: https://crazygolfgame.com/articles/designing-mini-golf-holes/
- Puentes y obstáculos físicos sencillos: https://www.mountainmistminigolf.com/group-outings
- Ejemplo de caminos divididos: https://www.roadarch.com/minigolf/oh.html
- Recomendaciones de variedad de golpes, rampas y giros: https://minigolfspots.com/learn/mini-golf-course-design
- Modularidad de obstáculos: https://www.thisoldhouse.com/yards/how-to-build-a-miniature-golf-course
