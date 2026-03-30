# 🎒 Guía para Estudiantes: Modificando la Galería CITIC

¡Hola, Estudiante de la UCR! 👋
Si estás leyendo esto, es porque heredas el proyecto o te han asignado añadir la nueva información histórica del CITIC a la galería de Realidad Virtual.

El **Dr. Alexander Barquero** (AURAxLab) diseñó este proyecto con una arquitectura de datos muy específica: **Tú no tienes que programar NADA en C# para cambiar las fotos, los videos o el texto del museo.**

La galería entera se lee automáticamente a partir de archivos de tu computadora. Si deseas actualizar los años, las exposiciones o los audios, solo tienes que seguir estos 4 pasos:

---

## PASO 1: Inyectar tus Archivos Multimedia (Imágenes, Audios, Videos)

Todo el contenido visual y auditivo descansa dentro de una misma carpeta del proyecto llamada **StreamingAssets**.
Ve a la siguiente ruta usando tu Explorador de Windows o el Project View de Unity:
📁 `Assets / StreamingAssets / EventContent /`

*   **Tus Imágenes:** Copia aquí las fotografías en formato `.jpg` o `.png`. (Ejemplo: `foto_estudiantes_2026.png`).
*   **Tus Videos:** Si un muro tiene un video, arrastra el video en formato `.mp4` a esta misma carpeta.
*   **Locuciones / Voiceovers:** Si grabaste a alguien leyendo el texto, pon los audios obligatoriamente en formato `.ogg` y mételos dentro de la subcarpeta especial: 
    📁 `Assets / StreamingAssets / EventContent / voiceovers /`

> **🚨 REGLA DE ORO:** Jamás uses nombres con espacios o tildes para estos archivos. Usa minúsculas y guiones bajos (ej: `nuevo_proyecto_ia.jpg`).

---

## PASO 2: Editar el Archivo Cerebro (El JSON)

El museo no puede adivinar de qué tratan las imágenes. Tú tienes que crearle el rótulo dictando en qué sala va y por qué.
En esa misma carpeta `EventContent`, abre el archivo **`gallery_manifest.json`** usando Visual Studio Code o el Bloc de Notas.

Ese archivo tiene dos listas principales: `"halls"` (las salas) y `"events"` (los cuadros).
Ve hasta el fondo del archivo para agregar un nuevo evento, y copia la estructura de uno existente. Debe lucir exactamente así:

```json
        {
            "eventId": "tu_id_unico_sin_espacios",
            "title": "El Título que Saldrá en Grande en VR",
            "dateDisplay": "2026",
            "year": 2026,
            "description": "Texto largo que se lee al acercarse al cuadro. Ponga aquí toda la historia.",
            "summary": "Resumen de cuarenta palabras.",
            "mediaType": "photo",                 // "photo", "video" o "illustration"
            "imagePath": "tu_imagen.jpg",         //  <- De aquí jala tu imagen (visto en Paso 1)
            "videoPath": "tu_video.mp4",          //  <- Déjalo vacío "" si no lleva video
            "videoAutoplay": false,
            "videoLoop": true,
            "voiceoverPath": "voz_narrador.ogg",  //  <- De aquí jala tu locución
            "hallId": "impacto_proyeccion",       //  <- A qué cuarto pertenece
            "positionIndex": 3,                   //  <- Posición a lo largo del pasillo (0, 1, 2...)
            "wallSide": 1,                        //  <- Dónde se guinda: 0 = Izquierda, 1 = Derecha
            "tags": ["historia", "ucr"],
            "imageCredit": "Tu Nombre"
        }
```
*Si tienes un error de comas `,` o corchetes `}` rotos en el Json, Unity no cargará el museo.* Revisa la sintaxis.

---

## PASO 3: (Opcional) Re-Construir la Arquitectura de la Sala

Dado que tú quizás añadiste más cuadros (y por tanto la sala ahora necesita ser más grande), tienes que decirle al motor maestro que expanda las paredes y mueva los basureros.

1. Abre Unity. Arriba, en la barra del menú principal (junto a File, Edit, Assets), ubica el menú **`VR Navigator`**.
2. Dale a **`CITIC Gallery -> Construir Galería Final Perfecta`** (o el botón que despliega la construcción mágica).

En un abrir y cerrar de ojos, ¡Unity borrará tu sala vieja, calculará matemáticamente los metros, volverá a poner el piso, la iluminación, la moldura en el techo, los postes y los pedestales!

> **¿Borraste una banca sin querer?** Tranquilo. En el mismo menú superior ve a **`VR Navigator -> 🎨 Art Artisan -> Generar Props Básicos`**. Eso restaura todos nuestros assets institucionales al disco duro.

---

## PASO 4: Prueba y Construcción Final a las Gafas (APK)

**Probar en PC:**
Literalmente solo dale botón al botón PLAY (`▶️`) arriba al centro en Unity. 
Con tu teclado y ratón, muévete usando WASD. Al acercarte a tu nuevo cuadro, verás que carga instantáneamente desde el JSON.

**Mandar al Meta Quest 3:**
1. Conecta tus Quests por cable USB a la computadora. Asegúrate que en Meta Quest App tengas activo el modo Desarrollador o el Android Debugging (ADB).
2. Ve a `File -> Build And Run`.
3. Dale un nombre `ElMuseo.apk` y espera a que el compilador termine. Al terminar, la aplicación se lanzará mágicamente dentro del casco, lista para ser jugada.

🚀 **¡Y listo! Ya sabes cómo funciona por dentro. Nunca cambies el código fuente a menos que sepas qué estás haciendo con el C# y el patrón de Singleton/Static Generation.**
