# SphereShot VR — Billar individual de 15 bolas (v0.7)

**Fecha:** 4 de diciembre de 2026. **Entrega prevista:** 14 de diciembre de 2026.

## Alcance innegociable

Una partida para **un solo jugador**. No crear multijugador local, online, turnos, equipos, IA contrincante, selección de grupos ni tronera cantada. El jugador usa la bola blanca para embocar las 14 bolas numeradas 1–7 y 9–15, en **cualquier orden**, y **solo después** embocar la negra número 8. Se empieza con 16 bolas en total (blanca + 15 objetivo). Lisas/rayadas son distinciones visuales, no grupos asignados.

**No llamarlo 8-ball oficial**: es un *desafío individual inspirado en bola 8*. Se conservan únicamente las reglas que se detallan aquí.

## Rack y modelo

- Rack triangular de cinco filas (1+2+3+4+5) con las 15 bolas objetivo, la 8 en el centro de la tercera fila, una lisa y una rayada en las dos esquinas posteriores; bola blanca fuera del rack para el saque. No exigir número 1 en el vértice si el generador existente distribuye otra bola válida.
- Diámetro, plano jugable, bandas y troneras basados en `PhysicsRoot` y la mesa real. Modelo FBX del usuario solo en `VisualRoot`; no sustituirlo ni cambiar automáticamente la escala. Colisionadores simples, detección de tronera sin duplicados.
- Identidad estable `Cue`, 1–15; no depender de `gameObject.name` como única fuente.

## Estados

`Setup -> Break -> Playing -> BlackEligible -> Victory | Defeat`. Las fases de cámara/tiro existentes (planificación, apuntado, movimiento, espectador) se conservan por separado. El resultado del tiro se resuelve solo tras reposo de todas las bolas o un mecanismo robusto equivalente; no decidir según el orden de callbacks de físicas.

## Reglas de juego

1. Los tiros normales con cualquier número 1–7 y 9–15 son válidos. Esas bolas se descuentan permanentemente del contador al entrar correctamente en una tronera.
2. `RemainingColoredBalls` cuenta 14 al inicio y llega a 0 al embocar las 14 bolas no negras; solo entonces `BlackEligible = true`.
3. Si la bola 8 entra **fuera del saque** cuando faltan bolas de colores: **derrota inmediata** después de resolver el tiro, con mensaje explícito.
4. Si la bola 8 entra **fuera del saque** cuando ya están embocadas las 14 de colores, sin falta de blanca en ese tiro: **victoria**. Si en el mismo tiro entran la última bola de color y la 8, tratar como derrota por negra prematura para evitar depender del orden de triggers.
5. Blanca embocada o fuera de mesa: *scratch*. Reaparecer la blanca en una posición legal sin solaparse con otras bolas y permitir continuar a la misma persona. Registrar falta. No terminar partida por scratch ordinario. Si la negra se emboca en el mismo tiro que la blanca fuera del saque, derrota.
6. Si se emboca una bola de color junto con scratch, **la bola de color permanece embocada**; no rehacer el tiro. Tiros sin bolas embocadas, sin contacto o con falta pueden incrementar estadísticas, pero **no cambian de jugador ni provocan derrota**.
7. Limitar el disparo a situaciones en que todas las bolas estén quietas. Registrar cada tiro una sola vez. Mantener los efectos FEEL y el HUD existentes a través de eventos sin acoplar reglas a efectos.
8. Caída de bola objetivo fuera de la mesa (no tronera): no contar como embocada. Recuperarla legalmente en el área de juego o decidir un comportamiento claro y estable; registrar incidencia. La negra fuera de la mesa fuera del saque: derrota.

## Regla de la negra durante el saque — excepción WPA

La WPA (*Rules of Play*, 8-Ball, 4.3(e)) establece que embocar la negra en un saque legal **no es falta**. Ofrece dos alternativas: (A) reponer la 8 en su punto (*spot*) y continuar con las bolas donde quedaron, o (B) rearmar las 15 y realizar otro saque. Implementar ambas opciones en un panel de UI, con selección en teclado/mouse y XR. La reposición debe buscar posición válida sin colisión; si el punto está ocupado, usar la regla general de *spotting* o alternativa segura documentada.

Si hay scratch al embocar la 8 en el saque, seguir la excepción de 4.3(f): permitir (A) reponer 8 y blanca en mano detrás de la línea de cabecera, o (B) rearmar y repetir el saque. No derrota.

Las demás bolas embocadas durante el saque permanecen embocadas si se opta por reponer solamente la negra; si se repite el saque, rearmar todas. `Break` se marca por el primer disparo del rack, no por un temporizador ni por el número de bolas restante. Una vez que ese tiro terminó, no aplicar excepciones del saque a tiros posteriores.

Saque ilegal (menos de cuatro bolas a banda sin embocar ninguna): por alcance individual, mostrar advertencia y ofrecer repetir saque o aceptar posición; no crear acciones de rival. Si es difícil observar las bandas robustamente, declarar esa verificación como diferida y no inventarla.

**Referencia:** https://www.wpapool.com/wp-content/uploads/2026/01/2026.01.02-WPA-Rules.pdf (8-ball, 4.3, 4.7, 4.8). Se toma solo la excepción de la 8 en el saque, no todas las reglas de competición.

## HUD y usabilidad

- Mostrar `Bolas de colores: 14/14 restantes` al inicio (puede usarse `14 restantes`), `Tiros`, `Faltas`, `Tiempo`, `Estado: Saque / Emboca las bolas / Negra habilitada`.
- No mostrar jugador actual, rival, lisas/rayadas asignadas, cambio de turno ni tronera cantada.
- Acciones: nueva partida, reiniciar partida, pausa; panel de elección si se emboca la negra durante el saque.
- Fin: victoria/derrota, tiros, faltas y tiempo; reiniciar o volver al menú.
- No aplicar camera shake, FOV animado ni desplazamientos inesperados al HMD.

## Pruebas de aceptación

- [ ] Hay 16 bolas con rack triangular estable, ninguna interpenetración.
- [ ] Las catorce de colores se aceptan en cualquier orden.
- [ ] Un tiro normal en el que entra primero la última bola de color y también la 8 resulta en derrota.
- [ ] La 8 antes de completar las catorce (fuera del saque) produce derrota.
- [ ] La 8 tras las catorce (sin scratch) produce victoria.
- [ ] Saque legal con 8 embocada permite reponer la 8 **o** repetir el saque; nunca derrota automática.
- [ ] Saque con 8 + scratch ofrece las alternativas especificadas y nunca derrota automática.
- [ ] Scratch ordinario mantiene el progreso, recoloca la blanca y suma una falta.
- [ ] No hay referencias funcionales a turnos, jugadores A/B, selección de grupos o IA.
- [ ] UI, FEEL, cámara, Input PC y simulador XR existentes siguen funcionando.
- [ ] Las pruebas que no se hayan ejecutado realmente se declaran como pendientes.
