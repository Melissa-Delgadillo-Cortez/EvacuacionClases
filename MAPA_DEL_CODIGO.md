# Mapa del código: qué hace cada archivo y dónde encontrar cada cosa

**Lenguaje:** C# (el lenguaje de Unity). Todo el código está en `Assets/`:

| Carpeta | Qué hay |
|---|---|
| `Assets/Scripts/` | La **lógica del juego** (se ejecuta al darle Play): jugador, personas, fuego, humo, alarma, letreros, luces... |
| `Assets/Editor/` | El **constructor del edificio**: código que, al ejecutarse desde el menú **FICCT** de Unity, genera toda la escena (paredes, pisos, muebles, personas, luces). No se ejecuta durante el juego. |
| `Assets/Shaders/` | Los shaders: `FICCT_Senal.shadergraph` (Shader Graph de los letreros de salida) y dos shaders cortos para texto y transparencias. |
| `Assets/Materiales/`, `Assets/Texturas/Gen/` | Materiales y texturas (las texturas se generan solas por código). |
| `Assets/Scenes/` | `Escenario.unity` y `FICCT.unity` (edificio completo), `Escenario_Prototipo.unity` (la escena de prueba original). |

> **Importante:** la escena se *genera por código*. Si cambias algo a mano en la escena (mover una pared, una persona...) y luego ejecutas **FICCT > 1. Construir escenario completo**, ese cambio se pierde. Los cambios permanentes se hacen en `Assets/Editor`.

---

## 1. Lógica del juego (`Assets/Scripts`)

### Control del simulacro
| Archivo | Para qué sirve |
|---|---|
| `GameManager.cs` | **El director.** Es la máquina de estados: **Inicio** (pantalla de bienvenida, Enter) → **Normal** → **Alarma** → **Terminado**. Maneja el reloj, las 3 misiones, el **puntaje con penalizaciones** y la pantalla de resultados. Aquí se ajustan los tiempos: `fireStartDelay` (12 s hasta que empieza el fuego), `autoAlarmDelay` (80 s: la alarma suena sola), `blockDelay` (25 s después de la alarma se derrumba la salida), `timeLimitAfterAlarm` (330 s para evacuar), `idealTime` (150 s: si tardas más pierdes puntos), `minSavedForSuccess` (2 personas para ganar), y los puntos de cada penalización (`smokePenalty`, `slowPenalty`, `autoAlarmPenalty`). |
| `Hud.cs` | La interfaz que ve el jugador (se crea por código): pantalla de bienvenida, barra de vida, lista de misiones, reloj, mensajes, la mira, el texto "E: ..." y la pantalla de resultados con el botón de reiniciar. |
| `AssemblyPoint.cs` | La zona verde del patio (punto de encuentro). Detecta cuando llega el jugador o una persona evacuada. |

### Jugador e interacción
| Archivo | Para qué sirve |
|---|---|
| `PlayerController.cs` | El jugador en primera persona: caminar, correr, agacharse, saltar, mirar con el mouse, la vida, el daño por humo (de pie se pierde mucho más rápido que agachado) y el uso del extintor con raycast. También lanza el rayo de la tecla **E**. |
| `Interactable.cs` | Clase base de todo lo que se usa con **E**. Define tres cosas: el texto que aparece (`Prompt`), si se puede usar ahora (`CanInteract`) y qué pasa al usarlo (`Interact`). |
| `Door.cs` | Las puertas. Se abren y cierran con E (giran desde la bisagra). Las personas las abren solas al pasar. La puerta del Aula 23 completa la misión "cerrar la puerta". |
| `AlarmButton.cs` | El pulsador rojo de alarma (uno por piso). Al pulsarlo llama a `GameManager.TriggerAlarm`. |
| `ExtinguisherPickup.cs` | El extintor del suelo (uno por piso). Con E pasa a tu mano. |
| `CpuPickup.cs` | El **CPU** que se puede tomar (E), cargar en la mano, lanzar (clic derecho o G) o soltar (Q). Si un CPU lanzado cae sobre un fuego, llama a `FireSpot.Feed` (el fuego crece), el CPU se quema y desaparece. |
| `Knockable.cs` | Lo que **cae por un impacto**: se le pone a mesas, monitores y CPU. Están quietos hasta que un cuerpo con física (un CPU lanzado, un extintor tirado, otro objeto que cae) los golpea más fuerte que su `threshold`; entonces salen empujados, vuelcan y las mesas sueltan lo que tienen encima. |
| `CatAgent.cs` | Los **gatos** de la facultad: viven en la planta baja, se pueden acariciar con E y, al sonar la alarma, corren al patio (donde está la gente). No cuentan como personas en el puntaje. |

### Personas
| Archivo | Para qué sirve |
|---|---|
| `NpcAgent.cs` | **Todas las personas.** Usan NavMesh para caminar. Tienen un rol: `Wanderer` (camina por el piso y entra/sale de aulas), `Disoriented` (se desorienta y espera hasta que la guías), `Trapped` (herida/atrapada, espera tu ayuda), `Keyholder` (Don Mateo, el de las llaves). Antes de la alarma siguen una rutina; con la alarma evacúan al patio (con velocidades y reacciones distintas); si les pulsas E, te siguen. Las marcas **!** y **?** sobre la cabeza también se manejan aquí. |
| `FaceCamera.cs` | Hace que esas marcas (**!**, **?**) siempre miren hacia ti. |

### Fuego y humo
| Archivo | Para qué sirve |
|---|---|
| `IgnitionPoint.cs` | Un "punto donde puede empezar un fuego" (con su tiempo de espera, la puerta asociada y el nombre del lugar). Los puntos se crean en `FICCTBuilder_Scene.cs` (`BuildManagers`). |
| `FireManager.cs` | Una **corrutina** que va encendiendo los fuegos según el tiempo de cada `IgnitionPoint`: así el incendio se propaga a aulas, pasillos y pisos nuevos. |
| `FireSpot.cs` | Un foco de fuego. Crece con el tiempo. Pequeño: se apaga con el extintor. Grande: ya no se apaga, hace más daño y bloquea el paso (NavMeshObstacle con carve). |
| `SmokeSystem.cs` | El humo por zonas (piso × tramo del edificio): una capa gris que baja desde el techo según los fuegos cercanos. Una puerta cerrada contiene el humo. |
| `Fx.cs` | Efectos creados por código: llamas, humo, chorro del extintor y los sonidos (sirena, siseo, pitidos, portazo, murmullo, crepitar del fuego, estruendo de caída). Los pasos usan los `.wav` de `Assets/Resources/FICCT`. |

### Salidas, letreros y luces
| Archivo | Para qué sirve |
|---|---|
| `ExitSign.cs` | Los **letreros de salida**. Usan el material del Shader Graph y le cambian el estado: 0 normal, 1 emergencia, 2 bloqueada (se ponen rojos y dicen BLOQUEADA). |
| `EmergencyLighting.cs` | Cuando suena la alarma **apaga las luces normales**, baja la luz del sol y deja solo las rojas de emergencia (que laten). Entra poco a poco un **Volume de posproceso** (viñeta roja y colores apagados). |
| `BlockedRoute.cs` | El **derrumbe** de la salida principal: aparece el escombro, bloquea el NavMesh, avisa a las personas para que recalculen su ruta y pone los letreros de esa salida en "bloqueada". |

---

## 2. Constructor del edificio (`Assets/Editor`)

Menú **FICCT** de Unity: **1. Construir escenario completo** y **2. Compilar ejecutable (Build/)**.

| Archivo | Para qué sirve |
|---|---|
| `FICCTBuilder.cs` | Las herramientas base: materiales, cajas con UV en metros (para que las texturas tengan su escala real), muros con huecos, puertas, luces, textos. |
| `FICCTBuilder_Floors.cs` | Cada **piso**: losas (con el hueco de la escalera), muros exteriores, paredes del pasillo, **aulas** (pizarra, mesas, sillas, ventiladores), **laboratorios** del piso 4, baños, zona de descanso, ascensores, luces, el pulsador de alarma y el extintor de cada piso. |
| `FICCTBuilder_Lobby.cs` | El lobby y sus oficinas (CIS, cajas, sala de docentes, CPD, decanato...), el **auditorio**, la **escalera principal en U**, la **escalera de emergencia exterior**, el balcón, los **letreros de salida** y el **cuarto de llaves**. |
| `FICCTBuilder_Scene.cs` | Lo general: el menú, el **patio** y el punto de encuentro, los árboles y la reja, el sol, el **jugador** (dónde empieza), los gestores (`GameManager`, humo, luces...), los **puntos de ignición** y las **29 personas** (nombres, roles y dónde están). |
| `FICCTBuilder_People.cs` | Arma cada **persona** con todo su detalle: cabeza (ojos, cejas, nariz, boca, orejas, pelo, lentes), cuello, camisa, credencial, brazos, manos, piernas, zapatos y accesorios (mochila, reloj, falda, chaleco y llavero de Don Mateo). Deja brazos, piernas y cabeza en "pivotes" que `NpcAgent.cs` balancea al caminar. |
| `FICCTBuilder_Details.cs` | Los **detalles del edificio**: zócalos, franja azul, marcos de puerta, apliques de luz, carteleras, reloj, dispensador de agua, plantas, alféizares, cornisas de fachada y los equipos de la azotea (tanque, aires acondicionados, pararrayos). |
| `FICCTBuilder_Cpu.cs` | Arma cada **CPU** (torre de computadora): caja con colisión y física, más panel frontal, unidad de DVD, botón y luz de encendido. Se coloca en los laboratorios y sobre el escritorio del docente de cada aula (`FICCTBuilder_Floors.cs`). |
| `FICCTBuilder_Props.cs` | Arma las **mesas** (grupo de piezas) y los **monitores** (con colisión) que reaccionan a los impactos, con `Knockable`. Se usan en las aulas y los laboratorios (`FICCTBuilder_Floors.cs`). |
| `FICCTBuilder_Cats.cs` | Arma los **dos gatos** con primitivas: "Ingeniero Kevin" (atigrado con rayas y la "M" en la frente) y "Blanca", gata blanca con la mitad de arriba de las orejas negra. Les pone el nombre flotante y los puntos de paseo (planta baja; los del patio se usan al huir). |
| `FICCTBuilder_Real.cs` | Lo que se rehizo con las fotos de la facultad: la **entrada** (pilares, caminito verde, bancas, lámparas), las **cajas**, el cartel de **Docentes**, los basureros y los materiales nuevos (granito, caoba, crema de los ascensores...). |
| `FICCTTextures.cs` | Genera las **texturas** (cerámica, pintura, concreto, madera, pasto, pavimento, metal, cortinas, tela...). |
| `FICCTVerify.cs` | Herramienta de prueba: comprueba que todas las personas tengan ruta al patio y saca capturas de zonas del edificio. |
| `FICCTStairCheck.cs`, `FICCTWalkTest.cs` | Pruebas de la escalera: una revisa choques con una cápsula y la otra la camina con el controlador real (sube y baja desde cada piso). |

---

## 3. ¿Dónde está implementado cada requerimiento del enunciado?

| Requerimiento | Dónde |
|---|---|
| **1. Ambiente de la FICCT** (edificio, aulas, laboratorio, escalera, patio, dos salidas) | `FICCTBuilder_Floors.cs` (pisos, aulas, laboratorios), `FICCTBuilder_Lobby.cs` (escalera principal, escalera de emergencia, señales), `FICCTBuilder_Scene.cs` (patio). Salidas: la principal y la de emergencia. |
| Colisiones coherentes y no salirse del escenario | Todas las piezas llevan collider; límites invisibles y reja en `BuildEnvironment`; si el jugador cae, vuelve a su sitio (`PlayerController.Update`). |
| **2. Más personas con NavMesh** (≥ 20, rutina, evacuación, variedad, una desorientada) | `FICCTBuilder_Scene.cs` (`BuildNpcs`: 29 personas) y `NpcAgent.cs` (rutina, evacuación, velocidades y reacciones distintas, rol `Disoriented`). |
| **3. Misiones** (≥ 3 atrapadas + 1 más, pantalla de resultados, reinicio) | Personas atrapadas: rol `Trapped` en `NpcAgent.cs`. Extra: `AlarmButton.cs` (pulsador) y `Door.cs` (cerrar la puerta del Aula 23). Resultados y reinicio: `GameManager.Finish` y `Hud.ShowResults`. |
| **4.1 Extintor** (raycast y partículas) | `ExtinguisherPickup.cs`, `PlayerController.Extinguisher`, `Fx.Spray`, `FireSpot.Spray` (pequeños sí, grandes no). |
| **4.2 Propagación del fuego y humo** (corrutinas; más daño de pie) | `FireManager.cs` (corrutina), `FireSpot.cs`, `SmokeSystem.cs`, `PlayerController.Smoke`. |
| **4.3 Ruta bloqueada** (NavMeshObstacle con carve) | `BlockedRoute.cs` y `FireSpot.cs` (los fuegos grandes también bloquean), `NpcAgent.RouteChanged` para recalcular. |
| **4.4 Señalización e iluminación de emergencia** (Shader Graph) | `Assets/Shaders/FICCT_Senal.shadergraph`, `ExitSign.cs`, `EmergencyLighting.cs`. |

---

## 4. Equivalencias con el simulacro del ingeniero

El ingeniero publicó su proyecto (dos salas y un patio) en https://github.com/kenjikv/simulador-evacuacion-unity. La lógica es la misma, aplicada al edificio de la FICCT (5 niveles, 29 personas, fuego que se propaga):

| Simulacro del video | En este proyecto | Notas |
|---|---|---|
| `GestorSimulacion` (Inicio, Normal, Emergencia, Éxito, Fracaso) | `GameManager.cs` | Mismos estados. Éxito y Fracaso están en `Terminado` (el título de resultados dice cuál). |
| `PulsadorAlarma` | `AlarmButton.cs` | Solo se puede pulsar en estado Normal. |
| `GestorObjetivos` | Misiones en `GameManager` y `Hud` | 4 misiones: alarma, cerrar la puerta, apagar el fuego con el extintor (se cumple sola al apagar todos los focos encendidos, en `FireSpot.Die`) y salvar personas. |
| `RegistroPenalizaciones` (100 puntos) | `GameManager.Penalize` | Mismos −20 por humo y −10 por lento; se agregó −10 si la alarma sonó sola. |
| `ZonaRiesgo` + `ExposicionJugador` (humo) | `SmokeSystem.cs` + `PlayerController.Smoke` | El humo es una capa por zonas que baja del techo; de pie se pierde vida más rápido. |
| `ZonaSegura` | `AssemblyPoint.cs` | El punto de encuentro del patio. |
| `BloqueoRuta` (humo y escombros) | `BlockedRoute.cs` | Escombros con NavMeshObstacle (carve), 25 s después de la alarma. |
| `ControladorIluminacion` | `EmergencyLighting.cs` | Sol más bajo, luces rojas que laten, Volume de posproceso con transición. |
| `EvacuadoSimple` (NavMesh, ruta cada 0,5 s) | `NpcAgent.cs` | Lo mismo, para 29 personas con distintos roles. |
| `SenalEstado` + `SG_Senal` (Shader Graph) | `ExitSign.cs` + `FICCT_Senal.shadergraph` | Los letreros de salida cambian entre normal, emergencia y bloqueada. |
| `Interactuable` / `InteractorJugador` / `Puerta` | `Interactable.cs` / `PlayerController.Interact` / `Door.cs` | Mismo contrato: texto, si se puede usar y qué pasa al pulsar E. |
| `LimiteEscenario` | Reja, límites invisibles y regreso al punto de inicio si el jugador cae | `PlayerController.Update`, `BuildEnvironment`. |
| Reloj de 60 s (ideal 30 s) | 330 s (ideal 150 s) | El edificio es mucho más grande y hay personas que rescatar. Se cambian en `GameManager`. |
