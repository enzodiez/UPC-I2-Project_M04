# ✈️ Air Traffic Control (ATC) Radar Simulator — V3

![C#](https://img.shields.io/badge/Language-C%23%20.NET-239120?style=flat-square&logo=csharp)
![Windows Forms](https://img.shields.io/badge/UI-Windows%20Forms-0078D6?style=flat-square&logo=windows)
![SQLite](https://img.shields.io/badge/Database-SQLite-003B57?style=flat-square&logo=sqlite)
![Reinforcement Learning](https://img.shields.io/badge/AI-Multi--Agent%20Q--Learning-FF6F00?style=flat-square)

Simulador táctico de control de tráfico aéreo desarrollado en **C# (.NET Framework / Windows Forms)** con arquitectura desacoplada en capas, resolución automática de conflictos mediante **Teoría de Grafos** y un módulo de **Controlador Autónomo basado en Aprendizaje por Refuerzo (RL)** con persistencia de conocimiento.

---

## 📋 Tabla de Contenidos

1. [Arquitectura del Proyecto](#-arquitectura-del-proyecto)
2. [Formulación Matemática y Algoritmos](#-formulación-matemática-y-algoritmos)
3. [Funcionalidad Avanzada: Agente Autónomo RL](#-funcionalidad-avanzada-agente-autónomo-rl)
4. [Correcciones y Mejoras (Revisión V2 → V3)](#-correcciones-y-mejoras-revisión-v2--v3)
5. [Formato de Archivos de Entrada y Persistencia](#-formato-de-archivos-de-entrada-y-persistencia)
6. [Instalación y Ejecución](#-instalación-y-ejecución)

---

## 🏗️ Arquitectura del Proyecto

El sistema sigue estrictamente el patrón de separación de responsabilidades en dos proyectos independientes:

| Capa | Proyecto | Clases Principales | Responsabilidad |
| :--- | :--- | :--- | :--- |
| **Lógica de Dominio y Datos** | `FlightLib` | `Position`, `FlightPlan`, `FlightPlanList`, `Database`, `AgenteRL_ATC` | Cinemática 2D, detección continua CPA, grafos de conflicto, persistencia SQLite y motor Q-Learning. |
| **Presentación e Interfaz** | `SimulatorInterface` | `MainInterface`, `NewFlightPlanInterface`, `FlightInformationInterface`, `ChangeSpeedsInterface`, `ConsolaIAForm` | Renderizado del radar en tiempo real, interacción de usuario, gestión de aerolíneas y consola flotante RL. |

---

## 📐 Formulación Matemática y Algoritmos

### 1. Detección Continua de Conflictos (CPA — *Closest Point of Approach*)
Para evitar falsos negativos entre ciclos discretos $\Delta t$, el simulador calcula analíticamente la distancia mínima entre dos aeronaves $A$ y $B$ parametrizando su movimiento relativo $\vec{r}(s) = \vec{r}_0 + s \cdot \vec{e}$ con $s \in [0, 1]$:

$$s^* = \text{clamp}\left(-\frac{\vec{r}_0 \cdot \vec{e}}{\Vert{}\vec{e}\Vert{}^2},\ 0,\ 1\right), \qquad d_{\min} = \Vert{}\vec{r}_0 + s^* \vec{e}\Vert{}$$

Existe conflicto si $d_{\min} < d_{\text{seguridad}}$, correspondiente exactamente a la tangencia de dos zonas de protección de radio $r = \frac{d_{\text{seguridad}}}{2}$.

### 2. Resolución de Conflictos mediante Teoría de Grafos
* **Modelado:** Se construye una matriz de adyacencia booleana simétrica $M \in \{0,1\}^{N \times N}$ donde $M_{ij} = 1$ si las trayectorias futuras de los vuelos $i$ y $j$ entran en conflicto.
* **Optimización Iterativa Acotada:** El algoritmo identifica los nodos de mayor grado ($\text{grado}(i) = \sum_j M_{ij}$) y evalúa factores multiplicativos de velocidad $v' = \alpha \cdot v_0$ con $\alpha \in [0.20, 2.50]$ para minimizar el número total de aristas $E(M) = \sum_{i<j} M_{ij}$ hasta alcanzar $E(M) = 0$ sin bloqueos ni bucles infinitos.

---

## 🤖 Funcionalidad Avanzada: Agente Autónomo RL

Inspirado en la literatura de control aéreo autónomo multi-agente (*Brittain & Wei, Deep Multi-Agent Reinforcement Learning*), `AgenteRL_ATC` implementa un controlador que aprende por experiencia:

* **Espacio de Estados ($S$):** Discretización local por aeronave `(nivelProximidad, tasaAcercamiento, bandaVelocidad, tramoDestino)`.
* **Espacio de Acciones ($A$):**
  * `DECELERATE` ($0.85 \cdot v$): Reducción táctica para ceder paso en intersecciones.
  * `HOLD` ($1.00 \cdot v$): Mantenimiento de velocidad de crucero.
  * `ACCELERATE` ($1.15 \cdot v$): Incremento de velocidad para despejar cruces.
* **Actualización de Bellman y Persistencia (`rl_brain_atc.dat`):**
  $$Q(s, a) \leftarrow Q(s, a) + \alpha \left[ r + \gamma \max_{a'} Q(s', a') - Q(s, a) \right]$$
  La tabla $Q$ y las métricas acumuladas se serializan en `rl_brain_atc.dat`, permitiendo que el agente conserve todo su aprendizaje entre ejecuciones y siga refinando su política en tiempo real.
* **Ventana Flotante Concurrente (`ConsolaIAForm`):** Interfaz no modal (`Show()`) que permite operar el radar y el piloto automático RL simultáneamente, visualizando la curva de convergencia de recompensas y conflictos.

---

## ✅ Correcciones y Mejoras (Revisión V2 → V3)

1. **Correspondencia Visual Exacta:** Escalado independiente X/Y en `MainInterface` dibujando elipses de semiejes $\frac{d_{\text{seguridad}}}{2}$, alineando la tangencia visual con el cálculo euclídeo.
2. **Resolvedor Global por Grafos:** Sustitución del ajuste voraz sobre un único avión por búsqueda iterativa sobre matriz de adyacencia booleana multi-aeronave.
3. **Resolución en Vivo y Alertas No Bloqueantes:** Aviso inmediato de conflictos sin detener `relojAuto` y opción de resolución automática directamente desde el botón `Conflicts`.
4. **Arquitectura en Capas en Carga de Ficheros:** Traslado de la validación y parsing CSV a `FlightPlanList.CargarUnaLinea(string)` dentro de `FlightLib`, contabilizando líneas malformadas, valores negativos y duplicados.

---

## 📂 Formato de Archivos de Entrada y Persistencia

### Carga de Planes de Vuelo (`.txt` / CSV)
Cada línea representa una aeronave con 7 campos separados por comas:
```text
ID,Compania,OrigenX,OrigenY,DestinoX,DestinoY,Velocidad
IB3102,Iberia,150,150,1150,850,180
VY2045,Vueling,150,850,1150,150,180