# ✈️ Air Traffic Control (ATC) Tactical Radar Simulator — V3

![C#](https://img.shields.io/badge/Language-C%23%20.NET-239120?style=flat-square&logo=csharp)
![Windows Forms](https://img.shields.io/badge/UI-Windows%20Forms-0078D6?style=flat-square&logo=windows)
![SQLite](https://img.shields.io/badge/Database-SQLite-003B57?style=flat-square&logo=sqlite)
![Algorithms](https://img.shields.io/badge/Engine-4D%20CPA%2C%20Graph%20Optimization%20%26%20K--Step%20Envelopes-FF6F00?style=flat-square)

Simulador táctico de control de tráfico aéreo desarrollado en **C# (.NET Framework / Windows Forms)** con arquitectura desacoplada en dos capas (`FlightLib` y `SimulatorInterface`). Integra cinemática continua en 4D ($x, y, t$), detección analítica del Punto de Máximo Acercamiento (**CPA**), resolución global de conflictos mediante **Teoría de Grafos** con viraje frontal simétrico, un **Motor Meteorológico Estocástico** con ciclo de vida atmosférico, un **Planificador Táctico Acoplado** basado en envolventes de peor caso a $K=4$ pasos y partición por subáreas, consola de auditoría/telemetría e integración relacional mediante **SQLite**.

---

## 👥 Equipo de Desarrollo

* **Enzo Díez**
* **Víctor Crespo**
* **David Peñalver**
* **Manel Ruíz**

---

## 📋 Tabla de Contenidos

1. [Equipo de Desarrollo](#-equipo-de-desarrollo)
2. [Objetivo del Proyecto](#-objetivo-del-proyecto)
3. [Arquitectura del Sistema](#-arquitectura-del-sistema)
4. [Formulación Matemática y Algoritmos](#-formulación-matemática-y-algoritmos)
5. [Motor Meteorológico y Planificación Táctica](#-motor-meteorológico-y-planificación-táctica)
6. [Telemetría, Auditoría e Informes de Misión](#-telemetría-auditoría-e-informes-de-misión)
7. [Persistencia SQLite y Gestión de Aerolíneas (V3)](#-persistencia-sqlite-y-gestión-de-aerolíneas-v3)
8. [Guía de Uso Paso a Paso](#-guía-de-uso-paso-a-paso)
9. [Formato de Archivos de Entrada y Persistencia](#-formato-de-archivos-de-entrada-y-persistencia)
10. [Instalación y Ejecución](#-instalación-y-ejecución)

---

## 🎯 Objetivo del Proyecto

El objetivo de **ATC Tactical Radar Simulator** es proporcionar una herramienta interactiva de asistencia a la decisión para controladores aéreos capaz de:

* **Supervisar y simular** múltiples planes de vuelo simultáneos sobre un espacio aéreo virtual de $1500 \times 1000\text{ NM}$ con avance discreto por ciclos ($\Delta t$) o simulación continua automática.
* **Anticipar pérdidas de separación** antes de que ocurran mediante proyección cinemática 4D sobre polilíneas de vuelo y waypoints intermedios.
* **Resolver conflictos de tráfico** de forma automatizada ajustando perfiles de velocidad sobre el grafo global de conflictos del sector y aplicando virajes tácticos simétricos a la derecha ante cruces frontales.
* **Gestionar contingencias meteorológicas dinámicas** (tormentas convectivas, tornados y bancos de niebla), calculando desvíos laterales geométricos que evitan tanto la envolvente futura del fenómeno como conflictos secundarios con otras aeronaves.
* **Operar en modo manual o autónomo** con alarmas acústicas y visuales diferenciadas para separación aérea y penetración meteorológica severa.
* **Auditar y exportar resultados** mediante una consola de telemetría no modal en vivo, bitácora cronológica de decisiones y exportación a `.txt` y `.csv`.

---

## 🏗️ Arquitectura del Sistema

El sistema sigue estrictamente el patrón de separación de responsabilidades en dos proyectos independientes dentro de la solución:

| Capa | Proyecto | Clases Principales | Responsabilidad |
| :--- | :--- | :--- | :--- |
| **Lógica de Dominio y Datos** | `FlightLib` | `Position`, `FlightPlan`, `FlightPlanList`, `WaypointTactico`, `FenomenoMeteo`, `GestorMeteorologico`, `PlanificadorTacticoMeteo`, `GeneradorInformesMision`, `Database` | Cinemática 4D, estela histórica real, detección CPA por tramos, optimización incremental sobre grafos, atmósfera estocástica, replanificación táctica por envolventes, serialización en disco y acceso SQLite. |
| **Presentación e Interfaz** | `SimulatorInterface` | `MainInterface`, `NewFlightPlanInterface`, `SecurityCiclesInterface`, `FlightInformationInterface`, `ChangeSpeedsInterface`, `ClickedData`, `MissionReportInterface` | Renderizado radar con escalado proporcional, dibujado de estelas históricas, polilíneas de desvío, celdas meteorológicas, control manual/automático con alarmas sonoras, gestión de aerolíneas y visor no modal de informes. |

---

## 📐 Formulación Matemática y Algoritmos

### 1. Cinemática Discreta y Polilínea Multi-Waypoint
Cada aeronave mantiene una cola FIFO de waypoints tácticos $W = \{w_1, w_2, \dots, w_k\}$ seguida de su destino final $P_{\text{dest}}$, donde cada tramo $m$ tiene asignada una velocidad específica $v_m$ (en nudos). Durante un ciclo de duración $\Delta t$ (en minutos), el avance espacial en cada segmento viene dado por:

$$\Delta d = \frac{v_m \cdot \Delta t}{60}$$

Si $\Delta d$ supera la distancia restante hasta el waypoint activo $w_1$, la aeronave alcanza exactamente $w_1$, consume el tiempo parcial $t_{\text{consumido}} = \frac{60 \cdot d(P, w_1)}{v_m}$, desencola $w_1$ y continúa avanzando en el mismo ciclo hacia el siguiente vértice con la nueva velocidad asignada. Cada posición alcanzada se registra en `historialRecorrido` para trazar la trayectoria real recorrida sobre el radar.

### 2. Detección Continua de Conflictos en 4D (CPA — *Closest Point of Approach*)
Para evitar falsos negativos entre ciclos discretos cuando dos aeronaves cambian de rumbo o velocidad en distintos waypoints, el motor divide el horizonte común $T_{\lim} = \min(T_{\text{restante}, A}, T_{\text{restante}, B})$ en todos los instantes de cambio de tramo $\{t_0, t_1, \dots, t_p\}$.

Dentro de cada subintervalo $[t_k, t_{k+1}]$, ambas trayectorias son rectilíneas y uniformes. Parametrizando el vector de posición relativa $\vec{r}(s) = \vec{r}_0 + s \cdot \vec{e}$ con $s \in [0, 1]$, donde $\vec{r}_0 = P_A(t_k) - P_B(t_k)$ y $\vec{e} = [P_A(t_{k+1}) - P_B(t_{k+1})] - \vec{r}_0$, el instante normalizado de máximo acercamiento y la distancia mínima analítica son:

$$s^* = \text{clamp}\left(-\frac{\vec{r}_0 \cdot \vec{e}}{\Vert{}\vec{e}\Vert{}^2},\ 0,\ 1\right), \qquad d_{\min} = \Vert{}\vec{r}_0 + s^* \vec{e}\Vert{}$$

Se declara conflicto futuro si $d_{\min} < d_{\text{seguridad}}$ en algún subintervalo, lo cual coincide geométricamente con la tangencia de dos zonas de protección circulares de radio $R = \frac{d_{\text{seguridad}}}{2}$.

### 3. Resolución Global de Conflictos y Viraje Frontal Simétrico
* **Grafo de Conflictos:** Se construye una matriz de adyacencia booleana simétrica $M \in \{0, 1\}^{N \times N}$ donde $M_{ij} = 1$ si los vuelos $i$ y $j$ presentan conflicto futuro en 4D.
* **Optimización Iterativa por Velocidad:** En hasta 300 iteraciones, el algoritmo selecciona alternativamente el nodo de mayor grado conflictivo ($\text{grado}(i) = \sum_j M_{ij}$) o un nodo conflictivo aleatorio, y evalúa 18 factores de escalado de velocidad $\alpha \in [0.30, 2.15]$ aplicados proporcionalmente a toda la ruta pendiente ($v'_m = \text{clamp}(\alpha \cdot v_m, 70, 650)$), actualizando únicamente la fila y columna del nodo modificado ($O(N)$).
* **Viraje Simétrico a la Derecha (Conflictos Frontales):** Si tras agotar el ajuste de velocidades persiste un conflicto colineal/frontal irresoluble únicamente variando rapidez, el sistema calcula el punto medio de máximo acercamiento $P_{\text{CPA}}$ e inserta un waypoint lateral a la derecha respecto al rumbo de cada aeronave implicada a distancia $\frac{d_{\text{seguridad}}}{2} + 8\text{ NM}$. Una vez superado el cruce y despejado el corredor directo, ambos vuelos cancelan automáticamente el desvío y recuperan su ruta directa.

---

## 🌩️ Motor Meteorológico y Planificación Táctica

### 1. Ciclo de Vida Atmosférico (`FenomenoMeteo` y `GestorMeteorologico`)
El simulador modela tres tipos de fenómenos meteorológicos con evolución estocástica por ciclo:
* **`TORMENTA` (Naranja):** Celda convectiva severa de acceso prohibido (`EsZonaProhibida() == true`).
* **`TORNADO` (Magenta):** Vórtice de alta intensidad y trayectoria errática ($\pm 0.35\text{ rad}$ por ciclo) de acceso prohibido.
* **`NIEBLA` (Azul claro):** Zona de visibilidad reducida que penaliza la velocidad operativa sin prohibir el tránsito si rodearla resulta más costoso.

Cada fenómeno atraviesa cuatro fases según su progreso normalizado $\rho = \frac{\text{cicloActual}}{\text{duracionTotal}}$:
1. **`FORMACION` ($\rho < 0.25$):** Crecimiento progresivo desde el $25\%$ hasta el $100\%$ de su radio máximo.
2. **`MADUREZ` ($0.25 \le \rho < 0.72$):** Intensidad máxima ($I = 1.0$) con ligeras pulsaciones atmosféricas.
3. **`DISIPACION` ($0.72 \le \rho < 1.0$):** Reducción gradual del radio e intensidad hasta desaparecer.
4. **`FINALIZADO` ($\rho \ge 1.0$):** Eliminación automática del espacio aéreo.

### 2. Cómo Piensa y Opera el Planificador Táctico (`PlanificadorTacticoMeteo`)
Cuando el piloto automático táctico está activo (`chkAutoTactico`), el sistema distingue entre escenarios despejados (resolución pura por velocidades y viraje frontal) y escenarios con meteorología activa, ejecutando el siguiente proceso en cada ciclo:

1. **Pre-cálculo de Envolventes de Peor Caso ($K = 4$ pasos):**
   Una única vez por ciclo, cada fenómeno activo proyecta su posición futura, la evolución de su radio según su fase y la dispersión lateral máxima acumulada por cambio aleatorio de rumbo a lo largo de los próximos $K=4$ pasos:

   $$R_{\text{env}}(k) = R_{\text{futuro}}(k) + \sum_{m=1}^{k} 0.65 \cdot v_{\text{viento}} \cdot \Delta t \cdot \sin\left(\min\left(\frac{\pi}{2},\ m \cdot \theta_{\max}\right)\right)$$

2. **Detección de Invasión y Retorno Automático a Ruta Directa:**
   Para cada aeronave se comprueba si alguna envolvente corta la línea recta hacia su destino dentro del horizonte temporal de alcance del vuelo. Si un avión estaba desviado (por meteorología o por viraje frontal) y su corredor directo al destino vuelve a estar limpio de amenazas y conflictos 4D, elimina sus waypoints y retoma rumbo directo.

3. **Partición Geométrica por Subárea Mínima:**
   Cuando un fenómeno invade la trayectoria, la recta $\text{Avión} \to \text{Destino}$ divide los círculos de la envolvente en dos semiplanos (babor y estribor). El planificador estima el área proyectada a cada lado ($\sum E_{s,k}^2$) y selecciona siempre **el lado de menor subárea** para minimizar el rodeo.

4. **Evaluación de Tres Alternativas de Trayectoria:**
   Para cada fenómeno invasor (encadenando waypoints en orden de cercanía si hay varios), el motor evalúa tres candidatos:
   * **Alternativa 1 — Ruta Directa / Actual sin Desvío:** Verifica dinámicamente paso a paso en espacio-tiempo si el avión en movimiento realmente coincide con el fenómeno (incluyendo holgura por giro errático de tornados). Si el fenómeno está detrás persiguiendo al avión sin alcanzarlo, mantiene la línea recta sin desviarse.
   * **Alternativa 2 — Waypoint en Punto Medio de la Subárea ($0.5 \cdot E_s$):** Sitúa el waypoint a mitad de la extensión máxima de la subárea elegida, ofreciendo un desvío suave y de bajo retraso cuando la trayectoria queda limpia.
   * **Alternativa 3 — Waypoint en Borde Exterior ($E_s + \text{margen}$):** Si el punto medio sigue tocando la proyección del fenómeno o provoca un conflicto aéreo que el borde exterior evita, desplaza el waypoint al contorno exterior más alejado del centro del fenómeno.

5. **Tratamiento Diferenciado de Niebla y Acoplamiento con Tráfico:**
   Si la evasión responde únicamente a `NIEBLA` y el desvío incrementa la distancia restante en más de un $12\%$ (o genera un conflicto aéreo irresoluble), el avión descarta el desvío y atraviesa la niebla asumiendo la penalización de velocidad. Tras cada replanificación se actualiza incrementalmente su fila/columna en la matriz de conflictos para resolver de inmediato cualquier interacción con el resto del tráfico.

---

## 📊 Telemetría, Auditoría e Informes de Misión

A través de **`GeneradorInformesMision`** y la ventana no modal **`MissionReportInterface`**, el usuario puede supervisar en tiempo real mientras la simulación avanza:
* **Resumen Ejecutivo y Análisis IA:** KPIs globales del sector, estado de los fenómenos activos, desglose por vuelo (desvíos ejecutados, distancia extra en NM y adelanto/retraso acumulado en minutos) y bitácora combinada `[METEO]` + `[ATC]`.
* **Telemetría por Aeronave:** Tabla interactiva ordenable con velocidad nominal frente a velocidad actual, estado operativo (`EN RUTA`, `EN DESVÍO`, `ATERRIZADO`) y métricas acumuladas.
* **Bitácora de Decisiones Tácticas:** Registro cronológico numerado de todas las maniobras ejecutadas por el planificador autónomo.
* **Exportación Profesional:** Generación directa de informes completos en formato texto (`.txt`) y hojas de métricas estructuradas (`.csv`) compatibles con Excel.

---

## 🗄️ Persistencia SQLite y Gestión de Aerolíneas (V3)

Mediante la clase **`Database`** (`System.Data.SQLite`), la aplicación gestiona el catálogo persistente de compañías aéreas (`companies`) y credenciales de acceso (`usuarios`):
* **Consulta Integrada:** Al inspeccionar un plan de vuelo individual o el listado completo de vuelos, se muestran el nombre, teléfono y correo electrónico de la aerolínea asociada.
* **Mantenimiento CRUD de Compañías:** Interfaz dedicada para listar toda la base de datos, registrar nuevas aerolíneas y eliminar compañías existentes.
* **Notificación a Compañías:** Tras aplicar cambios de velocidad para resolver conflictos, permite generar un archivo de notificación detallando cada ajuste junto con el teléfono y email de las compañías implicadas.

---

## 🕹️ Guía de Uso Paso a Paso

1. **Cargar Escenario (`Options → Add a new flight plan`):**
   * Permite introducir vuelos manualmente, cargar una lista de planes de vuelo desde `.txt`/`.csv` o restaurar una simulación completa previamente guardada (incluyendo meteorología e historial `Undo`).
2. **Configurar Parámetros del Sector (`Options → Add security distance and cycle duration`):**
   * Define la distancia mínima de separación entre aeronaves ($d_{\text{seguridad}}$) y la duración en minutos de cada ciclo ($\Delta t$).
3. **Iniciar Simulación (`Options → Start simulation`):**
   * Valida los datos, predice conflictos iniciales ofreciendo resolución automática y habilita los controles tácticos del radar.
4. **Operación en el Radar:**
   * **`Move` / `Automatic simulation`:** Avanza un ciclo o ejecuta la simulación continua.
   * **`Auto-evitar conflictos y meteo` (`CheckBox`):** Conmuta en tiempo real entre **piloto automático táctico** (evasión de tormentas y separación libre de conflictos) y **modo manual** (las aeronaves siguen su plan original, disparando alarmas visuales y sonoras tanto por pérdida de separación como por penetración en tormentas/tornados).
   * **`Conflicts`:** Predice conflictos futuros entre aeronaves y permite resolverlos ajustando velocidades.
   * **`Change Speeds`:** Permite modificar manualmente la velocidad de una aeronave comprobando al instante si la nueva velocidad genera conflictos.
   * **`Flight Information` / Clic sobre avión:** Muestra los datos detallados del vuelo y su aerolínea.
   * **`Undo last step`:** Retrocede un ciclo completo restaurando posiciones, estelas, waypoints y fenómenos meteorológicos.
   * **`Save Simulation`:** Guarda en `.txt` el estado íntegro de la simulación, la pila `Undo` y la atmósfera activa.
   * **`Reports / AI`:** Abre la consola no modal de telemetría, bitácora táctica y exportación `.txt`/`.csv`.

---

## 📂 Formato de Archivos de Entrada y Persistencia

### 1. Carga de Planes de Vuelo (`.txt` / CSV)
Cada línea define una aeronave con 7 campos separados por comas:
```text
ID,Compania,OrigenX,OrigenY,DestinoX,DestinoY,Velocidad
IB3102,Iberia,150,150,1150,850,180
VY2045,Vueling,150,850,1150,150,180
```

### 2. Carga de Escenarios Meteorológicos (Opcional)
Permite predefinir celdas atmosféricas iniciales con 7 campos separados por comas:
```text
Tipo,PosX,PosY,Vx,Vy,RadioMaximo,DuracionCiclos
TORMENTA,720,480,1.2,-0.8,130,35
NIEBLA,400,300,0.5,0.4,150,40
```

### 3. Guardado Completo de Simulación (`.txt`)
Al pulsar **`Save Simulation`**, se serializa en un único archivo legible:
* Cabecera `SIMULACION;<securityDistance>;<cycleDuration>`.
* Estado actual de cada vuelo (16 campos: coordenadas, velocidad nominal/actual/final, cola de waypoints `x:y:vel|...`, distancia recorrida, tiempo volado y número de desvíos).
* Bloque `ESTADO` con cada nivel de la pila `Undo`.
* Bloque `METEO` con los parámetros y fase de cada fenómeno meteorológico activo.

---

## 💻 Instalación y Ejecución

1. Clona o descarga el repositorio y abre el archivo de solución (`.sln`) en **Visual Studio 2019 / 2022**.
2. Asegúrate de que el paquete NuGet **`System.Data.SQLite`** esté restaurado en `FlightLib` y `SimulatorInterface` (plataforma objetivo `x86` o `x64` según la arquitectura de SQLite instalada).
3. Verifica que el recurso gráfico `plane.png` esté configurado con `Copiar en el directorio de salida = Copiar siempre`.
4. Establece **`SimulatorInterface`** como proyecto de inicio y pulsa **`F5`** para compilar y ejecutar.