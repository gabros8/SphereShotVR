# PROMPT 10 CORREGIDO — Billar individual para Codex CLI

Copia este texto a Codex, después de agregar los documentos a `Docs/`:

```text
Responde y documenta TODO en ESPAÑOL. Proyecto SphereShot VR, Unity 6.6, URP, OpenXR/XRI Meta Quest, con pruebas en PC mediante controles de escritorio y XR Interaction Simulator. Entrega: 14 de diciembre de 2026.

Lee AGENTS.md, Docs/PROJECT_SPEC.md y sobre todo Docs/REGLAS_BILLAR_SOLO.md. Este último ANULA las indicaciones anteriores sobre multijugador, turnos, grupos asignados y derrota por bola 8 en el saque. Si encuentras Docs/PROMPT_10_BILLAR_8BALL.md o Docs/REGLAS_BILLAR_8BALL.md, trátalos como versiones HISTÓRICAS y no los implementes.

Primero audita el proyecto REAL (escenas, scripts, prefabs, geometría de mesa y bolas, estados, UI, FEEL, input PC/XR). Muestra tu plan y guarda las referencias antes de cambios destructivos. Recomienda commit de Git. No recrees escenas enteras, no borres .meta ni modifiques prefabs Blender sin necesidad.

OBJETIVO: ampliar el prototipo de billar a un juego exclusivamente INDIVIDUAL. Una sola persona realiza todos los tiros. Crear 16 bolas totales: blanca, lisas 1–7, negra 8 y rayadas 9–15. Rack triangular de 15. El jugador debe embocar LAS 14 bolas de colores (lisas + rayadas, cualquier orden), y FINALMENTE la bola 8 para ganar. No se asignan grupos ni se cambia de turno. Ningún oponente, IA ni multiplayer en la red o local.

Reglas de derrota: introducir la negra antes de limpiar las otras 14 pierde solo SI NO ES EL SAQUE. En un tiro ordinario donde caen la última bola de color y la negra al mismo tiempo, también pierde (no importa el orden de OnTriggerEnter). Después de limpiar todas las de colores, embocar legalmente la 8 gana. Scratch y negra simultáneos fuera del saque significa derrota. El scratch sin negra suma falta, repone blanca legalmente y se sigue jugando; no anula bolas de color ya embocadas.

EXCEPCIÓN IMPORTANTE del saque tomada de WPA: si entra la negra en un SAQUE LEGAL, NO se pierde automáticamente. Ofrecer UI con 2 opciones: (1) recolocar bola 8 en posición legal y conservar posiciones actuales, (2) rearmar triángulo y repetir saque. Si entra la blanca y la 8 en el saque, tampoco perder; ofrecer (1) reponer 8 y blanca detrás de línea de cabecera, o (2) rearmar y repetir saque. Estas son las opciones relevantes de WPA 4.3(e)-(f). Asegurar que `IsBreakShot` se fija al comenzar el tiro y no depende del conteo de bolas al finalizar.

Estadísticas y HUD: bolas de colores restantes 14..0, tiros, faltas, tiempo, estado del juego, botón de reinicio; al final mostrar victoria o derrota y resultado. No mostrar 'Jugador 1', 'Jugador 2', 'turno', 'grupo asignado', 'bola cantada' ni 'tronera cantada'. Actualizar o retirar cuidadosamente cualquier interfaz/servicio multijugador introducido por trabajos anteriores, preservando referencias necesarias para los demás juegos.

Mesa: usar mi modelo Blender en `VisualRoot` y geometría física independiente en `PhysicsRoot` con superficie, seis troneras y bandas. Calibrar diámetros y límites contra la escena real; no escalar arbitrariamente el modelo ni reemplazarlo por un cubo. Registrar eventos de tronera exactamente una vez. Resolver el resultado cuando todas las bolas relevantes se detengan. Usar el flujo existente de Planning/Aiming/Moving/Spectator, ShotCommand, DesktopInput y XRInput, manteniendo interfaz visual C y FEEL.

Trabaja por etapas verificables:
A) inspección y preparación de 16 bolas y rack, sin reescribir física existente;
B) estado individual, contador de 14 bolas, saque especial, condiciones de victoria/derrota y reposición de blanca;
C) UI World Space para contador, elección de negra en saque y fin de partida; eventos FEEL sin efectos de cámara VR;
D) pruebas EditMode para reglas puras y pruebas PlayMode en PC y simulador XR.

No afirmes haber probado Unity/Meta Quest si no lo ejecutaste. Reporta archivos modificados, pasos de Inspector, estado de pruebas realmente ejecutadas y posibles errores conocidos. No avances a Mini Golf con este prompt.
```
