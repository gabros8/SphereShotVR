# SphereShot VR — Bitácora de verificaciones

**Creado:** 19 de noviembre de 2026. **Estado inicial:** SIN EVIDENCIA DE IMPLEMENTACIÓN O PRUEBAS. El usuario todavía no dispone de un visor Meta Quest y el proyecto no estaba iniciado al preparar esta documentación.

> Codex: registra únicamente resultados observados en su entorno o confirmados explícitamente por el usuario, especificando fecha, escena, modo de ejecución y mensaje de error cuando corresponda. La existencia de un script no equivale a una prueba superada. No inventes logs ni sesiones.

| Prueba | Estado inicial | Evidencia / notas |
|---|---|---|
| Unity 6.6, proyecto abierto sin errores | Pendiente | Revisar Console en PC |
| Paquetes XR/XRI/URP inspeccionados | Revisión estática | Manifest, lock y referencias de los Samples comprobados |
| `XR_SmokeTest` en Play Mode con XR Interaction Simulator | Pendiente | Generar la escena y mover el HMD y los dos controles |
| DesktopShotInput (ángulo/potencia/disparar) | Pendiente | Tres disparos seguidos desde Game view |
| Simulación XR de gesto físico | Pendiente | Tracking + trigger + displacement |
| Planificación previa a cada tiro | Pendiente | 10 s o Skip |
| StaticSpectator durante disparo | Pendiente | Fade completo ANTES de impulso |
| BallFollow sin rotar con la bola | Pendiente | No roll/pitch artificial |
| Billiards_01 completo | Pendiente | Embocar 3 bolas + victoria |
| Golf_01 completo | Pendiente | Rampa + meta + victoria |
| Cambio de modos desde menú | Pendiente | Ambas escenas |
| Compilación Android APK | Pendiente hasta disponer del entorno | Android/ARM64 |
| Prueba física Meta Quest y confort | Pendiente: no hay visor | Validar cuando llegue |

## Registro cronológico

### 2026-11-19 — Preparación documental

- Se actualizaron las instrucciones del proyecto para pruebas por simulación y depuración de escritorio.
- No se ejecutó Unity, no se compiló un APK y no se realizaron pruebas sobre dispositivo físico al redactar la documentación.

### 2026-11-19 — Etapa 0, auditoría XR de escritorio

- **REVISIÓN ESTÁTICA.** Unity `6000.6.6f1` (revisión `d20c9ac777da`). El manifest y el lock coinciden para URP 17.6.0, Input System 1.20.0, XR Plug-in Management 4.7.0, OpenXR 1.18.0, XRI 3.6.1, XR Core Utilities 2.6.0 y Unity OpenXR: Meta 2.6.1. Graphics apunta a `Performance URP Config`. El Player usa Input System.
- **REVISIÓN ESTÁTICA.** La carpeta `Assets/Scenes` contiene `BasicScene`, `SampleScene` y una `XR_SmokeTest` previa con dos cámaras y dos `AudioListener` activos. Su XR Origin tiene seguimiento de HMD, pero carece de controladores. Se conservó esa escena y se añadió un menú de Editor que genera `Assets/_SphereShotVR/Scenes/XR_SmokeTest.unity` a partir del prefab de Starter Assets.
- **REVISIÓN ESTÁTICA.** Starter Assets y XR Interaction Simulator 3.6.1 están importados. El ajuste XRI referencia el prefab del simulador actual y habilita su instancia automática solo en Editor. El modo clásico está desactivado.
- **REVISIÓN ESTÁTICA.** El loader OpenXR y el arranque XR están habilitados en Standalone y Android. Para Android se encontraron habilitados Meta Quest Support y Oculus Touch Controller Profile. Confirmar el perfil Meta Quest activo en `File > Build Profiles` cuando se prepare el APK.
- **Evidencia previa del Editor.** `Logs/Editor.log` registra `xrCreateInstance: XR_ERROR_INITIALIZATION_FAILED`, seguido de `Failed to initialize subsystem OpenXR Display` y `xrPollEvent: XR_ERROR_FUNCTION_UNSUPPORTED` para el loader Windows. Para repetir la prueba sin runtime físico, desactivar `Initialize XR on Startup` en la pestaña de Standalone de XR Plug-in Management. Mantener la configuración Android.
- **Compilación aislada.** Roslyn compiló `XRSmokeTestBuilder.cs` contra las referencias locales de Unity 6000.6.6f1. **VERIFICADO EN EDITOR: pendiente.** Falta ejecutar el menú y observar la traslación y rotación del HMD y ambos controles en Play Mode, con Console abierta.
- **PENDIENTE EN VISOR.** APK en Quest: `NOT TESTED`. Quedan pendientes la compilación Android, el tracking real, la estereoscopía, el confort y el rendimiento.

### 2026-11-19 — Etapa 1, disparo de escritorio

- **REVISIÓN ESTÁTICA.** Se añadió el menú `SphereShot VR > Crear escena Desktop_Prototype`. El generador prepara suelo, cuatro paredes, cámara fija, luz, bola dinámica y un panel de Editor. La escena se guarda al ejecutar el menú.
- **Compilación aislada.** Roslyn compiló los scripts y pruebas con las referencias de Unity `6000.6.6f1`. También compiló el runtime con `UNITY_ANDROID` y sin `UNITY_EDITOR`, sin referencias a UnityEditor, XRI ni Input System. Esto no equivale a una compilación APK.
- **Pruebas de lógica.** Diez casos NUnit ejecutados fuera de Unity con sus ensamblados administrados confirmaron las zonas muertas, límites, normalización del comando y rechazo de entradas inválidas.
- **Prueba física por lotes: bloqueada.** Unity 6000.6.6f1 se inició en un proyecto temporal, pero el cliente de licencias rechazó la conexión y el registro mostró `Licensing initialization failed after 74.85s`. La prueba de tres impulsos no llegó a ejecutarse.
- **VERIFICADO EN EDITOR: pendiente en Game view.** Falta generar la escena en el proyecto y comprobar tres disparos con el panel, la flecha, el bloqueo durante movimiento y el reinicio.
- **PENDIENTE EN VISOR.** El APK y el gesto con controladores físicos quedan para la integración XR y la prueba en hardware.

### 2026-11-19 — Reinicio de la bola en Desktop_Prototype

- **Observado por el usuario en Play Mode.** El contador volvía a cero al reiniciar, pero la bola seguía visible en su última posición. Al disparar otra vez aparecía en el punto inicial y ejecutaba el tiro.
- **REVISIÓN ESTÁTICA.** El Rigidbody de la escena usa interpolación. El reinicio ahora la suspende durante el reposicionamiento, sincroniza el Transform con física y pone la bola en reposo. El cambio compiló contra Unity 6000.6.6f1.
- **PENDIENTE EN EDITOR.** Pulsar Reiniciar con la bola en movimiento y repetir con la bola en reposo lejos del punto inicial. Confirmar el retorno visible y contador cero antes de otro disparo.

### 2026-11-19 — Etapa 2, vistas y ciclo de turnos

- **Confirmación del usuario.** El reinicio de la bola en `Desktop_Prototype` ya funciona después de la corrección de etapa 1.
- **REVISIÓN ESTÁTICA.** Los generadores de `Desktop_Turns` y `XR_Turns` comparten arena, meta provisional, física, estados y transiciones. Cambia la fuente activa de `ShotCommand`. Los scripts compilaron con las referencias de Unity 6000.6.6f1 en configuraciones `UNITY_EDITOR` y `UNITY_ANDROID` sin símbolos de Editor.
- **REVISIÓN ESTÁTICA.** El reposicionamiento ocurre en negro. `ShotPreparing` conserva el comando hasta que la vista se revela y, en el siguiente paso de física, se ejecuta el único impulso. En XR solo se escribe la posición y el yaw del origen. El rig mantiene su orientación durante el seguimiento de bola.
- **VERIFICADO EN EDITOR: pendiente.** Esperar 10 s de planificación en una prueba y saltarla en otra. Con 0° y 10 % comprobar el regreso a planificación. Probar el mismo tiro en ambas vistas y observar contador y posición durante el fundido. Reiniciar durante `ShotPreparing` y comprobar que el contador sigue en cero. Para la rama de victoria, reiniciar y disparar recto a máxima potencia hacia la meta verde.
- **XR SIMULADO: pendiente.** Con el simulador activo, mover el HMD durante el espectador fijo. En apuntado, sostener el gatillo virtual, desplazar el controlador derecho hacia atrás y soltar. Confirmar que el tiro pasa por el mismo fundido. Probar cancelación con el botón secundario.
- **PENDIENTE EN VISOR.** Validar el fundido por ojo, tracking, altura de las vistas, calibración física y confort de `BallFollow`. APK `NOT TESTED`.

### 2026-11-25 — Primera persona y gesto lateral

- **Confirmado por el usuario.** Las pruebas sugeridas de Desktop_Turns funcionaron. En XR_Turns se confirmó la potencia con el control virtual y quedó por comprobar el ángulo lateral.
- **REVISIÓN ESTÁTICA.** En ambas escenas la vista de bola sitúa los ojos sobre el eje vertical de la esfera. BallFollow sigue la posición interpolada sin copiar el giro. En XR el gesto congela la dirección horizontal del HMD y el simulador restringe la traslación virtual de la cabeza solo en las vistas de bola. El tracking físico permanece activo.
- **PENDIENTE EN EDITOR.** Verificar ángulos de signo opuesto con T + A/D, carga con S, bloqueo al seleccionar el HMD y liberación del desplazamiento al volver a vista libre.

### 2026-11-25 — Colisión del rig y ángulo de tiro XR

- **Observado por el usuario.** La bola se desplazaba cuando la cámara entraba en apuntado y el panel no registraba cambios de ángulo ni potencia durante el gesto.
- **REVISIÓN ESTÁTICA.** Se encontró un CharacterController activo en el prefab XR. El coordinador lo desactiva para el rig de presentación. El simulador conserva el modo de control derecho si se repite el corchete en apuntado. El gatillo se lee por cambios de estado pulsado y el ángulo usa la rotación horizontal relativa del control.
- **Pruebas de lógica.** 15 casos NUnit aprobados fuera de Unity. Incluyen signos opuestos de giro, límites, zona muerta, proyección horizontal y potencia.
- **PENDIENTE EN EDITOR.** En XR_Turns, comprobar que la bola permanece quieta al entrar en apuntado, que T + flechas modifica el ángulo, que T + S modifica la potencia y que al soltar T se ejecuta un único tiro con fundido.

### 2026-11-25 — Lectura de gatillo y pose simulados

- **Confirmado por el usuario.** La cámara queda mejor situada y el problema de desplazamiento al entrar en apuntado desapareció. El panel seguía sin registrar ángulo o potencia y el gatillo no generaba un tiro.
- **REVISIÓN ESTÁTICA.** La ruta de Editor lee el gatillo del lector del simulador y la posición y rotación del dispositivo XR virtual derecho. La selección derecha, el rastreo y el foco aparecen en el panel. Editor y configuración protegida para Android compilaron con las referencias locales de Unity 6000.6.6f1.
- **PENDIENTE EN EDITOR.** Verificar que el panel reconoce T, que las flechas cambian el ángulo y S la potencia, y que el disparo se ejecuta después de soltar el gatillo.

### 2026-11-25 — Etapa 3, Billar MVP

- **Confirmado por el usuario.** La entrada del control virtual de XR_Turns quedó funcional antes de iniciar el billar.
- **REVISIÓN ESTÁTICA.** El menú de etapa 3 genera Billiards_01 con una blanca, tres objetivos y seis aberturas con sensores inferiores. Compilación aislada aprobada para Editor y runtime Android con referencias de Unity 6000.6.6f1. Se comprobó la geometría de los cuatro puntos de salida, la separación inicial y las seis aberturas. Las líneas iniciales de +45° y −45° apuntan, respectivamente, al objetivo rojo y a la tronera lateral izquierda.
- **REVISIÓN ESTÁTICA.** El detector compartido exige que todas las bolas activas estén bajo los umbrales lineal y angular durante 0.75 s. Las reglas retiran cada objetivo una sola vez, resuelven la falta y buscan un sitio libre para la blanca antes de permitir otro tiro o declarar victoria.
- **PENDIENTE EN EDITOR.** Generar Billiards_01, confirmar colisiones, embocado, falta, reposición con el punto inicial ocupado, reinicio y victoria al terminar de rodar las bolas. El proyecto tiene una sesión de Unity con archivo de bloqueo y no se ejecutó la escena desde esta sesión de trabajo.
- **PENDIENTE EN VISOR.** El MVP de esta escena se prueba desde el panel de PC. La ruta XR confirmada corresponde a XR_Turns. APK y billar en Quest pendientes.

### 2026-11-25 — Encuadre de espectador en Billiards_01

- **Confirmado por el usuario.** El billar funciona correctamente.
- **REVISIÓN ESTÁTICA.** Billiards_01 activa Use Planning For Spectator. El espectador fijo reutiliza la posición y orientación de planificación durante el tiro. Falta comparar los encuadres en Game view después del cambio.

### 2026-11-25 — Etapa 4, Mini Golf y menú

- **Confirmado por el usuario.** Billar funciona con el encuadre de espectador ajustado.
- **REVISIÓN ESTÁTICA.** Roslyn compiló por separado Assembly-CSharp y Assembly-CSharp-Editor contra las referencias de Unity 6000.6.6f1. También compiló el runtime con UNITY_ANDROID y sin UnityEditor. La geometría comprobada incluye la unión de tramos, el punto alto de reposición, la zona meta, una línea hacia la abertura derecha y una línea con holgura lateral respecto al obstáculo.
- **REVISIÓN ESTÁTICA.** La navegación en Play Mode abre MainMenu, Billiards_01 y Golf_01 por ruta. Golf usa DesktopShotInput, ShotCommand, BallShooter, BallRestDetector, TurnCoordinator y XRViewCoordinator. Los escenarios existentes y la lista de escenas de build se conservaron.
- **PENDIENTE EN EDITOR.** Ejecutar el generador y probar las dos entradas y salidas desde Game view, ascenso y rebotes de la rampa, caída antes y después del checkpoint, asignación de golpes y victoria. La sesión abierta de Unity conserva su archivo de bloqueo.
- **PENDIENTE EN VISOR.** El APK y el juego del menú con entrada VR siguen pendientes.

### 2026-11-25 — XR de minijuegos, checkpoint y rebotes

- **Confirmado por el usuario.** MainMenu carga ambos modos y volver al menú reinicia las partidas. Las caídas y la meta de Golf_01 funcionaron. El usuario observó una reposición a la salida tras alcanzar la zona segura y bloqueos intermitentes en Game view.
- **REVISIÓN ESTÁTICA.** Ambos escenarios referencian el prefab XR de Starter Assets y seleccionan una sola fuente de tiro según el modo de MainMenu. El impulso máximo se duplicó a 9 y 13 N·s. Los materiales de banda tienen menor fricción y un ajuste de rebote para contactos suaves. El checkpoint se guarda al entrar en la zona, durante el tiro.
- **Registro del Editor.** Editor.log muestra que XRI se reactivaba en el cierre de MainMenu y emitía advertencias de detección, además de una aserción nativa de Mono con filename nulo. No se encontró una relación verificable con el momento de los congelamientos. Ahora la activación del simulador se decide al entrar en cada escena y el fundido usa el reloj real y se limpia al cancelar.
- **Compilación aislada.** Compilaron las asambleas de juego y Editor por separado con referencias de Unity 6000.6.6f1, además del código con UNITY_ANDROID. Falta probar el XR de ambos minijuegos, los rebotes, el checkpoint y el congelamiento en Play Mode.
- **PENDIENTE EN VISOR.** Pruebas de control físico, menú en visor y APK.

### 2026-11-25 — Ajuste del panel de partida

- **Observado por el usuario.** El panel quedaba apretado y los botones inferiores no respondían.
- **REVISIÓN ESTÁTICA.** El panel se limita al tamaño de Game view, usa desplazamiento para sus controles y reserva un pie para Saltar plan, Reiniciar y Volver al menú. Compilaron las asambleas de juego y Editor, y el código con UNITY_ANDROID. Las dimensiones calculadas quedaron dentro del área visible en diez combinaciones de tamaño y modo.
- **PENDIENTE EN EDITOR.** Reducir Game view en ambos modos, desplazar los controles y comprobar los botones del pie con el ratón.

### 2026-11-27 — UI espacial funcional

- **REVISIÓN ESTÁTICA.** El menú y los controles de depuración anteriores usaban IMGUI. El fundido era el Canvas del proyecto. En MainMenu, Billar y Golf no se encontraron EventSystems serializados. Starter Assets contiene Near-Far para ambos controles con UI Press ligado al gatillo y hay una fuente TMP en Resources.
- **REVISIÓN ESTÁTICA.** La UI nueva usa World Space, TMP y un XR UI Input Module compartido. MainMenu instancia el rig de Starter Assets y los minijuegos usan el rig de curso que ya seleccionaba TurnCoordinator. La pausa detiene física y reloj; el gesto de tiro se cancela cuando apunta a un panel espacial. El panel de PC permanece disponible.
- **Compilación aislada.** Assembly-CSharp, Assembly-CSharp-Editor y la configuración con UNITY_ANDROID compilaron con las referencias locales de Unity 6000.6.6f1.
- **PENDIENTE EN EDITOR.** Confirmar clics de ratón y de Near-Far, orientación y legibilidad de Canvas, conteo y pausa, separación tiro/UI, uso de los resultados y navegación completa en ambas escenas. No se ejecutó el generador de prefab y temas desde esta sesión.
- **PENDIENTE EN VISOR.** Validar raycast, claridad del texto, distancia, oclusión, confort y APK con Quest.

### 2026-11-27 — Visibilidad de la UI y postura en apuntado

- **Confirmado por el usuario.** La UI funcionó en general. Al abrirla mirando al suelo quedaba ocluida. Los controles virtuales aparecían adelantados al girar y tras R.
- **REVISIÓN ESTÁTICA.** Los paneles prueban líneas de visión al centro y esquinas al abrirse. En Billar y Golf los ojos quedan 3.5 cm por encima de la esfera en apuntado y seguimiento. Solo en Editor se acerca el punto neutro de ambos controles del simulador al entrar y al pulsar R.
- **Compilación aislada.** Compilaron las asambleas de juego y Editor y la configuración UNITY_ANDROID con las referencias de Unity 6000.6.6f1. La comprobación geométrica con una superficie plana encontró colocaciones despejadas para alturas de ojos de 0.165, 0.175, 0.695 y 8.8 m al mirar 65° hacia abajo.
- **PENDIENTE EN EDITOR.** Abrir Pausa mirando al suelo o hacia una banda, pulsar R con la cabeza inclinada, girar el visor y comprobar que se mantienen el rayo y el gesto de tiro. Comparar la altura en Apuntado y Seguir bola con Planificación.
- **PENDIENTE EN VISOR.** Validar oclusión, altura y confort con seguimiento físico.

### 2026-11-30 — Prompt 6B, presentación híbrida Playful Modern

- **Base comprobada.** El usuario reportó que funcionaba la UI tras el último ajuste. El código y Panel.prefab confirman menú, planificación, apuntado, pausa, ajustes y resultado, conectados a los presentadores existentes. La comprobación individual en Game view sigue pendiente.
- **REVISIÓN ESTÁTICA.** Se reutilizaron el prefab World Space, TMP Liberation Sans SDF y los raycasters. Se añadieron tarjetas, fondos 9-slice e iconos generados en Unity, barra de potencia, animación visual de botón y dos marcadores no interactivos que leen la puntuación de partida. Se aplicaron los temas Neutral, Billiards y Golf.
- **Compilación aislada.** Assembly-CSharp, Assembly-CSharp-Editor y el código con UNITY_ANDROID compilaron contra Unity 6000.6.6f1. Se comprobaron nueve distribuciones de botones y los contrastes nominales sRGB de texto sobre panel (11.70:1), texto secundario sobre panel (8.42:1) y texto oscuro sobre dorado (8.20:1) y menta (9.71:1).
- **PENDIENTE EN EDITOR.** Confirmar navegación, estados de botones, posición de los marcadores y legibilidad en las seis pantallas con ratón y XR Interaction Simulator. El proyecto mantiene el bloqueo de la sesión de Unity. UI_C_preview.html no se encontró en el workspace; la referencia aplicada fue UI_STYLE_C_FINAL.md.
- **PENDIENTE EN VISOR.** Validar tamaño angular, lectura, alcance de interacción, oclusión y confort en Quest.

### 2026-11-30 — Reencuadre del HUD al iniciar el gesto

- **REVISIÓN ESTÁTICA.** Se revisó Docs/UI_C_preview.html, ya disponible. El HUD conserva su presentación lateral y la colocación con comprobación de oclusión. Se vuelve a colocar al aceptar la pulsación inicial del gatillo y al leer R del simulador durante Apuntado.
- **Compilación aislada.** Compilaron las asambleas de juego y Editor y el código con UNITY_ANDROID.
- **PENDIENTE EN EDITOR.** Girar el visor simulado hasta perder de vista el HUD. Con el control derecho seleccionado, pulsar T y verificar el reencuadre sin sumar golpes. Repetir con R. Volver a girar el visor y confirmar que el HUD queda anclado hasta la siguiente acción.
- **PENDIENTE EN VISOR.** Confirmar reencuadre y alcance con el gatillo físico.

### 2026-11-30 — Preparación para importar modelos de Blender

- **REVISIÓN ESTÁTICA.** Unity 6000.6.6f1 y URP 17.6.0. Se revisaron las escenas serializadas `Billiards_01` y `Golf_01` y los scripts de reglas. Se comprobaron las referencias de troneras, objetivos/reposo, meta, checkpoint, reposición y seguimiento de cámara. Las reglas de ambos modos gestionan el `MeshRenderer` de raíz de la bola activa.
- **REVISIÓN ESTÁTICA.** Se preparó `Assets/_SphereShotVR/Art` y se documentó la checklist en el plan de arte. El inventario de modelos en `Assets` solo encontró archivos de FEEL, la plantilla VR y Samples. No se importaron modelos ni se editaron escenas o scripts.
- **PENDIENTE EN EDITOR.** Ejecutar la secuencia de regresión en Game view y repetirla con el primer FBX propio para comprobar escala, alineación, tiros, reposición, cámaras y regreso al menú.
- **PENDIENTE EN VISOR.** Comprobar legibilidad de las piezas desde la bola y rendimiento en Quest cuando haya modelos y visor.

### 2026-11-30 — FEEL 6.4 y ejemplo de disparo y clic

- **REVISIÓN ESTÁTICA.** FEEL 6.4 ya estaba en `Assets/Feel`, identificado por su readme y el código local de `MMF_Player`. Se revisaron el punto de aplicación del impulso, el enlace de los botones espaciales y la selección de cámara con `AudioListener`. Los hashes de `Billiards_01`, `Golf_01` y `MainMenu` coinciden con los registrados antes del cambio.
- **COMPILACIÓN AISLADA.** Roslyn y las referencias del Editor 6000.6.6f1 compilaron Assembly-CSharp con FEEL, sin sus fuentes ni sus ensamblados y con los símbolos de Android. También compiló Assembly-CSharp-Editor. Las cuatro ejecuciones terminaron con 0 errores y 0 advertencias. La variante Android comprueba compilación C# y todavía requiere un build del reproductor.
- **PENDIENTE EN EDITOR.** Probar un clic y un disparo en cada modo, confirmar el fundido previo al impulso, la percepción del sonido 3D, el pulso de potencia, el reinicio y la navegación. Repetir con el prefab conectado a dos `MMF_Player`. La sesión existente de Unity mantiene el bloqueo del proyecto y no se ejecutó Play Mode durante esta tarea.
- **PENDIENTE EN VISOR.** Revisar volumen, orientación del sonido, visibilidad de la ráfaga, coste de render y compatibilidad del servicio XR con Quest Touch.

### 2026-11-30 — Diagnóstico de audio y partículas del ejemplo

- **REVISIÓN ESTÁTICA.** Se revisaron el registro disponible del proyecto y los puntos de emisión. El audio del proyecto está habilitado. El registro disponible no mostró la causa de la falta de feedback en Game view. Se reforzó la inicialización al montar los paneles y se añadieron dos clips PCM mono de prueba y una ráfaga más visible.
- **COMPILACIÓN AISLADA.** El C# compiló con las referencias de Unity 6000.6.6f1, con símbolos de Editor y Android, con cero errores y advertencias. Se comprobaron la cabecera y la señal de ambos WAV.
- **PENDIENTE EN EDITOR.** Unity por lotes en un proyecto temporal se detuvo durante la inicialización de licencia. Queda pendiente oír los clips y ver la ráfaga en Game view. El menú `SphereShot VR > Feedback > Probar audio y partículas` permite hacer esa prueba y consultar volumen, listeners, clips y contadores de eventos.

### 2026-11-30 — Configuración automática de FEEL 6.4

- **REVISIÓN ESTÁTICA.** Se añadió creación automática de `MMF_Player` con los feedbacks `AudioSource`, `Particles Play` y `Scale`. La integración consume eventos del impulso, contactos válidos, bola objetivo embocada, meta confirmada y apertura del resultado. Incluye hover/pressed, clic y el pulso del marcador. Se verificaron las firmas de la API en el código importado de FEEL 6.4.
- **COMPILACIÓN AISLADA.** El C# del proyecto compiló con FEEL, sin sus fuentes ni ensamblados y con símbolos Android. Esta comprobación no ejecutó el Editor ni el enlazador del APK.
- **PENDIENTE EN EDITOR.** Verificar en Game view la salida `MMF_Player`, la sincronización de audio y partículas, las animaciones de UI y la secuencia al embocar y ganar. El usuario confirmó que el ejemplo nativo anterior funcionaba.
- **PENDIENTE EN VISOR.** Validar el APK IL2CPP, la percepción del sonido 3D, el presupuesto de partículas y los pulsos de Quest Touch.

### 2026-11-30 — Confirmación de Mini Golf y altura de apuntado

- **REVISIÓN ESTÁTICA.** El registro de Unity mostraba los clips nativos en el diagnóstico. La respuesta de compilación de Unity confirma que FEEL 6.4 compila `MMF_Player`, `MMF_Scale` y los demás tipos de feedback en `MoreMountains.Tools`. Se corrigieron la detección y la preservación de tipos para IL2CPP.
- **REVISIÓN ESTÁTICA.** El panel de resultado activa un solo sonido 2D al terminar el fundido. Las partículas de Golf conservan su posición en la meta. El título pulsa con FEEL o con una animación local si FEEL no está disponible. La flecha en primera persona baja 8 cm respecto al punto anterior y se limita como mínimo a 6 cm por debajo de la cámara.
- **COMPILACIÓN AISLADA.** Cero errores y advertencias con FEEL, sin FEEL y con los símbolos de Android. Queda pendiente la reproducción de esta corrección en Game view y en Quest.

### 2026-11-30 — Hoyo físico en Golf_01 y hover reducido

- **REVISIÓN ESTÁTICA.** `GolfCup` genera en Play Mode una abertura de 0.86 m de diámetro y una copa de 0.42 m de profundidad en la plataforma alta. Usa `Zonas/Meta` como referencia de posición. Al terminar el tiro, la victoria requiere que la bola esté completamente por debajo del borde y dentro de la copa. El hazard conserva la reposición y la penalización.
- **COMPROBACIÓN GEOMÉTRICA.** Con las medidas serializadas de `Golf_01`, se revisaron la cobertura de la plataforma, el sentido de las caras de la copa y seis posiciones para la condición de victoria, incluidas bola sobre el hoyo, al borde, al fondo y fuera de la copa. La comprobación no simula contactos de Unity.
- **COMPILACIÓN AISLADA.** Se comprobó el código con FEEL, sin FEEL y con los símbolos de Android. El hover queda limitado a +1 % y la pulsación a -1.5 % respecto a la escala del botón.
- **PENDIENTE EN EDITOR.** Probar que la bola sobre césped o rozando el borde no gana, que cae y se estabiliza en la copa, y que otras caídas aún penalizan. Repetir con ratón y XR Interaction Simulator y verificar el reinicio.

### 2026-12-04 — Billar individual de 15 objetivos

- **REVISIÓN ESTÁTICA.** Unity 6000.6.6f1, URP 17.6.0, XRI 3.6.1 y OpenXR 1.18.0. La escena serializada mantiene cámara, entrada y seis triggers. Backup de escena y referencias en `Temp/BillarSolo-20261204`. No se encontró un FBX propio de la mesa. La geometría provisional de Billar se conserva y se agrupa en Play Mode.
- **PRUEBAS DE REGLAS.** Se ejecutaron los 11 casos NUnit de `BilliardsSoloMatchTests` fuera de Unity mediante .NET. Todos pasaron. Incluyen el último color con negra en ambos órdenes, las opciones de saque, la negra fuera y la conservación del progreso tras scratch.
- **COMPILACIÓN AISLADA.** Compilaron el C# del runtime, el ensamblado Editor y la variante con símbolos Android usando las referencias de Unity.
- **PENDIENTE EN EDITOR.** Ejecutar el smoke test de rack y la matriz PC y XR Interaction Simulator. No se ejecutó Play Mode en esta sesión.
- **PENDIENTE EN VISOR.** APK Quest, interacción de los botones, lectura del rack, sonido espacial y confort.

### 2026-12-04 — Estabilidad inicial y escala real de Billar

- **REVISIÓN ESTÁTICA.** Las caras interiores de las bandas de la escena guardada medían 4,00 × 6,20 m, con bolas de 260 mm. La calibración se aplica a `PhysicsRoot` al cargar y da 1,27 × 2,54 m entre bandas, con bolas de 57,15 mm. `VisualRoot` queda disponible para un FBX a escala real.
- **COMPROBACIÓN GEOMÉTRICA.** Con los colliders serializados se calcularon las escalas X/Z y la distancia mínima entre centros del rack de 58,65 mm. La blanca permanece detrás de la cabecera. Los objetivos se mantienen cinemáticos durante la planificación y se liberan con el impulso del saque.
- **COMPILACIÓN AISLADA.** Pasaron el runtime, el ensamblado de Editor y la variante con símbolos Android, sin errores ni advertencias.
- **PENDIENTE EN EDITOR.** Ejecutar `ExistingSceneLoadsAPlayableRack` y probar el primer saque y el reinicio. Verificar la alineación de las bocas cuando esté disponible el FBX. Las troneras provisionales conservan su forma.

### 2026-12-04 — Circuito de juguetes en Golf_Advanced

- **REVISIÓN ESTÁTICA.** `Golf_01.unity` conserva su hash SHA-256 `F9869A266A42E341FE1B160269A3AA5D42484035F87E5BDFB53F20F56F2FCD27`. El generador de Editor prepara una copia y conserva las referencias de la bola y cámaras. El D serializado es 0,28 m.
- **COMPROBACIÓN GEOMÉTRICA.** Se verificó con una cuadrícula analítica de 0,25 D y margen de bola la conectividad de la ruta segura pasando por los tres CP y el acceso a los dos atajos. Se verificaron tres puntos sin suelo en S03, S04 y S05. Los rodeos miden aproximadamente 1,97 y 1,70 veces sus atajos. La comprobación no integra rodadura ni contactos de Unity.
- **COMPILACIÓN AISLADA.** Compilaron el runtime, los símbolos de Android y la asamblea de Editor, incluidos el generador y la prueba de Play Mode.
- **PENDIENTE EN EDITOR.** Generar el asset `Golf_Advanced.unity` y los módulos con el menú de Unity. Ejecutar el smoke test y la matriz de tiros PC y XR. La sesión del proyecto estaba abierta. No se ejecutó Play Mode ni se midió la dificultad.
- **PENDIENTE EN VISOR.** APK, confort de cámara, legibilidad y rendimiento de Quest.

### 2026-12-04 — Atajo diagonal y confirmación del hoyo en Golf_Advanced

- **REVISIÓN ESTÁTICA.** Se giró el primer puente aproximadamente 16,46° en planta y se sincronizaron el collider, la malla visual y el tramo de selección de cámara. Se conservaron las medidas personalizadas de la variante y el GUID de la escena.
- **REGLA.** Una bola en reposo dentro de la copa concluye la partida. El contador de CP conserva los puntos de reposición secuenciales conseguidos y ya no bloquea el resultado.
- **PRUEBA PREPARADA.** Se amplió el smoke test para comprobar la entrada diagonal, el vacío frente al eje anterior y la condición de victoria desde el interior de la copa con CP 0/3. La compilación aislada de runtime, Editor y Android pasó sin errores ni advertencias. Unity Play Mode sigue pendiente.

### 2026-12-04 — Escena de autoría para Billar

- **REVISIÓN ESTÁTICA.** `Billiards_Editable` contiene 16 Rigidbody guardados, 15 objetivos cinemáticos, referencias válidas y 15 materiales numerados. Se compararon los 28 bloques de colliders de caja e instancias de prefab de la escena fuente y coinciden con la copia. `Billiards_01` conserva el SHA-256 del archivo que el usuario tenía editado.
- **COMPILACIÓN AISLADA.** Pasaron runtime, Editor y símbolos Android sin advertencias. El modo de autoría lee los transforms y el orden del rack guardado sin invocar el generador ni el calibrador.
- **PENDIENTE EN EDITOR.** Abrir la variante, comprobar el modelo y las bolas numeradas y probar saque y reposición después de editar un transform en la nueva escena.

### 2026-12-04 — Texturas de las bolas editables

- **REVISIÓN ESTÁTICA.** El registro de Unity avisaba de metadatos de importación de textura en versión 1, por debajo del mínimo 10. Se corrigieron los 15 importadores a versión 13 en sRGB y se conservaron los GUID. Se verificaron los colores de los PNG y los enlaces de los 15 MeshRenderer a sus materiales y texturas. La escena y sus transforms conservan su hash.
- **PENDIENTE EN EDITOR.** Confirmar los colores y los números en Scene view tras la reimportación.

### 2026-12-08 — Preparación de iluminación Baked en Billar y Mini Golf

- **REVISIÓN ESTÁTICA.** Unity `6000.6.6f1`. Se revisaron `Billiards_Editable`, `Golf_Advanced` y las variantes `Billiards_01` y `Golf_01`. Se comprobaron 16 Rigidbody en la escena editable de Billar y uno en Golf avanzado. Se identificaron las instancias de modelos Blender y se siguieron las referencias de los assets de iluminación existentes.
- **REVISIÓN ESTÁTICA.** Se decodificaron las cuatro cintas guardadas de Golf avanzado. Sus índices, posiciones y normales son válidos y las cuatro tienen UV0 y UV2 ausentes. En cada una se verificó la referencia del MeshCollider y el MeshFilter y que la proyección UV0 de la reparación tenga área en todos los triángulos.
- **COMPILACIÓN AISLADA.** Pasaron las compilaciones de runtime, Editor y runtime con símbolos de Android contra las referencias del proyecto. Se corrigió el uso inicial de un `SceneHandle` como entero, que Unity 6.6 rechaza.
- **PENDIENTE EN EDITOR.** Cero objetos de las escenas fueron modificados desde Codex. Verificar el informe de **Analizar sin aplicar**, los contadores de **Aplicar cambios revisados**, Undo, la generación nativa de UV2 y la asignación final de lightmaps. Después comprobar saque, colisiones, caída y hoyo en Play Mode. Procedimiento en [ILUMINACION_BAKED.md](ILUMINACION_BAKED.md).
- **PENDIENTE EN VISOR.** Revisar iluminación de las bolas dinámicas, legibilidad y rendimiento de los lightmaps en Quest standalone.

### 2026-12-09 — Escena principal de Billar

- **REVISIÓN ESTÁTICA.** El botón Billar de MainMenu apunta a Billiards_Editable. Se verificaron las rutas y los GUID de MainMenu, Billiards_Editable y Golf_Advanced en el perfil Meta Quest, en ese orden.
- **COMPILACIÓN AISLADA.** Pasaron runtime, Editor y runtime con símbolos de Android. La prueba existente del rack sigue apuntando al prototipo Billiards_01.
- **PENDIENTE EN EDITOR Y QUEST.** Abrir Billar desde MainMenu, comprobar la mesa del modelo nuevo, regresar al menú y volver a entrar. El APK utiliza la lista propia del perfil Meta Quest.

### 2026-12-09 — Primera APK de desarrollo para Meta Quest

- **RESPALDO LOCAL.** El árbol tenía cambios sin commit en escenas, scripts, prefabs y datos horneados. Se copiaron Assets, Packages, ProjectSettings y Docs antes de editar al respaldo ignorado por Git `Builds/Quest_Test/Respaldo_20261209_154517`. Las tres escenas, LightingData de Golf, la configuración global Player/Quality y los archivos de paquetes coincidieron con el respaldo por hash después de los cambios.
- **REVISIÓN ESTÁTICA.** Unity 6000.6.6f1, URP 17.6.0, OpenXR 1.18.0, XRI 3.6.1 e Input System 1.20.0. Encontrados Android Build Support, SDK API 34/36, Build Tools 36.0.0, NDK r27c y OpenJDK 17.0.18. El perfil Meta Quest reúne MainMenu, Billiards_Editable y Golf_Advanced con sus GUID. Está configurado para APK Development, IL2CPP, ARM64, Vulkan, min 29, objetivo 34 y paquete `com.sphereshotvr.questtest`.
- **REVISIÓN ESTÁTICA.** El nivel Low usa Performance URP Config con Android Preset y Adaptive Probe Volumes. En Android se deshabilitaron las funciones Google Android XR Support y Android XR Display Utilities para que su hook de manifiesto no intervenga en Quest. Se conservaron OpenXR Meta Quest Support y Touch, Touch Plus y Touch Pro. El simulador se inyecta solo en Editor. Para ajustar después de la prueba, los paneles exponen sus dos distancias y Vistas expone la sensibilidad de potencia XR con sus valores previos por defecto.
- **COMPILACIÓN AISLADA.** Compilaron runtime, Editor y runtime con símbolos Android y Development Build usando las referencias de Unity registradas por Bee. Esta comprobación no ejecuta IL2CPP ni Gradle.
- **INTENTO DE BUILD.** Se ejecutó Unity batch en una copia aislada con el perfil Meta Quest. Unity informó que la conexión del cliente de licencias fue rechazada y agotó repetidamente el tiempo de espera. Se cerró ese proceso después de los reintentos. El intento no llegó a generar la APK. Registro local `Builds/Quest_Test/Unity_Quest_Test_01_batch.log`. El ADB del SDK también devolvió un permiso denegado al iniciar en la sesión automatizada.
- **PENDIENTE EN EDITOR Y QUEST.** Generar la APK en el Editor interactivo, instalarla, confirmar controles y menús, comprobar iluminación y medir rendimiento. Pasos en [QUEST_FIRST_TEST_CHECKLIST.md](QUEST_FIRST_TEST_CHECKLIST.md) y plantilla en [QUEST_TEST_RESULTS.md](QUEST_TEST_RESULTS.md).

### 2026-12-09 — Navegación y orientación del menú en Quest 3

- **REPORTADO EN VISOR.** El usuario compiló e instaló la APK y pudo abrir el menú. Al pulsar Billar o Mini Golf aparecía el aviso de escena no disponible. El menú heredaba la inclinación inicial de la cabeza.
- **REVISIÓN DEL APK.** Se verificó dentro del contenedor de datos de la APK instalada que la lista incluye MainMenu, Billiards_Editable y Golf_Advanced. El fallo estaba en la comprobación del Player con la ruta sin extensión. La navegación ahora encuentra la ruta real dentro de la lista empaquetada y carga por índice.
- **COMPILACIÓN AISLADA.** Pasaron runtime, Editor y Player Android con las referencias correspondientes generadas por Unity. El menú XR guarda una pose fija de la escena y aplica la misma pose al abrir Ajustes y volver al menú.
- **PENDIENTE EN QUEST.** Compilar otra APK, entrar en cada juego, volver al menú y probar un arranque con la cabeza inclinada.

### 2026-12-09 — Gatillo de disparo y anclaje a la bola en Quest 3

- **REPORTADO EN VISOR.** El usuario confirmó que el menú abre ambos modos y queda vertical. El gatillo derecho selecciona botones y el mando izquierdo abre Pausa. Reportó que el gesto de disparo no respondía y que podía salir físicamente de la vista de bola.
- **REVISIÓN ESTÁTICA.** El gesto ahora comparte el lector de UI Press del interactor derecho cuando está presente, usa el seguimiento de OpenXR como respaldo y reserva el gatillo para los botones interactivos cuando el gesto empieza sobre ellos. Si el gesto comienza fuera de los botones, la decoración del panel no lo interrumpe. La traslación de compensación del XR Origin se excluye del cálculo de potencia.
- **REVISIÓN ESTÁTICA.** Durante Apuntado y Seguir bola se compensa la posición del visor moviendo el XR Origin, con orientación de la cabeza rastreada. Planificación y Espectador fijo conservan sus anclas y el movimiento natural del visor. Se preservan los fundidos y el flujo de tiro existente.
- **COMPILACIÓN AISLADA.** Pasaron runtime, Editor y Player Android de desarrollo con las referencias del proyecto. Los builds de desarrollo registran el estado del gatillo, seguimiento, bloqueo de UI y recorrido al soltar con la etiqueta SphereShot XR.
- **PENDIENTE EN QUEST.** Probar una APK nueva en ambos juegos. Verificar uno o más tiros válidos, clic en Pausa sin disparo, desplazamiento de cabeza en Apuntado y Seguir bola y seguimiento libre en las vistas de observación.

### 2026-12-09 — Flecha de apuntado en la APK

- **REPORTADO EN VISOR.** El usuario informó que la última corrección parecía funcionar. Continuó la prueba con dificultad para apuntar por falta de la flecha.
- **REVISIÓN ESTÁTICA.** La flecha anterior usaba OnGUI dentro de UNITY_EDITOR. La nueva guía XR usa un LineRenderer y un shader URP con soporte estereoscópico en Resources. Se muestra en Apuntado a 6 cm por debajo de la vista, usa la dirección de tiro y cambia su longitud con la potencia. El depurador con ratón conserva su flecha.
- **COMPILACIÓN AISLADA.** Pasaron runtime, Editor y Player Android de C#. Queda pendiente confirmar en Quest la compilación del shader, su visibilidad con ambos ojos, su altura y que se oculte al disparar, pausar o cambiar de vista.

## Cómo añadir una nueva prueba

```text
### AAAA-MM-DD — Nombre de prueba
- Escena:
- Modo: Editor Play / XRI Simulator / Desktop Debug / Quest físico
- Versión Unity / paquetes relevantes:
- Procedimiento:
- Resultado: APROBADO / FALLIDO / PENDIENTE
- Evidencia: salida de Console, captura, vídeo o confirmación del usuario
- Errores conocidos / siguiente acción:
```
