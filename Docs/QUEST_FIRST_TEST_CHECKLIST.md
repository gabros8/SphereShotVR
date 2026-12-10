# SphereShot VR en Meta Quest — primera compilación y prueba

## Antes de recibir el visor

- [ ] Genera la APK en **Unity 6000.6.6f1** y comprueba que el archivo existe. Ruta prevista desde la raíz del proyecto: **Builds/Quest_Test/SphereShotVR_Quest_Test_01.apk**.
- [ ] Guarda la salida del primer build junto a la APK. Conserva también el respaldo previo en **Builds/Quest_Test/Respaldo_20261209_154517**. Incluye los cambios locales de escenas, prefabs y lightmaps. Si haces un commit, revisa primero qué archivos quieres incluir.
- [ ] Confirma el modelo del visor, los dos mandos, una cuenta con Developer Mode habilitado y un cable USB-C de datos. Si el visor es prestado, acuerda la activación con su propietario.
- [ ] Ten a mano [QUEST_TEST_RESULTS.md](QUEST_TEST_RESULTS.md). Marca como pendiente lo que no alcances a ejecutar.

## Generar la APK en Unity

1. Abre el proyecto en Unity Hub con la versión ya instalada. En **Edit > Preferences > External Tools**, comprueba **Android SDK Tools Installed with Unity**, **Android NDK Installed with Unity** y **JDK Installed with Unity**. Se encontraron SDK con API 34 y 36, Build Tools 36.0.0, NDK r27c y OpenJDK 17.0.18. Si al abrir otra instalación faltan, usa **Unity Hub > Installs > 6000.6.6f1 > Manage > Add modules**. [Requisitos Android de Unity 6.6](https://docs.unity.com/en-us/engine/6000.6/manual/get-started/install-and-upgrade/getting-started-installing-unity/system-requirements)
2. En **File > Build Profiles**, selecciona **Meta Quest** y pulsa **Switch Profile** si aún no está activo. Revisa **Scene List**: `MainMenu`, `Billiards_Editable`, `Golf_Advanced`, en ese orden. En el perfil están habilitados **Development Build** y salida **APK**. Deja **Build App Bundle (Google Play)**, **Script Debugging**, **Wait For Managed Debugger** y **Deep Profiling** apagados para la prueba base. [Build Profiles en Unity 6.6](https://docs.unity.com/en-us/engine/6000.6/manual/building-and-publishing/build-settings/build-profiles-reference)
3. En **Edit > Project Settings > XR Plug-in Management > Android**, comprueba que **OpenXR** sea el único loader. En **OpenXR > Android** confirma **Meta Quest Support** y los perfiles **Oculus Touch Controller Profile**, **Meta Quest Touch Plus Controller Profile** y **Meta Quest Touch Pro Controller Profile**. La función **Android XR Support** de Google queda desactivada para Android. En **XR Plug-in Management > Project Validation > Android**, revisa los errores del perfil activo antes de compilar. Evalúa cada corrección por separado, porque **Fix All** puede habilitar funciones de otras plataformas.
4. En el perfil, comprueba **Player Settings > Other Settings**. Los valores previstos son **IL2CPP**, **ARM64**, **Vulkan**, API mínima **29**, API objetivo **34** y **com.sphereshotvr.questtest** como identificador. El producto conserva el nombre **SphereShot VR**. El perfil usa el nivel **Low**, asociado a **Performance URP Config** y **Android Preset**.
5. Pulsa **Build**. Guarda como **Builds/Quest_Test/SphereShotVR_Quest_Test_01.apk**. Cuando termine, comprueba que la Console muestre **Build succeeded** y que exista el APK. Si falla, copia el primer error y su contexto. En **Console > menú ⋮ > Open Editor Log** localiza el registro, que en esta instalación también está en **Logs/Editor.log**. Guarda una copia en **Builds/Quest_Test**. No es necesario esperar a tener el visor para este paso.

El intento automático quedó registrado en **Builds/Quest_Test/Unity_Quest_Test_01_batch.log**. Unity arrancó en una copia aislada y agotó la espera al inicializar la licencia de esa sesión. La compilación interactiva aún debe ejecutarse.

## Instalar y abrir

1. Con la cuenta verificada en un equipo de desarrolladores de Meta, abre el icono del visor en la app **Meta Horizon** del teléfono. Elige el visor emparejado y entra en **Headset Settings > Developer Mode** para activarlo. [Configuración oficial del modo de desarrollador](https://developers.meta.com/vr/documentation/native/android/mobile-device-setup/)
2. Conecta el cable USB-C de datos. Ponte el visor y acepta **Allow USB debugging**. Usa **Always allow** solo si corresponde al equipo y al permiso del dueño del visor. En Windows, verifica que **Device Manager** muestre la interfaz ADB. Si no aparece, comprueba cable y puerto y, si hace falta, instala el `.inf` del controlador oficial de Meta desde la guía anterior.
3. Abre **PowerShell** en la raíz del proyecto. El estado esperado de ADB es **device**. Si aparece **unauthorized**, acepta el aviso dentro del visor. Si la lista sale vacía, revisa el modo de desarrollador, el cable y el controlador. [ADB de Meta](https://developers.meta.com/vr/documentation/native/android/ts-adb/)

~~~powershell
$adb = 'C:\Program Files\Unity\Hub\Editor\6000.6.6f1\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe'
& $adb devices -l
$apk = Join-Path (Get-Location) 'Builds\Quest_Test\SphereShotVR_Quest_Test_01.apk'
& $adb install -r $apk
~~~

Alternativas de instalación:

- **Unity**. En **File > Build Profiles > Meta Quest**, selecciona el visor en **Run Device** y pulsa **Build And Run**.
- **Meta VR Developer Hub**, antes llamado Meta Quest Developer Hub. Abre **Device Manager > Apps**, arrastra la APK al visor conectado o pulsa **Add Build**. [Despliegue local con Developer Hub](https://developers.meta.com/vr/documentation/unity/ts-mqdh-deploy-build/)

Dentro del visor abre **Library > Unknown Sources** y elige **SphereShot VR**. Para probar el funcionamiento autónomo, abre la app desde esa biblioteca con Meta Quest Link cerrado.

## Pruebas con el visor — empieza por los bloqueos

### P0 — Arranque, seguimiento y controles

- [ ] **Q01.** Abre SphereShot VR desde el visor. Debe aparecer el menú en estéreo. Observa si hay cierre, negro, pantalla plana persistente, imagen doble o audio duplicado. Cierra con **Salir**, vuelve a abrir y confirma un segundo arranque.
- [ ] **Q02.** Gira, inclina y desplaza ligeramente la cabeza. Mueve cada mando y verifica que su pose corresponda al mando físico. Prueba sentado y de pie, dentro del área de juego. Anota cualquier ajuste de recenter del sistema que hayas usado.
- [ ] **Q03.** Prueba los rayos y el gatillo con el menú, Ajustes y los dos modos. En los mandos Touch, **X** izquierdo abre Pausa y **A** derecho omite la planificación. Cada pulsación debe activar una sola acción. Verifica que los controles de depuración de PC y el simulador estén ausentes. Prueba **Pausa > Continuar**, **Reiniciar**, **Ajustes** y **Menú** en ambos modos.
- [ ] **Q04.** En cada modo, espera o salta los 10 s de planificación. Durante apuntado, mantén el gatillo derecho, gira el mando alrededor del eje vertical para cambiar el ángulo, llévalo hacia atrás para cambiar la potencia y suéltalo para un único disparo. Pulsa un botón de UI y comprueba que no haya tiro accidental. Prueba también pérdida y recuperación de foco mediante el menú del sistema.

### P1 — Juego, comodidad y legibilidad

- [ ] **Q05.** Comprueba altura, orientación y escala percibida de la mesa, bolas, rampa y circuito. En Billar comprueba en especial si ves el paño desde apuntado. Anota postura y si la vista parece quedar dentro de la mesa o la bola.
- [ ] **Q06.** Haz un tiro en **Espectador fijo**. La vista debe quedar visible antes del impulso, sin giro brusco de cabeza. Prueba **Seguir bola** durante un tiro corto. Comprueba que el HUD de apuntado desaparezca al disparar y que las vistas no hereden la rotación de la bola.
- [ ] **Q07.** Mira hacia abajo y abre Pausa y Ajustes. Prueba también mirando lateralmente. Comprueba legibilidad, alcance del rayo, estabilidad del panel y visibilidad de terreno y HUD. Registra distancia incómoda, oclusión y mareo por separado.
- [ ] **Q08.** En Billar, verifica el saque con 16 bolas, rebotes, tronera, contador de colores y scratch con reposición. Prueba victoria al limpiar los 14 colores antes de la 8, derrota con la 8 prematura fuera del saque y elección de recolocar/rearmar si entra la 8 en un saque legal. Si el tiempo es corto, registra casos pendientes.
- [ ] **Q09.** En Mini Golf, verifica rampa, colisión y avance del contador de checkpoints. Cae después de un CP y comprueba la reposición, la penalización de un golpe adicional y el regreso a planificación. Reinicia, emboca en el hoyo y comprueba el resultado. Distingue un disparo por el recorrido seguro y uno por los atajos, si hay tiempo.
- [ ] **Q10.** Escucha clic, disparo, impacto, tronera y victoria. Comprueba partículas discretas, ausencia de sacudidas, cambios de FOV y flashes fuertes. Prueba volumen y confirma si hay vibración al disparar. Registra la vibración como pendiente si no se puede distinguir.
- [ ] **Q11.** Regresa a **MainMenu**, entra de nuevo a Billar y a Mini Golf y comprueba que se inicia una partida nueva. Vuelve al menú una vez desde Pausa y otra desde Resultados.

### P1 — Rendimiento y diagnóstico

- [ ] **Q12.** Mide una sesión sin Profiler conectado con **OVR Metrics Tool** o **Meta VR Developer Hub > Performance Analyzer and Metrics**. Registra refresco real, FPS de aplicación, tiempo CPU/GPU, frames perdidos y temperatura si la herramienta la muestra. Toma lecturas en menú, saque de Billar, planificación de Golf, fundido y llegada al hoyo. Repite al final tras varios minutos. Compara el tiempo de frame con el presupuesto del refresco observado. A 72 Hz son aproximadamente 13,9 ms, a 90 Hz son 11,1 ms. [OVR Metrics Tool](https://developers.meta.com/vr/documentation/unreal/ts-ovrmetricstool/)
- [ ] **Q13.** Comprueba las superficies horneadas y las bolas dinámicas en Golf, con atención a tramos negros o manchas. Billar tiene una direccional Realtime y, en el estado auditado, carece de un LightingDataAsset propio. Registra diferencias de sombras o parpadeos sin atribuirlos de antemano a los lightmaps.
- [ ] Si el rendimiento cae, captura una segunda sesión opcional en **Window > Analysis > Profiler**. Selecciona el Android Player de desarrollo si aparece. Anota cuándo conectaste el Profiler para distinguir la medición base.

### Guardar logs antes de devolver el visor

Ejecuta el primer comando antes de arrancar el juego y detén la captura con **Ctrl+C** después de reproducir el caso. Usa el segundo si se cerró la app. Mantén los registros en **Builds/Quest_Test**. Comparte solo los extractos necesarios y omite seriales o datos personales.

~~~powershell
& $adb logcat -v threadtime 'Unity:V' 'AndroidRuntime:E' 'OpenXR:V' '*:S' |
    Tee-Object -FilePath 'Builds\Quest_Test\Quest_Logcat.txt'
& $adb logcat -d -b crash -v threadtime |
    Out-File -Encoding utf8 'Builds\Quest_Test\Quest_Crash.txt'
~~~

Si falta el arranque de OpenXR, captura una sesión corta sin filtros con `adb logcat -v threadtime`. Anota hora local, escena, fase, modo de cámara, postura, mando usado y número de reproducciones. Una grabación corta de pantalla ayuda a localizar defectos de UI o cámara.

## Ajustes después de la prueba

| Qué ajustar | Ubicación en Unity |
| --- | --- |
| Altura al apuntar y seguir | En la escena del modo, **Vistas > XR View Coordinator > Eye Clearance**. Es un ajuste en metros por encima de la parte superior de la bola. Los valores actuales son **−0,06 m** en Billar y **0,035 m** en Golf. |
| Orientación y encuadre | **PlanningAnchor**, **BallAimAnchor** y **SpectatorAnchor**. Para Golf avanzado revisa los anclajes del tramo. Ajusta el ancla o rig indicado por la escena, dejando la **Main Camera** rastreada. |
| Distancia de paneles | **Assets/_SphereShotVR/Resources/SphereShotUI/Panel.prefab > Spatial Panel**. **Preferred Distance** vale 1,5 m y **Fallback Distance** vale 1,2 m. El panel conserva la búsqueda de posición despejada. |
| Sensibilidad de potencia XR | **Vistas > XR View Coordinator > XR Pullback Sensitivity**. El valor **1** mantiene la respuesta actual. Súbelo para llegar a la misma potencia con menos recorrido del mando. Ajusta en Edit Mode antes de entrar. |
| Potencia física | En la bola jugable, **Ball Shooter > Max Impulse**. Cambia la fuerza máxima tanto del tiro de PC como del tiro XR. |
| Escala de mesa y pista | Billar usa **Mesa > VisualRoot** y **PhysicsRoot**. Golf separa **ArtGeometry** y **GameplayGeometry**. Compara visuales y colliders a escala real antes de editar piezas. |

Requieren volver a probar en visor el arranque de la APK, seguimiento, ergonomía del gesto, rayos, altura/escala percibida, legibilidad y comodidad de paneles y cámaras, vibración, audio espacial, cambios de OpenXR/URP/render, lightmaps del dispositivo y rendimiento sostenido. Colisiones, reglas, navegación y activación del HUD pueden volver a probarse primero en PC.

## Volver al escritorio

Sal de Play Mode. Para retomar el entorno de PC, selecciona **Windows/Standalone** en **File > Build Profiles** y pulsa **Switch Platform** si lo necesitas. En **XR Plug-in Management > Standalone**, deja **Initialize XR on Startup** apagado como estaba. Conserva la configuración OpenXR de Android. Abre **MainMenu** y elige **Entrada: ratón** para Desktop Debug o **Entrada: XR simulado** para XRI. La opción **Instantiate in Editor Only** del simulador sigue activa. Sigue las teclas y pruebas de [DESKTOP_TESTING.md](DESKTOP_TESTING.md).
