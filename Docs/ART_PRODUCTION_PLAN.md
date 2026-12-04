# SphereShot VR — Plan de producción artística Blender → Unity

**Fecha:** 25 noviembre 2026 · **Versión:** 0.4 · **Responsable:** una persona · **Destino:** Quest Android standalone y simulador XR de Unity 6.6.

## Objetivo y restricciones

Estilo **low-poly estilizado**, materiales URP sencillos, colores y bordes ligeramente redondeados. Se prioriza consistencia y legibilidad en VR sobre polígonos o texturas realistas. Los modelos de decoración son independientes de la física ya verificada: reemplazar únicamente la **malla visible** bajo objetos existentes y **mantener colisionadores, rigidbodies, triggers, scripts, layers y dimensiones de juego**. Cuando un objeto de gameplay necesite colisión nueva, usar primitivas simples o compuestos; **no MeshCollider convexo arbitrario en mesa/pista dinámica**.

### Catálogo priorizado: billar — sala de juegos

| Prioridad | Modelo | Construcción sencilla | Uso / observación | Tiempo estimado* |
|---|---|---|---|---|
| P0 | Mesa de billar modular | Cubos para marco/patas/campo y cilindros para detalles; seis huecos VISUALES | Geometría y colliders de troneras/límites ya creados deben prevalecer; validar posiciones | 2–3 h |
| P0 | Bolas con materiales de color/número | Esferas de Unity; materiales/SDF opcional | Mantener Rigidbody/collider/masa, no rediseñar física | 20–35 min |
| P1 | Taco y triángulo | Cilindro alargado / tres listones | Decoración de pared/mesa; no requiere sistema jugable de taco | 20–35 min |
| P1 | Sofá | 5–8 cubos con bevel | Silueta reconocible, ubicado fuera de zona de juego | 30–45 min |
| P1 | Lámpara colgante | Cilindros y conos, luz estática/baked | Preferir iluminación estática; no demasiadas luces reales | 20–30 min |
| P1 | Soporte de tacos | Caja, listones y copias de cilindros | Reutiliza el mismo taco como submodelo | 20–30 min |
| P2 | Mesa auxiliar, cuadros, estantería | Cubos/texturas planas | Rellenan espacio visual si sobra tiempo | 30–60 min total |

### Catálogo priorizado: mini golf — habitación infantil

| Prioridad | Modelo | Construcción sencilla | Uso / observación | Tiempo estimado* |
|---|---|---|---|---|
| P0 | Bloques de madera grandes | Cubos con bevel, materiales pastel | Decoración y obstáculos reutilizables | 15–30 min |
| P0 | Libros apilados / rampas | Cajas delgadas y cubiertas de color | Obstáculos, rampas, delimitar recorridos | 20–35 min |
| P0 | Arco / túnel | Curva simple o malla desde semicírculo | Colliders laterales simplificados; verificar abertura | 25–40 min |
| P0 | Hoyo y banderín | Cilindros y plano triangulado | Meta ya creada debe conservar trigger | 10–20 min |
| P1 | Tren de juguete | Cubos, cilindros, ruedas | Prop decorativo o obstáculo estático | 30–45 min |
| P1 | Cubos de juguetes y estantería | Cubos modulares y copias | Fondo decorativo | 25–40 min |
| P1 | Cama infantil | Cubos con bevel y colchón | Silueta de cuarto infantil fuera del campo de juego | 25–40 min |
| P2 | Molino juguete | Cilindros/cubos y cuatro aspas | Solo animar si el gameplay existente lo permite | 45–70 min |

*Estimaciones de práctica de modelado tras aprender navegación/transformaciones; reservar margen por errores e importación.

### Piezas compartidas y ahorro de tiempo

- Construir el mismo tipo de **paredes, zócalos, piso y ventanas** para ambas habitaciones, cambiando materiales y decoración.
- Crear 1 prefab por prop; repetir bloques/libros/estantería con variaciones de escala y color (sin multiplicar materiales innecesariamente).
- Hacer decoración solamente donde se ve desde las posiciones `Planning`, `Aiming` y `StaticSpectator` (tomar capturas de estas tres vistas primero).
- Separar visuales (`ArtRoot/VisualMesh`) de física (`GameplayRoot/CollidersAndTriggers`). No parentar física dinámica a mallas escaladas no uniformemente.

## Tutoriales comprobados — ruta rápida

1. **Grant Abbitt — The Secret to Modeling Anything in Blender 3D** (unos 20 min). Método descomponer en primitivas; lámparas, muebles, bloques: https://www.youtube.com/watch?v=JxCVpRMa6k4
2. **Blender Beginner Project Low Poly Pool Table**. Para geometría de mesa y detalles: https://www.youtube.com/watch?v=ihTmemP9Bbw
3. **Mike Builds 3D — Build This Low Poly Sofa in Under 20 Minutes!**. Sofá y bevel: https://www.youtube.com/watch?v=xzJ7rGOsV5o
4. **Build a Cozy Low-Poly Isometric Room in Blender — Quick Beginner Tutorial**. Composición de cuarto, paredes y luz: https://www.youtube.com/watch?v=fxWpUSkKPl0

Verificar videos antes de basar la producción en una versión específica; no requiere aprender rigging, sculpting, Geometry Nodes ni materiales complejos.

## Pipeline de importación Blender → Unity 6.6 URP

### Carpetas de arte

Las rutas parten de `Assets/_SphereShotVR/Art`. Cada bloque tiene carpetas por uso para que el FBX original, el prefab editable y sus materiales compartidos se puedan localizar por separado.

| Carpeta | Subcarpetas | Contenido |
|---|---|---|
| `Models` | `Billiards`, `MiniGolf`, `RoomProps` | FBX exportados desde Blender. |
| `Prefabs` | `Billiards`, `MiniGolf`, `RoomProps` | Prefabs visuales y utilería reutilizable. |
| `Materials` | `Billiards`, `MiniGolf`, `Shared` | Materiales de render URP. Los `.physicMaterial` del juego están en `Assets/_SphereShotVR/Materials`. |

### Checklist de exportación e importación

- [ ] **Medir la pieza en Unity antes de modelar.** En la escena, usa el Inspector y `Edit Collider` para comprobar tamaño, orientación y puntos de contacto. Lee `Center`, `Size` o `Radius` junto con la escala de la jerarquía. Para la rampa mide la pendiente y las dos uniones. Para la mesa toma la altura del paño y la posición de las seis bocas.
- [ ] **Configurar Blender.** En `Scene Properties > Units`, usa `Metric` y `Unit Scale = 1.0`. Un metro en Blender debe medir una unidad en Unity. Coloca el origen de la mesa o del prop en un punto reconocible de su base, el de la rampa en el borde que usarás para alinear la unión y el de la bola exactamente en su centro. Usa `Object > Set Origin` o el cursor 3D para fijar el pivote y `Ctrl+A > Rotation & Scale` para aplicar la transformación del objeto. Para una pieza modular exportada sola, lleva su origen al cero de la escena de exportación.
- [ ] **Revisar geometría y normales.** Activa `Overlays > Face Orientation`. En modo de edición usa `Shift+N` si hay que recalcular las normales hacia fuera. Ajusta caras planas, bordes duros y suavizado antes de exportar. Si hay texturas, comprueba las UV y conserva nombres claros de los slots de material.
- [ ] **Exportar.** En `File > Export > FBX (.fbx)`, activa `Selected Objects`, filtra a `Mesh` y añade `Empty` únicamente si forma parte de la jerarquía que quieres conservar. Usa `Scale = 1.0`, `Apply Unit` cuando esté disponible, `Forward = -Z`, `Up = Y` como punto de partida y desactiva la exportación de animación para props estáticos. Exporta a la carpeta de `Models` correspondiente. [Manual de exportación FBX de Blender](https://docs.blender.org/manual/en/4.5/addons/import_export/scene_fbx.html)
- [ ] **Revisar el Inspector del FBX en Unity.** En `Model`, usa `Scale Factor = 1`, `Convert Units` activado, `Generate Colliders` desactivado y `Normals > Import` para conservar las normales de Blender. Pulsa `Apply` y compara una dimensión conocida con un cubo Unity de escala `(1, 1, 1)` en una escena temporal. Comprueba que la altura apunte a `+Y` y el frente previsto a `+Z`. Si el importador necesita compensar el eje en la raíz, `Bake Axis Conversion` aplica esa compensación a los datos del modelo. Verifica la orientación antes de ajustar a mano la pieza. [Importador Model de Unity 6.6](https://docs.unity3d.com/6000.6/Documentation/Manual/FBXImporter-Model.html)
- [ ] **Asignar materiales URP.** Crea un material compartido en `Art/Materials`, con `Universal Render Pipeline/Simple Lit` y superficie `Opaque` para color e iluminación sencillos. En el FBX ve a `Materials > Remapped Materials`, asigna el material por slot y pulsa `Apply`. Comprueba que el modelo no se vea rosa y que el color y los bordes se lean desde cerca de la bola. [Importador Materials de Unity 6.6](https://docs.unity3d.com/6000.6/Documentation/Manual/FBXImporter-Materials.html)
- [ ] **Montar una pieza por vez.** En la jerarquía existente añade `Visual` como hijo del objeto jugable o como hijo de un ancestro común con escala unitaria, según la escala del padre. Alinea el modelo con los colliders. Ajusta únicamente el transform del arte. Oculta el prototipo quitando la marca **solo** del `MeshRenderer` anterior, tras consultar la excepción para las bolas. Conserva activos los GameObjects que tengan colliders, triggers o scripts. Abre `Window > Analysis > Physics Debugger` y usa `Rendering > Force Overdraw` para comparar la geometría física con la visible antes de guardar. [Physics Debugger de Unity 6.6](https://docs.unity3d.com/6000.6/Documentation/Manual/PhysicsDebugVisualization.html)
- [ ] **Crear props reutilizables cuando haya modelos.** Coloca el FBX dentro de un GameObject raíz con escala unitaria y arrástralo a `Art/Prefabs/RoomProps`. Usa materiales compartidos. Deja la decoración fuera del recorrido de la cámara y de la bola. Añade un `BoxCollider`, `CapsuleCollider` o un conjunto pequeño de primitivas únicamente para un prop que deba bloquear el paso. Mantén libres las bocas, la caída, la rampa y el trayecto a la meta.

### Qué conservar en las escenas actuales

La geometría de juego y sus zonas usan la capa **Default (0)**. La sustitución visual debe conservar dicha capa y los ajustes de los colliders existentes, incluidos `Is Trigger`, centro, tamaño, radio y `Physic Material`.

| Escena y objeto | Componentes y referencias que se conservan | Montaje visual |
|---|---|---|
| `Billiards_01` · `Mesa`, `Paño`, `Bandas`, `Troneras` | `BoxCollider` del campo y sus alas, bandas y topes. Seis `BoxCollider` con `Is Trigger` y seis `BilliardsPocket` con su campo `Rules` apuntando a `BilliardsRules` de `Blanca`. Conservar `Rail Material` en las reglas. | Colocar el marco y paño artísticos bajo `Mesa`. Alinear superficie, bandas internas y aberturas. El marco o un borde redondeado no debe cubrir una tronera. |
| `Billiards_01` · `Bolas/Blanca` y tres objetivos | Cada bola lleva `Rigidbody` y `SphereCollider`. En `Blanca`, conservar `BallShooter`, `BallRestDetector`, `BilliardsRules`, `TurnCoordinator` y `DesktopShotInput`. Las tres bolas objetivo están referenciadas por `Targets` y `Additional Bodies`. `Vistas > XRViewCoordinator > Ball` apunta a `Blanca`. | En `Blanca`, conservar el `MeshRenderer` de raíz y cambiar la malla en su `MeshFilter` y los materiales del renderer. Los objetivos admiten un hijo visual centrado, que se ocultará con su GameObject padre al embocarlos. |
| `Golf_01` · `Pista` | `BoxCollider` de `Salida`, `Rampa`, `Plataforma alta`, los bordes físicos y `Obstáculo`. Conservar `Rail Material` de `GolfRules`. Los marcadores `Inicio del borde abierto` y `Fin del borde abierto` son visuales. | Alinear las superficies jugables, la pendiente y las juntas a los colliders. Dejar abierta la caída. Usar un hijo visual para el obstáculo. |
| `Golf_01` · meta, caída y checkpoint | `Meta` y `Caída` llevan `BoxCollider` de tipo trigger y `GolfZone`. `Zona segura alta` lleva el trigger de checkpoint. En `GolfRules` conservar `Goal Area`, `Checkpoint Area`, `Ball Spawn` y `Safe Respawn`. | `Marca de meta` es la pieza visual actual. Si se crea un aro o banderín, ubicarlo respecto a esa marca, dejando libre el volumen de `Meta`. |
| `Golf_01` · `Bola` | `Rigidbody`, `SphereCollider`, `BallShooter`, `BallRestDetector`, `TurnCoordinator`, `DesktopShotInput` y `GolfRules`. `Vistas > XRViewCoordinator > Ball` apunta a esta bola. | Conservar el `MeshRenderer` de raíz y sustituir malla y materiales allí, con origen en el centro y diámetro visible ajustado al collider. |

`BilliardsRules` y `GolfRules` buscan el `MeshRenderer` de raíz para ocultar la bola activa y mostrarla otra vez al reponerla. Para esas dos bolas, selecciona la submalla del FBX desde `MeshFilter > Mesh` y comprueba su tamaño y centro en la escena. Al asignar la submalla directamente al filtro no se copian los transforms del prefab importado. Si la raíz de la bola ya está escalada, compara el diámetro local de la submalla con el de la esfera original y corrige la malla en Blender. Conserva la escala de la raíz. El `SphereCollider` de raíz también sirve de referencia para la cámara en primera persona.

### Pruebas manuales sin visor

Ejecuta esta secuencia en Game view antes de poner la primera pieza y repítela tras cada sustitución importante. Abre `MainMenu`, elige **Entrada: ratón**, entra a cada modo con el mouse y usa el panel de depuración de escritorio. Anota yaw y potencia de los tiros útiles para repetirlos con los mismos valores.

1. **Ambos modos.** Espera los 10 s de planificación una vez y omítela en otro turno. Confirma la vista alta y la vista de apuntado junto a la bola. Pulsa `Disparar` una vez y comprueba que se cuenta un tiro, la cámara cambia con fundido y al terminar el movimiento regresa a planificación o aparece el resultado. Repite con `Espectador fijo` y `Seguir bola` en Ajustes.
2. **Billar.** Haz un tiro contra otra bola y uno contra una banda. Emboca un objetivo y comprueba que se retira y se actualiza el marcador. Emboca la blanca y comprueba que vuelve a aparecer. Reinicia y confirma que las cuatro bolas y el contador vuelven al inicio.
3. **Mini Golf.** Dispara hacia un borde y hacia el obstáculo. Sube la rampa y verifica que se activa el punto seguro de la plataforma alta. Prueba una caída antes del checkpoint y otra después. Comprueba penalización y reposición en salida y plataforma, respectivamente. Detén la bola dentro de la meta y confirma el resultado. Usa `Reintentar` y comprueba salida, punto seguro y golpes iniciales.
4. **Navegación.** Desde cada modo usa `Pausa > Menú principal` o el botón del resultado. Abre el otro modo y vuelve a entrar al anterior. Verifica que carga una partida nueva y que la consola no registra errores de referencias. Con XR Interaction Simulator repite un tiro y revisa que el arte no tape el objetivo ni el HUD en las vistas de planificación, apuntado y movimiento.

## Calendario realista

**Si se entrega el 30 de noviembre de 2026, desde el día 25 quedan cinco días:**

- **25 nov:** escoger paletas y tomar capturas de las vistas; practicar Blender 45–60 min; modelar mesa billar.
- **26 nov:** terminar mesa, bola/taco/sofá; exportar y comprobar colisiones; no añadir sala completa si hay errores.
- **27 nov:** crear 4–5 objetos infantiles modulares; integrarlos; dedicar resto a UI funcional.
- **28 nov:** terminar UI VR/PC, pulir tamaños y testear clicks con simulador; iniciar FEEL en eventos principales.
- **29–30 nov:** sonido/FX y control de calidad; pruebas de Quest si ya hay visor; build, informe y margen para errores.

**Solo si se amplía la entrega a diciembre (7–10 días):** agregar lámparas, estanterías, molino y decoración de fondo, refinamiento de materiales e iluminación baked, subtítulos de tutorial y segunda ronda de pruebas de confort.

## Criterios de aceptación de arte

- Mesa visual se alinea con límites y bolsillos; no cambia posición/masa/tamaño físico de bolas sin una razón concreta.
- Pista de minigolf sigue jugable con los mismos triggers y cámaras; arcos/rampas no obstruyen la meta.
- Los modelos se importan sin escalas extrañas, normales invertidas, materiales rosa ni referencias rotas.
- Desde las tres cámaras se distingue claramente dónde lanzar, dónde está el objetivo y qué obstáculos son interactivos.
- Hay una paleta coherente por habitación y no se degrada notablemente el rendimiento en el Editor; rendimiento en Quest sigue pendiente hasta tener visor.
