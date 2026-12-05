# Plan de pruebas y prioridad hasta el 14 de diciembre de 2026

## Enfoque
No implementar nuevo juego desde cero. Primero preservar ambas escenas que hoy funcionan, luego añadir reglas y recorrido, después verificar la integridad de la UI híbrida C, FEEL y controles VR/PC. **No bloquear el trabajo por falta de Meta Quest**.

## Orden propuesto (ajustable)
| Fecha | Prioridad | Resultado observable |
|---|---|---|
| 4–6 dic | Billar: 16 bolas, rack, detección de troneras, integración FBX sin romper física | La mesa permite un saque sin bolas superpuestas |
| 7–8 dic | Reglas de 8-ball, turnos, faltas, bola negra, HUD | Una partida local jugable hasta ganar o perder |
| 9–10 dic | Golf: 6 segmentos, ruta segura y atajos | El recorrido puede completarse desde inicio a meta |
| 11 dic | CP, caída, penalización, FEEL | Tres checkpoints, recuperación sin bloqueo |
| 12 dic | Probar, calibrar física, corregir cámara/UI | Regresiones documentadas en PC |
| 13–14 dic | Build Quest si hay hardware, demostración y evidencias | Paquete de entrega viable con limitaciones explícitas |

## Escenarios mínimos reproducibles: Billar
- Spawn: 1 blanca + 15 objetivos, ocho en el centro del triángulo, sin solapes.
- Tiro de saque no hace que atraviesen bandas; 6 troneras detectan una sola vez.
- Negro prematuro: derrota con mensaje; negro en saque: derrota según variante local.
- Limpiar lisas y luego negra en tronera seleccionada: victoria para lisas.
- Intentar golpear primero bola rival: falta; entrar blanca: falta + ball-in-hand.
- Al terminar cada tiro cambia o conserva el turno correctamente; nunca queda bloqueado en Moving.

## Escenarios mínimos reproducibles: Golf
- Al menos una trayectoria segura comprobable por los 6 tramos.
- Cruce de puente-regla estrecho posible; caer en puente -> respawn último CP +1 golpe.
- Atravesar punto válido de CP1/2/3 lo activa en ese orden sin duplicar feedback.
- Atajo largo y corto llegan al mismo checkpoint; no hay ruta sin salida irreversible.
- Fallar por hueco central -> respawn seguro sin quedarse bajo terreno ni cámara atascada.
- Hoyo final solo se activa con bola que realmente entra.

## Comunes
- Planificación de 10 s/saltar, apuntado, disparo, cámara estática antes de impulso, vista BallFollow opcional.
- Mismo `ShotCommand` por XR simulado, DesktopShotInput y hardware si ya está disponible; nunca disparar duplicado.
- Un XR Origin / Main Camera / AudioListener / EventSystem por escena.
- FEEL reproduce eventos sin mover o sacudir HMD. UI C sigue legible y no bloquea disparo.
- Sin errores de compilación, referencias faltantes ni ruptura de prefabs/FBX.
- Registrar en `Docs/VALIDATION_NOTES.md`: `Verificado en Editor`, `Inspección estática`, `Pendiente en visor Quest`.
