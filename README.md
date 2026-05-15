# VR Navigator - CITIC/ECCI 🎓

Una plataforma de Realidad Virtual (VR) altamente optimizada, Data-Driven y procedural, construida para desplegarse autónomamente en **Meta Quest 3** y diseñada para el **Centro de Investigaciones en Tecnologías de la Información y Comunicación (CITIC)** de la Universidad de Costa Rica.

---

## 🏛️ Créditos y Autoría
* **Autor Principal:** Alexander Barquero Elizondo, Ph.D.
* **Laboratorio:** AURAxLab
* **Institución:** CITIC / Escuela de Ciencias de la Computación e Informática (ECCI), UCR.
* **Licencia:** MIT License

---

## 🚀 Características Principales

1. **Arquitectura Data-Driven (JSON)**: El contenido de la galería (imágenes, audios, textos, fechas y videos) **NUNCA** se quema en la escena de Unity. Todo se lee dinámicamente desde un manifiesto externo (`StreamingAssets/EventContent/gallery_manifest.json`), posibilitando a estudiantes e historiadores modificar toda la exhibición sin saber programar una línea de código.
2. **Construcción Procedural (`FinalGalleryBuilder`)**: En lugar de arrastrar paredes manualmente, un compilador en el editor lee el ancho, largo y color de acento de los salones y genera toda la arquitectura, zócalos, molduras e iluminación dinámicamente con cero margen de error métrico.
3. **Mobiliario *Asset Artisan***: Todos los props institucionales (basureros, bancas de madera, vitrinas con cristal URP, y lámparas) se esculpen proceduralmente mediante el combinamiento de primitivas matemáticas base gracias a nuestro potente generador. Esto permite reciclar *Draw Calls* mediante ***GPU Instancing*** (evitando usar millones de polígonos provenientes de descargas ajenas o de Blender).
4. **Audio "Ducking" Dinámico**: Los reproductores multimedia reaccionan al focus auditivo de la sala; bajan la música ambiental a nivel de susurro automáticamente cuando te acercas a ver un video o escuchar una voz.
5. **Comodidad Intensa (Comfort VR)**: Sistema robusto de *Tunneling Vignette* preventivo de cinetosis, y teletransportador parabólico para la navegación dentro de pasillos arquitectónicos. 

---

## 💻 Requisitos Técnicos

- **Motor:** Unity 6000.3.11f1 (Con componente Android Build Support)
- **Pipeline:** Universal Render Pipeline (URP - Lit Shaders)
- **SDKs:** 
  - Meta XR Core SDK (v85.0.0+)
  - XR Interaction Toolkit (v3.4.0)
- **Hardware Objetivo:** Meta Quest 3, Meta Quest 3S.

## 🗂 Estructura Clave del Proyecto

- `Assets/StreamingAssets/EventContent/`: El "Cerebro" de la galería. Aquí caen los textos (JSON), fotos (JPG/PNG), voces (OGG) y videos (MP4).
- `Assets/Scripts/Runtime/Data/`: Las clases serializables que mapean el JSON para Unity.
- `Assets/Scripts/Editor/`: Contiene la magia de `FinalGalleryBuilder.cs` y `AssetArtisanGenerator.cs`. Estos scripts no corren en los lentes Quest, corren **en la computadora del desarrollador** para inyectar modelos 3D antes de compilar.
- `Assets/Resources/Decorations/`: Albergue de los Prefabs procedimentales autogenerados de mobiliario.

## 📖 Instrucciones de Extensión
Revisar la **[📖 Guía Completa para Estudiantes](docs/STUDENT_GUIDE.html)** para obtener el tutorial comprensivo paso a paso: desde instalar Unity, personalizar contenido, compilar para Quest 3, hasta operar los anteojos en una demostración.
