@echo off
setlocal EnableExtensions
chcp 65001 >nul

REM ============================================================
REM  Books (My Summer Car) - compilador e instalador en Windows
REM  Ejecuta este archivo con doble clic desde la carpeta Build\
REM ============================================================

set "REPO=%~dp0.."
set "MSC=C:\Program Files (x86)\Steam\steamapps\common\My Summer Car"
if not defined BOOKS_MODSDIR set "BOOKS_MODSDIR=%USERPROFILE%\Documents\MySummerCar\Mods"
set "MODSDIR=%BOOKS_MODSDIR%"

if not exist "%MSC%\mysummercar.exe" (
    echo [ERROR] No se encontro My Summer Car en "%MSC%".
    echo Edita la variable MSC de este archivo con la ruta de tu instalacion.
    goto :fin
)

set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
    echo [ERROR] No se encontro csc.exe de .NET Framework 4.x.
    goto :fin
)

set "MANAGED=%MSC%\mysummercar_Data\Managed"
set "MSCL=%MODSDIR%\MSCLoader.dll"
if not exist "%MSCL%" set "MSCL=%MSC%\Mods\MSCLoader.dll"
set "SHOP=%MODSDIR%\ModsShop.dll"
if not exist "%SHOP%" set "SHOP=%MSC%\Mods\ModsShop.dll"

if not exist "%MSCL%" (
    echo [ERROR] No se encontro MSCLoader.dll. Instala MSCLoader 1.4.2 o superior.
    goto :fin
)
if not exist "%SHOP%" (
    echo [ERROR] No se encontro ModsShop.dll. Instala Mods Shop / USS.
    goto :fin
)
if not exist "%MANAGED%\mscorlib.dll" (
    echo [ERROR] No se encontro mscorlib.dll en "%MANAGED%".
    goto :fin
)
if not exist "%MANAGED%\System.dll" (
    echo [ERROR] No se encontro System.dll en "%MANAGED%".
    goto :fin
)
if not exist "%MANAGED%\System.Core.dll" (
    echo [ERROR] No se encontro System.Core.dll en "%MANAGED%".
    goto :fin
)
if not exist "%MANAGED%\PlayMaker.dll" (
    echo [ERROR] No se encontro PlayMaker.dll en "%MANAGED%".
    goto :fin
)
if not exist "%MANAGED%\cInput.dll" (
    echo [ERROR] No se encontro cInput.dll en "%MANAGED%".
    goto :fin
)

echo Compilando Books.dll con las referencias Unity .NET 3.5 del juego...
"%CSC%" /nologo /target:library /platform:anycpu /optimize+ /nostdlib ^
  /out:"%REPO%\Build\Books.dll" ^
  /r:"%MANAGED%\mscorlib.dll" ^
  /r:"%MANAGED%\System.dll" ^
  /r:"%MANAGED%\System.Core.dll" ^
  /r:"%MANAGED%\UnityEngine.dll" ^
  /r:"%MANAGED%\Assembly-CSharp.dll" ^
  /r:"%MANAGED%\PlayMaker.dll" ^
  /r:"%MANAGED%\cInput.dll" ^
  /r:"%MSCL%" ^
  /r:"%SHOP%" ^
  "%REPO%\Source\*.cs" "%REPO%\Source\Properties\AssemblyInfo.cs"

if errorlevel 1 (
    echo [ERROR] La compilacion fallo.
    goto :fin
)

echo Instalando en "%MODSDIR%"...
if not exist "%MODSDIR%\Assets\Books" mkdir "%MODSDIR%\Assets\Books"
copy /Y "%REPO%\Build\Books.dll" "%MODSDIR%\Books.dll" >nul
copy /Y "%REPO%\Mods\Assets\Books\*" "%MODSDIR%\Assets\Books\" >nul

echo.
echo [OK] Books.dll y pdfium.dll instalados.
echo Abre My Summer Car, activa "Books" en MSCLoader y carga una partida.
echo Consulta README.md para las instrucciones de uso.

:fin
echo.
if /I not "%~1"=="/nopause" pause
