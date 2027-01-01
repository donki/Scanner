# Changelog — sOC Scanner

## 2027.1.1.0 — Francés, italiano y portugués de Brasil

**Español**

- **La aplicación está en cinco idiomas** (General §7): a español e inglés se suman francés, italiano y
  portugués de Brasil, también en la guía, las novedades y el aviso legal. La primera vez se usa el
  idioma de Windows si es uno de los cinco (cualquier portugués lleva al de Brasil); si no, inglés.
- El selector enseña los cinco, cada uno con su bandera y su nombre en su idioma.
- Pruebas: las cinco tablas con las mismas claves y los mismos huecos, la detección y el selector.

**English**

- **The app speaks five languages** (General §7): French, Italian and Brazilian Portuguese join Spanish
  and English, also in the guide, the release notes and the legal notice. The first time, the Windows
  language is used if it is one of the five (any Portuguese leads to Brazilian); otherwise, English.
- The selector shows all five, each with its flag and its name in its own language.
- Tests: the five tables with the same keys and placeholders, the detection and the selector.

**Français**

- **L'application parle cinq langues** : le français, l'italien et le portugais du Brésil s'ajoutent à
  l'espagnol et à l'anglais, y compris dans le guide, les nouveautés et les mentions légales. La
  première fois, la langue de Windows est utilisée si elle en fait partie ; sinon, l'anglais.
- Le sélecteur affiche les cinq langues, chacune avec son drapeau et son nom.

**Italiano**

- **L'applicazione parla cinque lingue**: francese, italiano e portoghese brasiliano si aggiungono a
  spagnolo e inglese, anche nella guida, nelle novità e nell'avviso legale. La prima volta si usa la
  lingua di Windows se è una delle cinque; altrimenti, l'inglese.
- Il selettore mostra le cinque lingue, ognuna con la sua bandiera e il suo nome.

**Português (Brasil)**

- **O aplicativo fala cinco idiomas**: francês, italiano e português do Brasil se juntam ao espanhol e
  ao inglês, também no guia, nas novidades e no aviso legal. Na primeira vez é usado o idioma do
  Windows, se for um dos cinco; senão, o inglês.
- O seletor mostra os cinco idiomas, cada um com sua bandeira e seu nome.

## 2026.12.6.0 — Letra grande de Windows

**Español**

- **Con la letra grande de Windows nada se corta** (General §6.5). WPF no hace caso de «Tamaño del
  texto» de Windows; ahora cada ventana y cada desplegable se amplía con ese factor y la ventana crece
  lo mismo sin salirse de la pantalla. Al 150 % la ventana principal no cabe de alto: el panel de la
  izquierda (con la serie, el más largo) se desplaza y los mandos de abajo siguen enteros. El tamaño
  de la ventana se guarda sin la ampliación, para que no crezca en cada arranque.
- Pruebas: de lógica de la ampliación y de que el panel de la serie se desplaza, y una prueba de
  interfaz que pone la letra al 150 % (con el cerrojo del escritorio y devolviéndola siempre como
  estaba), recorre la serie, la calidad y «Acerca de» y guarda capturas.

**English**

- **With Windows' larger text nothing is cut off** (General §6.5). WPF ignores Windows' «Text size»;
  now every window and drop-down is scaled by that factor and the window grows the same without
  leaving the screen. At 150 % the main window does not fit vertically: the left panel (with the
  batch settings, the longest) scrolls and the bottom controls stay whole. The window size is saved
  without the scaling, so it does not grow on every start.
- Tests: scaling logic and the batch panel scrolling, plus a UI test that sets text to 150 % (with
  the desktop lock, always restoring it), goes through batch mode, quality and About, and saves
  screenshots.

## Sin versión nueva (2026-12-06) — Cobertura con la medida común

**Español**

- Solo pruebas: `tools\cobertura.ps1` mide la cobertura de toda la app con el script común
  `Mobile/Shared/cobertura-app.py` (General §8.6: solo código ejecutable). 125 pruebas, todas en
  verde; **84,6 %** sin las de integración. La cifra anterior (90,5 %) se midió con las de integración,
  que usan el escáner y la cámara de verdad, y con otra cuenta: no se han quitado pruebas.

**English**

- Tests only: `tools\cobertura.ps1` measures whole-app coverage with the shared script
  `Mobile/Shared/cobertura-app.py` (General §8.6: executable code only). 125 tests, all green;
  **84.6 %** without the integration tests (the previous 90.5 % included them, with real scanner and
  camera, and another count).

## 2026.12.4.0 — PDF con contraseña

**Español**

- **Al guardar en PDF pregunta si lo quieres proteger con contraseña.** Se escribe dos veces, con el
  ojo para verla; el PDF va cifrado con AES de 256 bits (el cifrado estándar de PDF 2.0) y cualquier
  lector la pide al abrirlo. «Sin contraseña» lo guarda como siempre. Comprobado con un lector de PDF
  externo: la contraseña buena lo abre y la mala no.

**English**

- **Saving as PDF asks whether to protect it with a password.** It is typed twice, with the eye to
  show it; the PDF is encrypted with 256-bit AES (the standard PDF 2.0 encryption) and any reader asks
  for it when opening. «No password» saves it as before. Checked with an external PDF reader: the right
  password opens it and a wrong one does not.

## 2026.11.1.1 — Microsoft Store

**Español**

- **Microsoft Store**: paquete MSIX (`tools\empaquetar-msix.ps1`, declara la cámara) con imágenes y
  fichas en `store/microsoft` (`tools\generar-icono.ps1` y `tools\capturas-store.py`).

**English**

- **Microsoft Store**: MSIX package (`tools\empaquetar-msix.ps1`, declares the webcam) with images and
  listings in `store/microsoft` (`tools\generar-icono.ps1` and `tools\capturas-store.py`).

## 2026.10.22.0 — Guardar lo escaneado con escáneres de verdad · Saving scans from real scanners

**Español**

- **Arreglo: no se podía guardar** (PDF, ni en serie ni una a una) lo escaneado con una impresora multifunción por USB:
  salía «The calling thread cannot access this object because a different thread owns it». La hoja
  llegaba de un fichero y se quedaba atada al hilo que la leyó; ahora se copia al leerla y se guarda
  sin problema en cualquier formato.
- Las opciones que el escáner no admite ya no se le piden (brillo, contraste, zona y resolución se
  ajustan a sus límites; el recorte automático y la doble cara solo si los tiene) y el registro dice
  cuál ha rechazado, en vez de solo «El parámetro no es correcto».

**English**

- **Fix: scans could not be saved** (PDF, in series or one by one) with a multifunction printer over USB: «The
  calling thread cannot access this object because a different thread owns it». The page came from a
  file and stayed tied to the thread that read it; now it is copied when read and saves in any format.
- Options the scanner does not support are no longer requested (brightness, contrast, area and
  resolution are kept within its limits; auto-cropping and duplex only if it has them), and the log says
  which one it rejected instead of just «The parameter is incorrect».

## 2026.10.21.0 — Primera versión · First version

**Español**

- **Escanear con un solo botón** (o Intro) con cualquier escáner que reconozca Windows —por USB o por
  red, del cristal o del alimentador— o con una cámara, con vista en directo.
- **Calidades a un clic** (texto en blanco y negro, documento en gris, documento en color, foto) o a
  medida: resolución, color, tamaño de la hoja, brillo, contraste y calidad JPEG, ajustadas a lo que
  admite cada dispositivo y diciéndolo cuando no llega.
- **Una a una**: vista previa, girar, ordenar y quitar hojas, y guardar en PDF (todas las hojas en un
  fichero), TIFF, JPG, PNG o BMP.
- **En serie**: cada hoja se guarda sola nada más escanearla, en la carpeta y el formato fijados, con
  prefijo, número correlativo y sufijo; nunca se pisa un fichero.
- PDF escrito por la propia aplicación: una página por hoja del tamaño real; el blanco y negro, en 1
  bit sin pérdida.
- Cobertura de toda la aplicación: 90,5 % (113 pruebas, 2 de ellas con hardware real) y 9 pruebas de
  interfaz.

**English**

- **Scan with a single button** (or Enter) with any scanner Windows recognises —USB or network, glass
  or feeder— or with a camera, with a live view.
- **One-click qualities** (black-and-white text, grey document, colour document, photo) or your own:
  resolution, colour, page size, brightness, contrast and JPEG quality, adjusted to what each device
  can do and saying so when it cannot.
- **One at a time**: preview, rotate, reorder and remove pages, and save as PDF (all pages in one
  file), TIFF, JPG, PNG or BMP.
- **Batch**: each sheet is saved on its own as soon as it is scanned, to the folder and format you set,
  with a prefix, a sequential number and a suffix; an existing file is never overwritten.
- PDF written by the app itself: one page per sheet at its real size; black and white in lossless 1 bit.
- Whole-app coverage: 90.5 % (113 tests, 2 of them with real hardware) and 9 UI tests.
