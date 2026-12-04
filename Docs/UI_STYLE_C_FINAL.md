# SphereShot VR — Diseño visual definitivo C: interfaz híbrida

**Versión:** 0.5 · **Fecha:** 25-11-2026 · **Estado:** Diseño aprobado para implementación, sujeto a validación en visor · **Idioma de interfaz:** español.

## 0. Alcance y prioridades

Este archivo define el **aspecto** y la **presentación** de la UI de SphereShot VR. `Docs/PROJECT_SPEC.md` y los controladores realmente existentes conservan autoridad sobre mecánicas, estados y reglas. NO alterar la lógica de tiro, física, XRI, XR Origin, Input Actions ni cámaras. Se contempla Unity 6.6, URP, XRI/OpenXR, Meta Quest Android, pruebas sin visor en Editor, FEEL opcional.

**Antes de aplicar Prompt 6B:** confirmar si ya fue implementado **Prompt 6 (UI funcional)**. Si falta, primero completar Prompt 6 con componentes neutros. No afirmar que ya está hecho solo porque los prompts 0–4 se completaron. Comparar archivos existentes antes de modificar prefabs y escenas. Crear commit de respaldo.

## 1. Concepto

**Playful Modern:** menús principales, pausa, ajustes y resultados con paneles flotantes, modernos, reutilizables y anclados al mundo; datos de puntuación como marcadores diegéticos cerca de cada pista; indicadores minimalistas para apuntar y planificar. Una misma jerarquía de prefabs y componentes con temas intercambiables.

### Tokens visuales (hex, sRGB; usar con Unity URP y TextMeshPro)

| Token | Valor | Uso |
|---|---|---|
| `bg.deep` | `#16232C` | fondo principal sólido en menús |
| `surface.panel` | `#223440` | tarjetas y paneles |
| `surface.raised` | `#2D4351` | superficies elevadas y estados hover secundarios |
| `stroke` | `#526777` | bordes y divisores finos |
| `text.primary` | `#F7F4EC` | títulos y textos principales |
| `text.secondary` | `#C7D3DA` | instrucciones y datos secundarios |
| `billiards.primary` | `#49C4A0` | acento esmeralda, indicador y resaltados |
| `billiards.action` | `#D8B56C` | botón primario dorado; texto `#16232C` |
| `billiards.felt` | `#397057` | referencias al tapete, tablero físico |
| `golf.primary` | `#79DACE` | acción primaria menta; texto `#16232C` |
| `golf.secondary` | `#FFAA90` | coral para detalles / metas |
| `golf.yellow` | `#F4CF78` | marcador secundario tipo juguete |
| `status.warning` | `#F4CF78` | advertencias con icono/texto además del color |
| `status.error` | `#FF8C7C` | errores; nunca solo indicar por color |

Contraste objetivo: texto primario sobre panel oscuro ~11.7:1; secundario sobre panel oscuro ~8.4:1. Texto oscuro `#16232C` sobre acción dorada ~8.2:1 y sobre acción menta ~9.7:1. **No usar texto blanco sobre esmeralda claro** para cuerpo o botones (contraste insuficiente). No depender exclusivamente del color para comunicar estado.

### Estilo y tipografía

- Familia: TMP SDF basada preferentemente en fuente sans-serif ya instalada (p. ej. Liberation Sans; sin descargar fuentes propietarias). Usar máximo una familia regular/bold para ahorrar tiempo.
- Jerarquía visual a escala de referencia Canvas `1100×700`, escala `(0.001,0.001,0.001)`: título principal 64 px, subtítulo 38 px, botones 34–38 px, texto de cuerpo 28–32 px, etiquetas pequeñas no inferiores a 26 px. Son **puntos de partida físicos**, no valores fijos universales; verificar sobre Quest.
- Diseño rectangular suave: radio de referencia 18–26 px en paneles y 12–18 px en botones, bordes 2–3 px, sin efectos de desenfoque / cristales caros. En Unity usar sprites 9-sliced simples o fondos equivalentes, no shaders complejos.
- Iconos lineales o simples de una sola tinta, SIEMPRE acompañados de texto en acciones esenciales. Evitar emoticonos como iconos finales si cambian de apariencia entre fuentes.
- Un panel o tarjeta puede tener relieve de color sólido y sombra tenue simulada con una imagen barata; evitar transparencias superpuestas extensas, bloom agresivo y efectos que dificulten la lectura.

## 2. Layout espacial — unidades reales

**Menú principal**: un panel World Space **1.10 m ancho × 0.70 m alto**, centro a **1.5 m por delante del usuario**, orientado hacia su cabeza, vertical y estable. Posición inicial a altura cómoda respecto al HMD al abrir (no 1.5 m de altura fija desde el suelo).

**Pausa / Ajustes / Resultados**: panel World Space **0.90–1.05 m × 0.60–0.70 m**, a **1.4–1.6 m** iniciales. Se abre frente al usuario y queda **anclado en el mundo**, sin perseguir la cabeza. Botón opcional de recentrar si el jugador se gira.

**Botones primarios**: mínimo sugerido **0.28 m × 0.09 m**, tarjetas de selección de juego ~0.41 m × 0.30 m; distancia visual cómoda entre blancos interactivos, sin superficies enormes superpuestas. El ancho de panel puede ajustarse tras pruebas de campo visual.

**Apuntado (Aiming)**: UI pequeña, en el espacio del mundo, visible ligeramente a un lado y por encima de la zona de interés, reanclada solamente al entrar en Aiming. No colocar permanentemente una barra frente al centro de la mesa / hoyo, ni montar panel grande en la cámara. Como apoyo, un indicador 3D de dirección cerca de la pelota puede mostrar la línea de tiro, si YA existe; no crear predicción física sin autorización.

**Planificación (Planning)**: franja compacta superior en mundo con cuenta regresiva y `Continuar` sin tapar el tablero visto desde arriba. Ubicarla según la vista de planificación real del proyecto, comprobando que no intersecta el tablero ni invade el centro.

**Movimiento / Settling**: ocultar potencia, controles y apuntado; no HUD obstructivo. Marcadores diegéticos pueden continuar mostrando puntuación. No abrir panel flotante automáticamente tras colisiones.

**Pausa**: acción dedicada del Input System ya existente o control compatible y tecla `Escape`/`P` en PC SOLO si no entra en conflicto. No interceptar el botón de sistema reservado por Meta ni duplicar disparos al pulsar UI.

**Nota técnica:** Canvas World Space de uGUI + TMP, `Tracked Device Graphic Raycaster` por Canvas interactivo, un `XR UI Input Module` y un solo EventSystem por escena; rayos XRI al abrir menús, interacción con mouse en Editor conforme a arquitectura existente. Un XR Origin y un AudioListener. Los valores en metros y px son referencias de diseño; validar con dispositivo real.

## 3. Pantallas / distribución

### 3.1 Menú principal (común)

- Encabezado: `SPHERESHOT VR`, subtítulo `Dos juegos. Una perspectiva diferente.` en mitad superior izquierda.
- Dos tarjetas grandes lado a lado o en columna compacta según espacio: `BILLAR` (acento dorado / ilustración geométrica de bola), `MINI GOLF` (menta / ilustración de banderín). Cada tarjeta es un botón completo con hover / pressed.
- Fila inferior: `AJUSTES` y `SALIR` (si ya existe flujo de salida; en visor preferir regresar al sistema solo si corresponde). Sin botón extra inventado.
- Fondo: ambiente 3D de habitación o fondo oscuro simple, sin requerir crear un escenario adicional. La UI es legible aunque el arte no esté terminado.

### 3.2 Planning (ambos juegos)

- Banda compacta: `PLANIFICA TU TIRO`, contador basado en tiempo real del estado y botón `CONTINUAR` / `OMITIR` (usar texto que corresponda a funcionalidad existente).
- Billar: subtexto `Observa las bolas y las troneras`.
- Golf: subtexto `Busca el camino hacia el hoyo`.
- No añadir timeline nuevo ni cambiar duración de 10s; conectar a la existente.

### 3.3 Aiming (ambos juegos)

- Etiqueta pequeña `BILLAR · TIRO #` o `MINI GOLF · GOLPE #` obtenida del modelo de datos real.
- `Dirección` (valor angular/indicador SOLO si disponible) y `Potencia` con barra grande y valor porcentual según el comando de disparo normalizado real.
- Instrucción breve contextual: `Mueve el control para apuntar · Suelta el gatillo para disparar` o textos actualizados a input real. En Editor no mostrar falsamente indicaciones obligatorias de Quest si se está usando teclado: mostrar controles PC apropiados desde la fuente de input.
- Esta micro-UI debe ocultarse al entrar a `ShotPreparing`/`Moving`, con prioridad de mostrar la escena física.

### 3.4 Pause

- Título `PAUSA`, acciones: `CONTINUAR`, `REINICIAR`, `AJUSTES`, `MENÚ PRINCIPAL` con espaciado amplio. Agregar confirmación solo si ya existe mecanismo o es fácil añadir sin afectar estados.
- Mostrar explícitamente **qué acción está seleccionada**. Fondo oscuro opaco >90% para garantizar legibilidad (puede tener alpha si no cuesta mucho en Quest).
- No modificar comportamiento actual de Time.timeScale ni estado físico salvo presentación, hasta inspeccionar su implementación.

### 3.5 Ajustes

- `CÁMARA DURANTE EL MOVIMIENTO`: opción **Espectador fijo** (predeterminada) o **Seguir bola**, con explicación de una línea.
- `VOLUMEN`: deslizador si el servicio de audio existe; sino implementar solo después de confirmar con usuario.
- `COMODIDAD`: solamente opciones **ya disponibles** en juego (no prometer vignette/recenter si no existen). `VOLVER`.
- No cambiar físicamente cámara en la vista previa de ajustes; enlazar control a ajustes existentes.

### 3.6 Resultados

- Billar: `¡DESAFÍO COMPLETADO!`, contador de bolas embocadas y tiros reales. Botones `REINTENTAR`, `MENÚ PRINCIPAL`.
- Mini Golf: `¡HOYO COMPLETADO!`, número real de golpes; mostrar par/estrellas solo si las reglas ya lo ofrecen. Botones `REINTENTAR`, `SIGUIENTE NIVEL` solo si realmente existe, `MENÚ PRINCIPAL`.
- Anima suavemente el panel o el marcador, nunca la cámara. Confeti mínimo cerca del hoyo (FEEL opcional).

## 4. Marcadores diegéticos, no obligatorios para encontrar información

- **Billar:** tablilla/pizarra decorativa junto a la mesa, marco madera/nogal, encabezado `MARCADOR`, valor tiros y objetivos restantes, números cremosos. Que pueda leerse desde posición razonable sin girar completamente la cabeza. Los datos también disponibles en UI de apuntado/resultado.
- **Golf:** marcador de bloques de juguete cerca del circuito, frontal de madera pastel con `GOLPES` y objetivo. Números grandes, cero texto largo. Los datos también disponibles en UI principal.
- Implementar como **vistas del mismo sistema de puntuación**; no duplicar contadores ni persistencia.

## 5. Estados visuales / animaciones FEEL opcionales

| Interacción | Cambio visual | Tiempo recomendado |
|---|---|---|
| Hover | iluminación / cambio sutil de superficie, tamaño del botón hasta 1.04× | 0.12–0.18 s |
| Pressed | tamaño temporal ~0.97×, clic suave | 0.08–0.12 s |
| Disabled | menor contraste + texto/icono explicativo, sin raycast | inmediato |
| Entrada panel | alpha 0→1 y escala muy leve 0.98→1 del panel | 0.16–0.22 s |
| Cambio score | pulso de escala solo en texto / marcador | 0.15–0.20 s |
| Resultado | pulso de texto y sonido breve opcional | 0.20 s |

Puede utilizar FEEL si ya está importado; la UI no debe dejar de compilar ni funcionar si falta. **Prohibido FEEL Camera Shake, cambios FOV, zoom, inclinaciones, roll, animaciones del transform de la cámara HMD**. Evitar postprocesado costoso y shakes del mundo.

## 6. Arquitectura mínima de implementación

No imponer nombres de clases si el proyecto ya contiene otros. Adaptar al código existente.

```text
Assets/_SphereShotVR/
  UI/
    Themes/          # valores de tema, ScriptableObject si simplifica
    Prefabs/
      Common/        # PanelRoot, Button, Card, Label, Slider, Header
      Screens/       # MainMenu, Planning, Aiming, Pause, Settings, Results
      Diegetic/      # BilliardsScoreBoard, GolfToyScoreBoard
    Sprites/         # sprites 9-slice / iconos sencillos
    Fonts/           # TMP SDF ya disponible/permitida
  Scripts/UI/        # presenters/adapters reales; reutilizar si existen
Docs/
  UI_STYLE_C_FINAL.md
  PROMPT_6B_C.md
```

- Presentación desacoplada: `UIStatePresenter` lee estado del juego; `ThemeApplier` o `UITheme` aplica tokens, sin duplicar gameplay.
- Estilo común para botones, tarjetas y paneles; solo inyección de tema de Billar/Golf.
- Asociar elementos desde Inspector y/o prefabs; no buscar cada frame ni crear referencias manuales frágiles.
- No convertir `DesktopShotInput` en la UI de producción; el panel de debug permanece separado y Editor-only.
- Implementar una pantalla a la vez y probar navegación antes de reestilizar la siguiente.

## 7. Criterios de aceptación

1. Las 2 tarjetas del menú cargan los 2 modos reales; los botones tienen hover/pressed/disabled y funcionan con XR Interaction Simulator + ratón en Editor, conforme a la arquitectura.
2. Textos/UI no atraviesan geometría ni aparecen demasiado cerca del HMD en escena; los botones no requieren puntería de precisión.
3. Planning muestra tiempo correcto y permite continuar; Aiming muestra datos reales, desaparece en movimiento.
4. La UI no crea un `ShotCommand` adicional cuando se hace click, no duplica EventSystem / XR Origin / AudioListener y permite volver al menú.
5. La opción de cámara mantiene elección real de StaticSpectator vs BallFollow sin alterar tracking.
6. Marcadores del mundo muestran datos coherentes con menú y resultados.
7. Sin referencias `Missing`, errores de compilación ni dependencia obligatoria de FEEL.
8. Evidencia de pruebas separada entre Editor y Quest; tamaños/contrastes/confort definitivos **pendientes de validación física**.

## 8. Referencias actuales

- Unity XR Interaction Toolkit (UI): https://github.com/Unity-Technologies/XR-Interaction-Toolkit-Examples/blob/main/Documentation/UI-2D.md
- Meta UI layout: https://developers.meta.com/vr/design/styles_layouts/
- Meta display comfort: https://developers.meta.com/vr/design/display/
- Meta typography: https://developers.meta.com/vr/design/styles_typography/

**Vista de referencia externa:** `UI_C_preview.html` (maqueta visual de escritorio; NO es código Unity ni garantiza percepción en HMD).
