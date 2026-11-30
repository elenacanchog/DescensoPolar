# 🦭❄️ Descenso Polar

![Unity](https://img.shields.io/badge/Unity-6000.6.8f1_(Unity_6)-000000?style=for-the-badge&logo=unity)
![Render Pipeline](https://img.shields.io/badge/URP-Universal_Render_Pipeline-38BDF8?style=for-the-badge)
![Language](https://img.shields.io/badge/C%23-Scripting-239120?style=for-the-badge&logo=csharp)
![Platform](https://img.shields.io/badge/Plataformas-WebGL_%7C_Windows_%7C_Linux-2DD4BF?style=for-the-badge)

**Descenso Polar** es un videojuego arcade 3D de tipo *endless runner* desarrollado en **Unity 6** sobre **Ubuntu Linux**. En él controlarás a una foquita que se desliza sin freno por una ladera ártica infinita iluminada por auroras boreales, esquivando peligros en la nieve, encadenando rachas de peces y huyendo de gigantescas bolas de nieve que bajan rodando tras ella.

---

## 🌐 Jugar y Descargar

* **🎮 Jugar en el navegador y descargas para PC (itch.io - Enlace principal):**  
  👉 **[https://elenacanchog.itch.io/descenso-polar](https://elenacanchog.itch.io/descenso-polar)**  
  *(Incluye versión jugable incrustada en navegador WebGL y archivos descargables para **Windows 64-bit** y **Linux x86_64**).*

* **🕹️ Versión de respaldo en perfil oficial de Unity Play:**  
  👉 **[https://play.unity.com/en/games/240c664f-0c2e-4120-9d7f-eb42c8dec4a9/descensopolar](https://play.unity.com/en/games/240c664f-0c2e-4120-9d7f-eb42c8dec4a9/descensopolar)**  
  *(Perfil de creadora en Unity: `elenacanchog`)*

---

## ✨ Características Principales

* **Generación procedural infinita (`TrackGenerator`):** Pista nevada dividida en tramos modulares de $50\text{ m}$ con generación dinámica de filas de obstáculos y grupos de peces, asegurando siempre al menos un carril libre navegable.
* **4 Modos de Dificultad + Personalización Total (`GameSettings`):**
  * **Paseo Ártico (Fácil):** Ritmo relajado ($10 \rightarrow 16\text{ m/s}$), baja densidad de obstáculos y sin bolas de nieve persecutoras.
  * **Travesía Glacial (Normal):** Experiencia equilibrada ($12 \rightarrow 24\text{ m/s}$) con apariciones ocasionales de bolas de nieve.
  * **Avalancha Extrema (Difícil):** Arranque veloz ($16 \rightarrow 32\text{ m/s}$), aceleración intensa y persecuciones frecuentes.
  * **Personalizado (Avanzado):** Permite configurar velocidad inicial, aceleración por segundo, velocidad máxima (con opción *Sin límite*), densidad, tipos de obstáculos activos en pista, presencia de peces y frecuencia de bolas de nieve.
* **Récords Persistentes:** Guardado local independiente (`PlayerPrefs`) de la mejor distancia recorrida en cada modo de dificultad, además de las preferencias de audio y ajustes personalizados.
* **Mecánica de Persecución y Destrucción (`SnowballPursuit`):** Bolas de nieve gigantes que avisan mediante un indicador visual en pantalla y partículas antes de entrar en escena; si alcanzan a la foca la aplastan bajo un montículo de nieve, pero si el jugador las guía contra un obstáculo, estallan en fragmentos de nieve dejando el obstáculo intacto.
* **Sistema de Audio Multicapa (`AudioManager`):** Música ambiental en portada, música dinámica en carrera, efectos sincronizados para salto (recorte automático de clip), giro lateral sobre la nieve con variación de tono según velocidad, combos al recoger 3 peces seguidos, impacto de bola de nieve, choque con obstáculos y hundimiento fuera del carril.
* **Interfaz Procedural Ártica (`ArcticUIBuilder`):** UI construida íntegramente por código con escalado proporcional (`1280x720`), sprites procedurales de bordes redondeados, tipografías heladas con doble capa de material en TextMeshPro (*SnowtopCaps*, *IceCaps* y *Fredoka-Bold*), animaciones de ola/destello en el título y menú de pausa accesible mediante `Esc`.

---

## 🎮 Controles

| Acción | Teclas |
| :--- | :--- |
| **Desplazarse lateralmente** | `A` / `D` o `Flecha Izquierda` / `Flecha Derecha` |
| **Saltar** | `Espacio` |
| **Pausar partida / Ajustar volumen** | `Esc` |

---

## 🏗️ Estructura del Proyecto

El repositorio sigue la organización estándar de Unity, concentrando toda la lógica del juego, la generación de mallas y la construcción de la interfaz en `Assets/Scripts/`:

```text
DescensoPolar/
├── Assets/
│   ├── Audio/
│   │   ├── Music/                 # Pistas musicales de menú y carrera
│   │   └── SFX/                   # Efectos de sonido (foca, clics, impactos, combos)
│   ├── Fonts/                     # Fuentes TextMeshPro (SnowtopCaps, IceCaps, Fredoka-Bold)
│   ├── Materials/                 # Materiales URP Lit para nieve, foca y entorno
│   ├── Models/                    # Modelos 3D (.fbx) de la foca y elementos del escenario
│   ├── Prefabs/                   # TramoBase, obstáculos (pinos, rocas, muñecos, troncos, agujeros) y peces
│   ├── Scenes/                    # SampleScene (escena principal completa)
│   ├── Shaders/                   # Shader personalizado Custom/AuroraBorealis
│   └── Scripts/
│       ├── GameManager.cs         # Máquina de estados (Inicio, Transición, Carrera, Pausa, Game Over)
│       ├── GameSettings.cs        # Gestión de dificultad, modo personalizado y persistencia PlayerPrefs
│       ├── SealController.cs      # Movimiento, salto, animaciones procedurales, aplastamiento y estela VFX
│       ├── TrackGenerator.cs      # Instanciación y reciclaje infinito de tramos de 50 m
│       ├── SnowballPursuit.cs     # IA de la bola de nieve, aviso OnGUI, colisiones y explosión de partículas
│       ├── SnowballMesh.cs        # Generación procedural de la malla esférica irregular de la bola
│       ├── IceHoleSeal.cs         # Comportamiento de la foca emergente en los agujeros de hielo
│       ├── IceHoleMesh.cs         # Malla procedural del cráter de nieve y agua helada
│       ├── CameraFollow.cs        # Plano cercano de portada, transición en arco y seguimiento suave
│       ├── ArcticUIBuilder.cs     # Construcción completa por código de HUD, Inicio, Opciones, Pausa y Game Over
│       └── AudioManager.cs        # Canales independientes de música, voz, impactos y control de volúmenes
├── Packages/                      # Manifiesto de paquetes (URP, Input System, TextMeshPro)
└── ProjectSettings/               # Configuración del proyecto, físicas, gráficos y perfiles de exportación
```

---

## 🛠️ Proceso de Desarrollo y Decisiones Técnicas

El desarrollo se llevó a cabo de forma iterativa en **Unity 6 (`6000.6.8f1`)** utilizando el **Universal Render Pipeline (URP)** y el **New Input System** sobre **Ubuntu 24.04**:

1. **Presentación Cinematográfica en Portada:** Se configuró `CameraFollow` con un plano cercano frontal hacia la foca rodeada de bosque nevado y auroras boreales. Al pulsar **JUGAR**, la foca realiza un salto de inicio (`PlayIntroHop`) mientras la cámara traza un arco lateral suave hasta posicionarse detrás del personaje.
2. **Interfaz Procedural Autocontenida (`ArcticUIBuilder`):** En lugar de depender de jerarquías manuales propensas a perder referencias en el Inspector, toda la UI se genera en `Awake()` mediante sprites dibujados por código (`Texture2D` con bordes redondeados y halos difuminados) y materiales duplicados de TextMeshPro para lograr nieve opaca sobre las letras sin oscurecer los bordes.
3. **Motor de Audio con Canales Dedicados (`AudioManager`):** Se separaron los `AudioSource` por función (música en bucle, voz de la foca con corrutina de recorte temporal para aislar un único ladrido, impactos con adelanto de inicio `time` para eliminar silencios previos del `.wav`, y deslizamiento lateral con variación dinámica de `pitch`).

---

## 🐛 Problemas Encontrados y Soluciones Aplicadas

Durante las fases de prueba y exportación multiplataforma surgieron varios retos técnicos relevantes que fueron diagnosticados y resueltos:

* **Solapamiento de tramos y agujeros flotantes/enterrados:**
  * *Causa:* El prefab `TramoBase` medía $50\text{ m}$ de largo ($Z \in [-25, +25]$) con superficie superior en $Y = 0.5\text{ m}$, pero `TrackGenerator` instanciaba cada tramo cada $40\text{ m}$ y colocaba filas de obstáculos en $Z = +28\text{ m}$ (fuera del tramo actual), provocando *Z-fighting* y fallos en el `Raycast` de altura de los agujeros.
  * *Solución:* Se sincronizó `trackLength = 50f`, se reubicaron las filas dentro de cada tramo (`12.5f` y `37.5f`) y se calculó la altura de los agujeros directamente a partir de la superficie real del objeto `Suelo` (`0.505f`).
* **Fallo de compilación PhysX por mallas convexas en `Seal.fbx`:**
  * *Causa:* Al compilar el ejecutable, Unity intentaba precalcular colisiones convexas sobre las sub-piezas del modelo 3D de la foca, fallando en los dientes (`teeth_lambert4_0_1`) por tener solo 3 vértices coplanares.
  * *Solución:* Se desactivó `Pre-bake Convex Collision Mesh` en las propiedades de importación de `Seal.fbx` y se dotó tanto a la foca jugadora como a la foca emergente de componentes `CapsuleCollider` optimizados.
* **Desaparición de partículas al exportar (*Shader Stripping*):**
  * *Causa:* En el editor funcionaban, pero en el ejecutable compilado las bolas de nieve no explotaban ni aparecía la estela detrás de la foca. Al revisar `Player.log`, se detectó una `ArgumentNullException` porque Unity eliminaba al compilar el shader `"Universal Render Pipeline/Simple Lit"` buscado dinámicamente con `Shader.Find()`.
  * *Solución:* Se modificaron `SnowballPursuit.cs` y `SealController.cs` para reutilizar el material activo de la escena (`sharedMaterial`) con caché en memoria y respaldo seguro hacia `"Universal Render Pipeline/Lit"`.
* **Compatibilidad de carga y audio en WebGL:**
  * *Solución:* Se activó **Decompression Fallback** en *Player Settings > Web > Publishing Settings* para evitar bloqueos al descomprimir en servidores web, y se ajustó el lienzo incrustado en itch.io a `960x540` (proporción 16:9 exacta) con botón de pantalla completa.

---

## 💻 Cómo Ejecutar en Local

### Opción A: Ejecutar las versiones compiladas (sin instalar Unity)
1. Descarga el paquete correspondiente a tu sistema operativo desde **[itch.io](https://elenacanchog.itch.io/descenso-polar)**.
2. Descomprime el archivo `.zip` completo (manteniendo el ejecutable junto a su carpeta `_Data` y librerías).
   * **En Windows:** Haz doble clic en `DescensoPolar.exe`.
   * **En Linux:** Da permisos de ejecución si es necesario y arranca el binario desde terminal o gestor de archivos:
     ```bash
     chmod +x DescensoPolar.x86_64 && ./DescensoPolar.x86_64
     ```

### Opción B: Abrir el código fuente en Unity
1. Clona este repositorio:
   ```bash
   git clone https://github.com/elenacanchog/DescensoPolar.git
   ```
2. Abre **Unity Hub**, pulsa **Add > Add project from disk** y selecciona la carpeta del proyecto.
3. Ábrelo con **Unity `6000.6.8f1`** (o superior dentro de Unity 6), abre `Assets/Scenes/SampleScene.unity` y pulsa **Play (▶)**.

---

## 🚀 Posibles Mejoras Futuras

* **Potenciadores (*Power-ups*):** Escudo de hielo para romper un obstáculo, imán de peces y propulsión temporal.
* **Tienda y personalización:** Desbloqueo de aspectos y accesorios para la foquita canjeando los peces acumulados.
* **Clasificación online:** Tabla de puntuaciones global (*Leaderboard*) integrada en las versiones WebGL y PC.
* **Soporte táctil:** Controles deslizantes en pantalla para dispositivos móviles y tabletas.
