# Billar individual en SphereShot VR

Entrega prevista el 14 de diciembre de 2026. Alcance del modo definido en `REGLAS_BILLAR_SOLO.md`.

## Escena de autoría Billiards_Editable

Abre `Assets/_SphereShotVR/Scenes/Billiards_Editable.unity` directamente. Es una copia independiente de la mesa que el autor alineó en `Billiards_01`. Se conservó la instancia de `MesaBillar.fbx` y los ajustes de sus colliders. El menú sigue abriendo `Billiards_01`.

En Hierarchy, selecciona **Mesa**. Contiene **VisualRoot**, **PhysicsRoot**, **Bolas** con las 16 bolas y las tres anclas de vista. Usa una escala uniforme X/Y/Z para redimensionar todas esas piezas juntas. El rig y la cámara quedan fuera de ese nodo. Las bolas 1–15 tienen sus materiales y números guardados y los Rigidbody de los objetivos permanecen cinemáticos hasta el saque. La blanca conserva un cuerpo dinámico.

En **Mesa > Bolas > Blanca > Billiards Rules**, el campo **Authored Physics Root** apunta a **Mesa > PhysicsRoot**. Este enlace activa el modo que lee el rack guardado. Deja los objetivos ordenados del 1 al 15 en **Targets**. Si mueves una bola en Edit Mode y guardas, esa será su posición al arrancar y al repetir el saque. La calibración y la creación automática siguen asociadas a la escena original.

En la copia actual hay **8,43 m de largo** y **3,86 m de ancho** entre bandas. Para llevar el largo a **2,54 m** sin romper la alineación del modelo y los colliders, usa aproximadamente **0,3013** en los tres ejes de **Mesa**. El ancho resultante es de unos **1,16 m** porque la mesa actual tiene una proporción diferente de 2:1. El diámetro de las bolas del rack quedará en **57,15 mm** con ese factor. Evita cambiar el importador del FBX para editar una sola escena, pues ambas instancias usan el mismo asset.

Prueba la escena abierta por separado. Entra a Play Mode, confirma las 16 bolas en Hierarchy, haz un saque y prueba **Reiniciar** y **Repetir saque**. Sal, cambia de forma reversible la posición de la bola 1, vuelve a entrar y comprueba que la conserva también al reiniciar. Deshaz esa edición de prueba antes de guardar si quieres conservar el rack inicial.

## A. Escena y rack

`Billiards_01` conserva la blanca, sus referencias de cámara y entrada, el paño, las bandas y los seis triggers de tronera. La escena guardada tiene tres bolas objetivo de referencia. Al cargarla en Play Mode se reutilizan esas tres y se crean doce copias físicas con el mismo perfil de Rigidbody, collider y material. Se asignan números estables del 1 al 15 y se colocan en cinco filas. Las bolas provisionales llevan números y color, con fondo claro y banda de color en las rayadas. La negra va en medio de la tercera fila y las esquinas posteriores son 6 y 15.

La referencia es una mesa de pool de **9 pies**. En el modelo Blender, mide **1,27 m en X y 2,54 m en Z entre las caras interiores de las bandas**. Usa bolas de **0,05715 m de diámetro**. Coloca el origen de la mesa en el centro del paño a `Y = 0`. En Unity las bandas interiores quedan en `X = ±0,635 m` y `Z = ±1,27 m`. Si modelas patas y sala, puedes situar el piso unos **0,76 m** por debajo del paño. El tamaño exterior depende del acabado y las bocas provisionales son las del prototipo escalado. [Especificaciones WPA, secciones 2, 5 y 16](https://www.wpapool.com/wp-content/uploads/2024/01/RECOMMENDED-EQUIPMENT-SPECIFICATIONS.pdf)

El rack se monta con **1,5 mm de separación** entre bolas adyacentes. Sus quince objetivos se mantienen cinemáticos hasta el comienzo del saque. La calibración ocurre en Play Mode sobre `PhysicsRoot` y se ajusta el encuadre de Billar para la superficie nueva.

### Montaje de la mesa Blender en el Inspector

1. Abre `Assets/_SphereShotVR/Scenes/Billiards_01.unity` fuera de Play Mode. Haz un commit con el estado actual antes de guardar un montaje visual.
2. Selecciona `Mesa` en Hierarchy. Crea el hijo vacío `VisualRoot` con transform local de identidad. Coloca una instancia del FBX debajo de ese hijo. En Blender usa unidades métricas y comprueba las medidas entre bandas antes de exportar. Si el FBX ya mide lo indicado, importa a escala 1. Ajusta la instancia en Scene view y compara el paño y las seis bocas con los colliders en Play Mode. Deja los colliders del FBX desactivados en la instancia visual.
3. Puedes crear también `PhysicsRoot` bajo `Mesa` con transform de identidad y mover allí los objetos existentes `Paño`, `Bandas` y `Troneras`, manteniendo sus transforms globales. Si se quedan donde están, el juego hace esta agrupación al cargar. Los renderers provisionales de la física se ocultan si hay un renderer activo en `VisualRoot`.
4. En `Bolas/Blanca`, conserva referencias de `BallShooter`, `BallRestDetector`, `TurnCoordinator`, `DesktopShotInput` y `BilliardsRules`. Los doce objetivos adicionales y la lista de reposo se completan automáticamente.
5. Revisa la alineación en Play Mode con `Window > Analysis > Physics Debugger`. El FBX del usuario no estaba presente durante esta integración. La validación de alineación con ese modelo queda pendiente.

## B y C. Partida y controles

- El saque es el primer impulso del rack, incluido el rack que se rearma al elegir **Repetir saque**. Repetir conserva tiempo, tiros y faltas de la sesión. **Reiniciar partida** restaura también las estadísticas.
- El resultado se decide al parar las bolas activas. Se conserva el límite de seguridad existente del lanzador, que detiene cuerpos si se agota el tiempo del tiro. El tiempo del marcador excluye pausas.
- Con negra embocada en el saque, **Reponer bola 8** conserva las posiciones y el avance de colores. Si hubo scratch, la blanca se pone detrás de la línea de cabecera. **Repetir saque** rearma las 15.
- Si no entró ninguna bola objetivo y menos de cuatro objetivos distintos tocaron bandas en el saque, aparece la opción de aceptar la posición o repetir. La blanca no cuenta como bola a banda. El contacto se toma de las bandas del prototipo, identificadas por su material físico.
- La reposición de la 8 empieza en el punto de pie. Busca hacia el fondo de la mesa, luego hacia la cabecera y finalmente usa una cuadrícula segura si la línea está ocupada. La búsqueda consulta las bolas activas y se limita al paño central. Una bola de color fuera de mesa se recupera sin contarla como embocada.
- Las opciones usan el mismo panel World Space que el resto del juego. En Editor, las teclas **1** y **2** eligen la primera y segunda opción del saque. Con XR se usa el ray interactor del rig. Los efectos existentes de tronera y marcador se conservan. El panel de victoria o derrota anima solo el título.

## D. Pruebas

- **Reglas EditMode**. Abre `Window > General > Test Runner > EditMode` y ejecuta `BilliardsSoloMatchTests`. La misma fixture puede ejecutarse sin Unity porque el modelo de reglas es C# puro.
- **Arranque de escena**. En Test Runner ejecuta `BilliardsRackPlayModeTests.ExistingSceneLoadsAPlayableRack`. La prueba entra temporalmente en Play Mode, abre la escena real y revisa las 16 bolas, la colocación de la 8 y la separación entre cuerpos.
- **PC**. Desde `MainMenu`, elige **Entrada: ratón**, abre Billar y usa **Continuar** y el panel de dirección, potencia y **Disparar**. Prueba un saque débil sin troneras, elige **Aceptar posición** y haz otro tiro. Reinicia y prueba también **Repetir saque**. Confirma que ningún tiro entra mientras se espera una decisión.
- **XR Interaction Simulator**. Entra desde el menú con **XR simulado**. Selecciona el control derecho con `]`, inicia el gesto con el binding `Trigger` mostrado por el simulador, gira el control para dirigir y desplázalo hacia atrás para dar potencia. Suelta el gatillo. En el panel de saque apunta al botón y usa selección XR. Comprueba que no sale un tiro al pulsarlo.
- **Casos de resultado**. Verifica negra prematura, última de color con negra en ambas órdenes, negra tras limpiar las 14, scratch ordinario con un color, negra con scratch en saque, y negra fuera de mesa. Para reproducir casos poco frecuentes en PC, durante el movimiento coloca las bolas desde Scene view cerca de la boca que quieres probar. Si haces eso, el tiro sirve para comprobar flujo y triggers, sin tomarlo como prueba del comportamiento natural de la física.
