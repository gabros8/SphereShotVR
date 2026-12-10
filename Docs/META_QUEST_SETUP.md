# SphereShot VR — Configuración de Unity 6.6 para Meta Quest

**Versión 1.1 — 19 de noviembre de 2026.** Documento de configuración para usuario y Codex CLI. **La instalación real en Quest NO bloquea el trabajo actual:** primero seguir `Docs/DESKTOP_TESTING.md` y probar en Unity Editor sin casco. La compilación APK y ergonomía se validan cuando llegue el visor. **Plataforma de entrega: Meta Quest standalone (APK Android), NO PCVR**. Modelo Quest exacto por confirmar: no introducir características exclusivas de Quest 3/3S ni presuponer frecuencia de refresco. **No declara nada ya instalado o probado**: todos los pasos requieren validación local.

**Primera prueba en visor, diciembre de 2026.** Sigue [QUEST_FIRST_TEST_CHECKLIST.md](QUEST_FIRST_TEST_CHECKLIST.md) para compilar e instalar con el perfil actual. El APK de desarrollo usa API objetivo 34 y el identificador `com.sphereshotvr.questtest`. Los valores que aparecen más abajo describen la referencia de arranque del proyecto.

## A. Stack técnico y control de versiones

- Editor: **Unity 6.6**; leer la versión exacta (`6000.6.x`) de `ProjectSettings/ProjectVersion.txt`.
- Render pipeline: **URP**. Usar proyecto existente si ya existe. Si se crea uno desde cero, **VR Template** (URP/OpenXR/XRI preconfigurados) o **Universal 3D** añadiendo XR manualmente.
- Perfil de build: **Meta Quest** en `File > Build Profiles`. Ejecutable nativo en visor sin streaming PC.
- Paquetes imprescindibles (versiones estables publicadas para 6000.6, a fecha de redacción; **NO imponerlas si el manifest ya contiene versiones compatibles y funcionales**):

| Paquete Unity | Package ID | Referencia Unity 6.6 |
|---|---|---|
| XR Plug-in Management | `com.unity.xr.management` | **4.7.0** |
| OpenXR Plugin | `com.unity.xr.openxr` | **1.18.0** |
| XR Interaction Toolkit | `com.unity.xr.interaction.toolkit` | **3.6.1** |
| Input System | `com.unity.inputsystem` | **1.20.1** |
| Unity OpenXR: Meta (opcional) | `com.unity.xr.meta-openxr` | **2.6.1**, solo si se justifica |

No instalar Oculus XR Plugin (deprecated), Oculus Integration, `OVRInput`, `OVRCameraRig` ni `Meta XR All-in-One SDK` durante el MVP; Meta publica una vía basada en el All-in-One, pero **nuestro proyecto de VR con controladores 6DoF utiliza la alternativa ligera Unity OpenXR + XRI**. Si Build Profile agrega automáticamente Unity OpenXR: Meta, inspeccionarlo antes de quitarlo: no borrar dependencias ya configuradas sin permiso.

## B. Pasos manuales de Unity Hub y Editor

1. **Unity Hub > Installs > Unity 6.6 > Manage > Add modules:** instalar `Android Build Support`, `Android SDK & NDK Tools`, `OpenJDK` (mantener los provistos por Unity Hub). Confirmar que la ruta de SDK/NDK/JDK en Unity Preferences > External Tools sea válida.
2. **Proyecto:** si es nuevo, escoger `VR` (más directo) o `Universal 3D` (más limpio); si es existente, conservar carpetas, assets, escenas y render pipeline. No mezclar URP/HDRP ni cambiar a Built-in sin consentimiento.
3. **Build Profiles:** `File > Build Profiles > Add Build Profile > Meta Quest`, seleccionar/aplicar `Switch Platform` cuando corresponda. Unity 6.1+ puede instalar OpenXR automáticamente.
4. **Package Manager:** `Window > Package Management > Package Manager > Unity Registry`. Instalar/confirmar XR Plug-in Management, OpenXR Plugin, XR Interaction Toolkit y Input System. Importar `XR Interaction Toolkit > Samples > Starter Assets` y `XR Interaction Simulator` (sample XRI 3.6) para las pruebas actuales de escritorio. Si se solicita, establecer `Active Input Handling = Input System Package (New)` y reiniciar. No crear duplicados al importar.
5. **XR Plug-in Management:** `Edit > Project Settings > XR Plug-in Management > Meta Quest/Android`, habilitar `OpenXR`. En `OpenXR`, activar **Meta Quest Support** y el `Oculus Touch Controller Profile` según la interfaz/paquetes presentes. Ejecutar la pestaña `Project Validation` y corregir solo errores aplicables. Si hay una opción distinta llamada `Meta XR feature group`, no habilitar SDK Meta por inercia: comprobar qué paquete la requiere.
6. **Player/Build Profile:** comprobar que Meta Quest utiliza **Vulkan, IL2CPP, ARM64, Stereo Rendering Path = Instancing**, valores iniciales de perfil **minimum Android API 29 y target Android API 32**, salvo requisitos más recientes de dispositivo/tienda; confirmar package name propio, p.ej. `com.student.sphereshotvr` (editable, no usar el identificador real de otra app). Para test utilizar Development Build temporalmente, deshabilitarlo en entrega. Evitar editar a mano el AndroidManifest.xml sin necesidad.
7. **Escena `XR_SmokeTest`:** un único **XR Origin** de XRI con `Camera Offset`, `Main Camera (HMD)` y controladores `Left/Right`. Conectar acciones de Starter Assets mediante el mecanismo de Input Actions de XRI (Input Action Manager/reader, según XRI 3.6). En `Assets/_SphereShotVR/Input` mantener acciones de juego (`StartShot`, `CancelShot`, `SkipPlanning`, `Pause`, `SnapTurn`) separadas o añadidas consistentemente al asset de control; no borrar las acciones de tracking. Si el sample trae locomoción continua, teleport, climb, turn automático: desactivarlos para el MVP de SphereShot; permitir snap-turn únicamente si se implementa de forma explícita como confort y sin conflicto con apuntado.
8. **Validación en editor:** abrir `XR_SmokeTest`, confirmar una sola cámara/AudioListener, tracking HMD y controladores, `XR Interaction Manager` si se usan ray interactors/UI, y ausencia de warnings en Console. Nunca forzar `MainCamera.transform.rotation` ni `position` manualmente para contradecir tracking.
9. **Validación en Quest:** habilitar Developer Mode/USB Debugging, conectar por cable de datos y seleccionar el visor en Build Profiles > Run Device. Ejecutar Build And Run en target Quest, **sin Unity Editor/Meta Link para jugar**. En el visor comprobar pantalla estereoscópica, HMD 6DoF, controles left/right 6DoF, botón trigger, estado UI y rendimiento preliminar.

**Nota sobre configuración de OpenXR:** Oculus Touch Controller Profile es el nombre del *interaction profile*, no significa que debamos instalar el obsoleto `Oculus XR Plugin`.

## C. Cuenta y visor: preparar pruebas

1. Crear/verificar una cuenta en **Meta for Developers**. Activar **Developer Mode** en el visor con la aplicación Meta Horizon/Meta Quest Developer Hub (MQDH), según la versión actual de sus herramientas.
2. Conectar por USB-C que permita transferencia de datos; aceptar el permiso de **USB debugging** desde dentro del visor (`Always allow from this computer` si corresponde).
3. Instalar **Meta Quest Developer Hub** (recomendado, no imprescindible para ejecutar un APK). Verificar que el dispositivo aparece en Device Manager. Windows: si el visor no es detectado, revisar el controlador USB oficial y cable.
4. Ejecutar `adb devices` con ADB de Unity Android SDK o instalado en PATH. Esperado: un dispositivo con estado `device`. Estado `unauthorized` implica aceptar el aviso en el visor; lista vacía requiere depurar conexión/driver/modo desarrollador.
5. En Unity: Build And Run en el dispositivo. Alternativa: `adb install -r ruta/al/SphereShotVR.apk`. Buscar/abrir el APK entre apps instaladas o fuentes desconocidas según el firmware.
6. Documentar la versión exacta y modelo del visor, fecha de prueba, controles detectados, error de compilación (si existe) y resultados. Nunca guardar seriales, tokens o identificadores personales en repositorio.

## D. Contrato de interacción para SphereShot VR

- **Input System (action-based)** es el medio de entrada: las acciones se disparan por trigger/botones, y los `Transform` rastreados de cada controlador aportan **posición/orientación física 6DoF** para interpretar gesto.
- Al pulsar trigger tomar pose inicial y orientación de referencia, congelar yaw; calcular desplazamiento lateral y pullback durante `Aiming`; al soltar, enviar comando de tiro si supera umbral. Colisiones/impulso siguen `FixedUpdate` de física, no el frame XR.
- **No transformar la cámara rastreada** para seguir la bola. Mover/teletransportar/seguir desde el origen del rig mediante `XRViewCoordinator` calculando compensación del offset HMD (incluida altura física), conservando tracking libre de cabeza. No hay roll/pitch artificial del rig por la pelota.
- Entre fases Planning/Aiming/Spectator: efectuar fundido a negro y solo entonces reposicionar XR Origin. Con `StaticSpectator`, cambiar antes de aplicar impulso. `BallFollow` traslada el rig sin copiar rotación de esfera ni hacer giros bruscos.
- Evitar locomoción artificial libre, giros continuos y activación de interacciones XRI que compitan con el trigger de tiro; cancelar input ante pérdida de tracking o foco. Un XR Origin y una cámara XR en cada escena activa.
- UI: canvas en world-space con XR UI Input Module y ray interactors si se necesitan botones de selección, usando el único EventSystem adecuado. La cámara no se renderiza desde cámaras 2D no estéreo cuando cambia a vista alta.

## E. Comodidad y optimización standalone

- Estética low-poly, iluminación mayoritariamente **baked**, poco post-processing, sombras simples, texturas y materiales modestos; medición temprana en hardware.
- Mantener **frame rate estable** a la frecuencia soportada/configurada en el visor; como primer objetivo de test considerar 72 FPS, **no asumir** que todos los Quest operarán obligatoriamente a esa frecuencia. Registrar FPS y tiempos CPU/GPU en Quest real.
- Priorizar Vulkan/Instancing del perfil Quest. En URP valorar desactivar HDR si no aporta y revisar MSAA/resolución tras medir en visor. No introducir shaders costosos por estética.
- Mantener `StaticSpectator` como default. Vista Planning y transiciones por fundido; sin rotación automática de cabeza. Probar accesibilidad para usuario sentado o de pie, posible incomodidad por vista cenital/altura; los marcadores flotantes cerca del HMD no deben recortar visión.
- No utilizar simulación como prueba final de confort, seguimiento/latencia ni rendimiento.

## F. Checklist para Codex CLI antes de escribir código

Codex debe generar un informe de **estado real** leyendo y **sin alterar** primero:

- `ProjectSettings/ProjectVersion.txt`: editor patch real.
- `Packages/manifest.json`, `Packages/packages-lock.json`: versiones reales de URP, XR Management, OpenXR, XRI, Input System, OpenXR Meta si lo hay.
- `ProjectSettings/` y `Assets/`: pipeline, escenas, presencia de XR Origin, cámaras, actions, prefabs y scripts; si algo de la configuración binaria/Inspector no se puede inferir con fiabilidad desde CLI, marcar **REQUIERE COMPROBACIÓN EN UNITY**.
- Meta Quest Build Profile: instalado/no instalado, settings, proyecto Android y Validación OpenXR; el nombre de archivo de build profile y su estructura pueden variar y no se deben suponer.
- `Editor`/Unity disponible para batch tests: si no, no afirmar que compiló ni que ejecutó Unity.
- Detectar paquetes instalados antes de sugerir otros, no fijar versiones a mano ni mezclar dos stacks de XR.

**Resultado de etapa 0 obligatorio:** informe `Docs/VALIDATION_NOTES.md` con versiones confirmadas, paquetes, ajustes verificados, próximos pasos manuales, lista de errores y resultado real `APK en Quest: PASS / FAIL / NOT TESTED`.

## G. Prompt recomendado para Codex (en español)

Para comenzar **ahora**, sin visor, ejecuta el **Prompt 0** de `Docs/CODEX_PROMPTS.md` (auditoría y XR Interaction Simulator). Para el día en que dispongas del casco, utiliza el **Prompt 5** de ese mismo documento. Todas las instrucciones a Codex están redactadas en español.

No bloquees las fases del juego esperando una prueba real. Registra los resultados en `Docs/VALIDATION_NOTES.md` como `APROBADO`, `FALLIDO` o `PENDIENTE` con evidencia, y nunca declares un APK probado si no se probó.

## H. Fuentes oficiales de referencia

- [Unity 6.6 — XR template VR](https://docs.unity.com/en-us/engine/6000.6/manual/xr/configuring-project-for/template-reference)
- [Unity 6.6 — Meta Quest Build Profile](https://docs.unity.com/en-us/engine/6000.6/manual/xr/configuring-project-for/meta-quest-develop/build-profile)
- [Unity 6.6 — Meta Quest default settings](https://docs.unity.com/en-us/engine/6000.6/manual/xr/configuring-project-for/meta-quest-develop/build-profile-settings)
- [Unity 6.6 — Meta Quest XR packages](https://docs.unity.com/en-us/engine/6000.6/manual/xr/configuring-project-for/meta-quest-develop/packages)
- [Unity 6.6 — XR scene setup](https://docs.unity.com/en-us/engine/6000.6/manual/xr/configuring-project-for/scene-setup)
- [Unity 6.6 — XR input options](https://docs.unity.com/en-us/engine/6000.6/manual/xr/configuring-project-for/scene-setup/input-overview)
- [Unity 6.6 — Untethered optimization](https://docs.unity.com/en-us/engine/6000.6/manual/xr/graphics/untethered-device-optimization)
- [Meta — Software & developer mode setup](https://developers.meta.com/vr/documentation/unity/unity-software-setup/)
- [Meta — XR providers](https://developers.meta.com/vr/documentation/unity/unity-xr-plugin/)
- [Meta — OpenXR Quest Support](https://developers.meta.com/vr/documentation/unity/unity-openxr-settings-quest/)
