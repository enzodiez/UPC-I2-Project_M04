# ✈️ Air Traffic Control (ATC) Tactical Radar Simulator — V3

![C#](https://img.shields.io/badge/Language-C%23%20.NET-239120?style=flat-square&logo=csharp)
![Windows Forms](https://img.shields.io/badge/UI-Windows%20Forms-0078D6?style=flat-square&logo=windows)
![SQLite](https://img.shields.io/badge/Database-SQLite-003B57?style=flat-square&logo=sqlite)
![Algorithms](https://img.shields.io/badge/Engine-4D%20CPA%20%26%20Graph%20Optimization-FF6F00?style=flat-square)

Simulador táctico de control de tráfico aéreo desarrollado en **C# (.NET Framework / Windows Forms)** con arquitectura desacoplada en dos capas (`FlightLib` y `SimulatorInterface`). Integra cinemática continua en 4D ($x, y, t$), detección analítica del Punto de Máximo Acercamiento (**CPA**), resolución global de conflictos mediante **Teoría de Grafos**, un **Motor Meteorológico Estocástico** con ciclo de vida atmosférico, un **Planificador Táctico Acoplado** multi-waypoint en tiempo real, consola de auditoría/telemetría e integración relacional mediante **SQLite**.

---

## 📋 Tabla de Contenidos

1. [Objetivo del Proyecto](#-objetivo-del-proyecto)
2. [Arquitectura del Sistema](#-arquitectura-del-sistema)
3. [Formulación Matemática y Algoritmos](#-formulación-matemática-y-algoritmos)
4. [Motor Meteorológico y Planificación Táctica](#-motor-meteorológico-y-planificación-táctica)
5. [Telemetría, Auditoría e Informes de Misión](#-telemetría-auditoría-e-informes-de-misión)
6. [Persistencia SQLite y Gestión de Aerolíneas (V3)](#-persistencia-sqlite-y-gestión-de-aerolíneas-v3)
7. [Guía de Uso Paso a Paso](#-guía-de-uso-paso-a-paso)
8. [Formato de Archivos de Entrada y Persistencia](#-formato-de-archivos-de-entrada-y-persistencia)
9. [Instalación y Ejecución](#-instalación-y-ejecución)

---

## 🎯 Objetivo del Proyecto

El objetivo de **ATC Tactical Radar Simulator** es proporcionar una herramienta interactiva de asistencia a la decisión para controladores aéreos capaz de:

* **Supervisar y simular** múltiples planes de vuelo simultáneos sobre un espacio aéreo virtual de $1500 \times 1000\text{ NM}$ con avance discreto por ciclos ($\Delta t$) o simulación continua automática.
* **Anticipar pérdidas de separación** antes de que ocurran mediante proyección cinemática 4D sobre polilíneas de vuelo y waypoints intermedios.
* **Resolver conflictos de tráfico** de forma automatizada ajustando perfiles de velocidad sobre el grafo global de conflictos del sector.
* **Gestionar contingencias meteorológicas dinámicas** (tormentas convectivas, tornados y bancos de niebla), calculando desvíos laterales óptimos que evitan tanto el núcleo meteorológico como conflictos secundarios con otras aeronaves.
* **Operar en modo manual o autónomo** con alarmas acústicas y visuales diferenciadas para separación aérea y penetración meteorológica severa.
* **Auditar y exportar resultados** mediante una consola de telemetría no modal en vivo, bitácora cronológica de decisiones y exportación a `.txt` y `.csv`.

---

## 🏗️ Arquitectura del Sistema

El sistema sigue estrictamente el patrón de separación de responsabilidades en dos proyectos independientes dentro de la solución:

| Capa | Proyecto | Clases Principales | Responsabilidad |
| :--- | :--- | :--- | :--- |
| **Lógica de Dominio y Datos** | `FlightLib` | `Position`, `FlightPlan`, `FlightPlanList`, `WaypointTactico`, `FenomenoMeteo`, `GestorMeteorologico`, `PlanificadorTacticoMeteo`, `GeneradorInformesMision`, `Database` | Cinemática 4D, estela histórica real, detección CPA por tramos, optimización incremental sobre grafos, atmósfera estocástica, replanificación táctica, serialización en disco y acceso SQLite. |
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

### 3. Resolución Global de Conflictos mediante Teoría de Grafos
* **Modelado:** Se construye una matriz de adyacencia booleana simétrica $M \in \{0, 1\}^{N \times N}$ donde $M_{ij} = 1$ si los vuelos $i$ y $j$ presentan conflicto futuro en 4D.
* **Optimización Iterativa Incremental:** En hasta 160 iteraciones, el algoritmo selecciona alternativamente el nodo de mayor grado conflictivo ($\text{grado}(i) = \sum_j M_{ij}$) o un nodo conflictivo aleatorio, y evalúa 19 factores de escalado de velocidad $\alpha \in [0.30, 1.90]$ aplicados proporcionalmente a toda la ruta pendiente del avión ($v'_m = \text{clamp}(\alpha \cdot v_m, 70, 650)$).
* **Actualización Eficiente:** En cada paso candidato únicamente se recalcula la fila y columna del nodo modificado ($O(N)$ en lugar de $O(N^2)$), aceptando los cambios que minimizan el número total de aristas $E(M) = \sum_{i<j} M_{ij}$ hasta alcanzar $E(M) = 0$ sin alterar el estado global si no existe solución pura por velocidades.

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

### 2. Evasión Acoplada Multi-Waypoint (`PlanificadorTacticoMeteo`)
Cuando el piloto automático táctico está activo (`chkAutoTactico`), en cada ciclo de simulación el planificador:
1. **Prioriza aeronaves** según su proximidad al fenómeno activo más cercano.
2. **Evalúa retorno a ruta directa y recorte táctico:** Si un avión en desvío ya tiene despejado el corredor directo al destino (sin meteorología ni conflictos 4D con otros tráficos), cancela sus waypoints y retoma rumbo directo. Si el corredor directo aún no está libre pero recalcular el desvío desde su posición actual ahorra más de $3.5\text{ min}$, recorta la trayectoria suavemente.
3. **Genera rutas evasivas por carriles paralelos:** Proyecta la posición y el radio futuro del obstáculo meteorológico y construye un abanico de rutas de 1 o 2 waypoints por babor y estribor con factores de holgura escalonados por aeronave para evitar cuellos de botella.
4. **Minimiza una función de coste multi-objetivo:** Evalúa cada combinación de ruta y perfil de velocidad seleccionando aquella que minimiza:

$$J = \Delta d_{\text{extra}} + 1.5 \cdot \Delta t_{\text{retraso}} + 5000 \cdot N_{\text{conflictos}} + 20000 \cdot N_{\text{intrusionesMeteo}}$$

5. **Barrera final de seguridad:** Tras aplicar los desvíos del ciclo, invoca el resolvedor global sobre grafos si existiera cualquier conflicto residual entre aeronaves.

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