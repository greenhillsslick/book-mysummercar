# Books — Libros legibles para My Summer Car (MSCLoader)

Mod en español que añade **libros físicos legibles** al juego. Cada libro empieza **en blanco**; al interactuar se abre un **selector de archivos dentro del juego** para elegir un PDF del PC. A partir de ese momento, **ese libro queda vinculado de forma permanente a ese único PDF** y solo podrá leerse con él. Los PDF **no se abren en un programa externo**: se renderizan en el visor integrado del mod, dentro de My Summer Car.

## Descargar la versión para probar

Larelease pública está en **GitHub Releases**:

- https://github.com/greenhillsslick/book-mysummercar/releases/latest

Descarga **`Books-1.0.0.zip`** y extrae su contenido dentro de la carpeta **Mods** que tengas configurada en MSCLoader. El ZIP ya incluye **`Books.dll` compilada**, `pdfium.dll` y la documentación; no necesitas compilar nada para probarlo.

> El DLL se compiló contra la API de **MSCLoader 1.4.2** y con referencias de **.NET Framework 4.0**. Todavía debe probarse en tu instalación del juego. Si usas una versión distinta del loader o del juego, puedes recompilar con la opción manual de abajo.

## Contenido del mod

| Ubicación | Cantidad | Detalle |
|---|---|---|
| Casa de los padres (Kesselinperä, mientras están en Tenerife) | **2 libros** | En la zona de la mesa/cocina de la casa de los padres |
| Cárcel | **1 libro** | Dentro de la celda, hijo del objeto `JAIL` (aparece al cumplir condena) |
| **Mods Shop / USS** (junto al edificio de inspección) | **Comprables** | Artículo «Libro en blanco», comprable varias veces, precio ajustable (35 MK por defecto) |

Cada libro comprado es independiente: se escribe una sola vez con el PDF que elijas y queda fijado a él.

## Requisitos

- **My Summer Car** en **64 bits** (la `pdfium.dll` incluida es x64).
- **MSCLoader 1.4.2 o superior**.
- **Mods Shop (USS, de piotrulos)** instalado para poder comprar libros. Si no está instalado, los 3 libros fijos siguen funcionando.
- **Visual C++ Redistributable x64** de Microsoft para PDFium.

## Instalación del ZIP de Release

1. Instala MSCLoader y, si quieres comprar libros, Mods Shop / USS.
2. Descarga `Books-1.0.0.zip` desde la sección **Releases** del repositorio.
3. Extrae el ZIP dentro de la carpeta **Mods** configurada en MSCLoader.
   - En MSCLoader 1.4.2, la carpeta por defecto suele ser `%USERPROFILE%\Documents\MySummerCar\Mods` (sin espacio en `MySummerCar`).
   - Si configuraste otra carpeta de mods (por ejemplo la carpeta del juego), usa esa.
4. La estructura debe quedar así:

```
Mods\
├── Books.dll
└── Assets\
    └── Books\
        ├── pdfium.dll
        └── LICENSE-pdfium.txt
```

5. Inicia el juego, entra en **MSCLoader → Mods**, activa **Books (Libros legibles)** y carga o recarga la partida.

## Compilación manual (opcional)

Desde un símbolo del sistema en la raíz del repositorio, ajustando las rutas a tu instalación:

```bat
set "MSC=C:\Program Files (x86)\Steam\steamapps\common\My Summer Car"
set "MODS=%USERPROFILE%\Documents\MySummerCar\Mods"
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:library /platform:anycpu /optimize+ ^
  /out:"Build\Books.dll" ^
  /r:"%MSC%\mysummercar_Data\Managed\UnityEngine.dll" ^
  /r:"%MSC%\mysummercar_Data\Managed\Assembly-CSharp.dll" ^
  /r:"%MODS%\MSCLoader.dll" ^
  /r:"%MODS%\ModsShop.dll" ^
  /r:System.dll /r:System.Core.dll ^
  Source\*.cs Source\Properties\AssemblyInfo.cs
```

También puedes usar los scripts de Windows:

- `Build\Compilar.bat`: compila con el `csc.exe` de .NET Framework y copia el resultado a la carpeta de mods. Puedes definir la variable de entorno `BOOKS_MODSDIR` si tu carpeta de mods está en otra ruta.
- `Build\Empaquetar.bat`: compila y genera `Build\Books-1.0.0.zip` con la estructura instalable.

## Cómo usar los libros

1. Acércate a un libro y apunta con el ratón hasta que aparezca el texto de interacción en pantalla.
2. Pulsa la tecla de **Usar** (`F` por defecto, configurable en `cInput`).
3. **Libro en blanco:** se abre el selector de PDF dentro del juego.
   - Puedes navegar por unidades y carpetas, escribir una ruta completa (`C:\...\libro.pdf`), o pulsar **Selector de Windows** para usar el cuadro de diálogo nativo.
   - Selecciona un `.pdf` y pulsa **Escribir libro**.
   - El mod **copia** el PDF a `<Mods>\Config\Books\BooksData\<id>.pdf` y fija el libro a esa copia. **No borres ni muevas esa carpeta**: es donde el libro guarda su contenido.
   - **No existe opción para cambiar el PDF de un libro ya escrito.**
4. **Libro ya escrito:** se abre directamente el visor PDF integrado.
   - `←` / `→` (o `A` / `D`): página anterior / siguiente.
   - `+` / `-` o `Ctrl` + rueda del ratón: zoom.
   - Botón **Ajustar**: vuelve al zoom inicial.
   - `Esc` o **Cerrar**: sale del visor y devuelve el control al juego.
   - Mientras el selector o el visor están abiertos, el juego se pausa y el ratón queda libre.

## Ajustes (MSCLoader → Mod Settings → Books)

- **Vender libros en Mods Shop (USS):** activa/desactiva la venta (activado por defecto).
- **Precio de cada libro en Mods Shop:** 1–500 MK (35 MK por defecto).
- **Posiciones de los libros:** tres campos `x,y,z` (casa libro 1, casa libro 2, cárcel) por si en tu versión del juego o con otros mods un libro aparece dentro de un mueble o en el suelo. Déjalos vacíos para la detección automática de mesas/superficies.
- Pulsa **F5** durante la partida para imprimir en la consola de MSCLoader la posición actual del jugador y poder copiarla a los ajustes.
- **Guardar y reiniciar** en la parte inferior de los ajustes.

Los libros, su título, el PDF asignado y su posición se guardan en **`BooksSave.json`**. Con MSCLoader 1.4.2 el archivo suele estar en `<Mods>\Config\Mod Settings\Books\BooksSave.json`, porque el loader usa esa carpeta para los archivos de guardado de cada mod.

## Solución de problemas

- **«No se pudo cargar pdfium.dll» / no se puede leer el PDF:** comprueba que `Mods\Assets\Books\pdfium.dll` existe, que el juego se ejecuta en 64 bits y que tienes instalado el *Visual C++ Redistributable x64* de Microsoft. El selector de PDF seguirá funcionando para asignar libros, pero el visor necesita PDFium.
- **El mod no carga / error al cargar el ensamblado:** comprueba que usas **MSCLoader 1.4.2 o superior** y que `Books.dll` está en la raíz de la carpeta de mods. Si tu versión del loader es distinta, recompila con los DLL reales de tu instalación.
- **No aparecen libros a la venta en Mods Shop:** asegúrate de tener instalado **Mods Shop / USS**, de que la tienda esté abierta (lunes a sábado, cerrada domingos) y de que la opción de venta esté activada.
- **Un libro aparece en el suelo o dentro de un mueble:** usa los campos de posición de los ajustes (y `F5` para orientarte). La detección automática busca mesas y superficies horizontales cerca de la ubicación aproximada.
- **El libro de la cárcel no se ve:** la cárcel solo está disponible mientras cumples condena (`PC JAIL` en la consola de juegos/cheats sirve para probarlo).
- **El PDF no abre:** solo se admiten `.pdf` sin contraseña; PDFium devuelve un error en la consola si el archivo está cifrado o dañado.

## Licencias y aviso

- Código del mod: **MIT** (ver `LICENSE.md`).
- `pdfium.dll`: **PDFium BSD-3-Clause** y licencias de terceros incluidas (ver `Mods\Assets\Books\LICENSE-pdfium.txt`), procedente del paquete `pypdfium2` (win_amd64).
- **Aviso conforme a las normas de MSCLoader:** este código ha sido generado con asistencia de inteligencia artificial y se declara expresamente en `Source\Properties\AssemblyInfo.cs` (`AssemblyTrademark`) y en la descripción del mod.
