# 🚁 DronExpress

**DronExpress** es un videojuego en 3D en el que manejas un **dron de reparto** que vuela sobre la ciudad real de **Cáceres**.
Tu trabajo es recoger paquetes en el almacén y llevárselos a los clientes **antes de que se acabe la batería**.

Proyecto de la asignatura **Imagen Digital** · Universidad de Extremadura · Curso 2026-27.

---

## 🎮 Cómo se juega

1. **Recoge un paquete** en el almacén (la columna **azul**).
2. **Vuela** por la ciudad siguiendo la flecha.
3. **Entrégalo** en la casa del cliente (la columna **verde**). El cliente lo celebra y ganas monedas.
4. Al terminar cada ronda, entras en el **taller** y gastas las monedas en mejorar el dron.

Hay **3 rondas**, cada una en un barrio distinto de Cáceres:

| Ronda | Barrio |
|---|---|
| 1 | Casco Antiguo |
| 2 | Campus Universitario |
| 3 | La Cruz |

**Pierdes** si te quedas sin batería, si chocas muy fuerte o si te sales del mapa.
**Ganas** si completas las entregas de las tres rondas.

Antes de empezar puedes elegir:
- **La dificultad:** Fácil, Normal o Difícil.
- **La empresa para la que repartes:** Amazon, comida a domicilio o correo postal.

---

## ⌨️ Controles

| Tecla | Qué hace |
|---|---|
| **W / S** | Avanzar / retroceder |
| **A / D** | Girar el dron |
| **Espacio / Shift** | Subir / bajar |
| **Ratón** | Mover la cámara |
| **E** | Coger un paquete |
| **Q** | Soltar el paquete |
| **Esc** | Pausa (desde aquí puedes rendirte) |

> 💡 La batería se recarga sola si vuelves al almacén.

---

## ▶️ Cómo abrir el juego

**Necesitas:**
- **Unity 6000.0.85f2** (Unity 6), instalado desde Unity Hub.
- **Conexión a internet:** la ciudad de Cáceres se descarga mientras juegas.
- **Git LFS**, para descargar bien los modelos y sonidos.

**Pasos:**
1. Descarga el proyecto: `git clone https://github.com/Daviiiidmtp/DronExpress.git`
2. Ábrelo con **Unity Hub → Añadir → Proyecto desde disco**.
3. En Unity, en el menú de arriba, pulsa **DronExpress → Jugar desde el Menu**.
4. Pulsa **Jugar**, elige dificultad y empresa, y dale a **¡A repartir!**

---

## 🛠️ Con qué está hecho

| Herramienta | Para qué la usamos |
|---|---|
| **Unity 6** y **C#** | El motor del juego y la programación |
| **Cesium for Unity** | La ciudad real de Cáceres en 3D (Google Photorealistic 3D Tiles) |
| **Mixamo** | Los clientes animados que celebran la entrega |
| **Unity Asset Store** | El dron, las cajas y otros objetos |
| **Kenney** | Efectos de sonido (licencia libre CC0) |
| **GitHub** | Guardar el proyecto y trabajar los tres a la vez |

Todo lo que hemos hecho nosotros está en la carpeta `Assets/_DronExpress`.

---

## 👥 Equipo

| Persona | Se encargó de |
|---|---|
| **David Muñoz Torrero Pérez** | Menús, interfaz, sonido y organización del equipo |
| **Jose Nogales Gallardo** | Los mapas de Cáceres, el almacén, los puntos de entrega y los clientes |
| **José Antonio Ramos Barragán** | El vuelo del dron, la cámara, los paquetes y la jugabilidad |

