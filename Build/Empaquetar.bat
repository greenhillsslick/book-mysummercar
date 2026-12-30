@echo off
setlocal EnableExtensions
chcp 65001 >nul
set "REPO=%~dp0.."
set "STAGE=%REPO%\Build\staging"

call "%~dp0Compilar.bat" /nopause
if not exist "%REPO%\Build\Books.dll" (
    echo [ERROR] No se genero Books.dll; no se puede empaquetar.
    pause
    exit /b 1
)

if exist "%STAGE%" rmdir /S /Q "%STAGE%"
mkdir "%STAGE%\Assets\Books"
copy /Y "%REPO%\Build\Books.dll" "%STAGE%\Books.dll" >nul
copy /Y "%REPO%\Mods\Assets\Books\*" "%STAGE%\Assets\Books\" >nul
copy /Y "%REPO%\README.md" "%STAGE%\README.md" >nul
copy /Y "%REPO%\LICENSE.md" "%STAGE%\LICENSE.md" >nul

powershell -NoProfile -Command "Compress-Archive -Force -Path '%STAGE%\*' -DestinationPath '%REPO%\Build\Books-1.0.0.zip'"
if errorlevel 1 (
    echo [ERROR] No se pudo crear el ZIP.
    pause
    exit /b 1
)

rmdir /S /Q "%STAGE%"
echo.
echo [OK] Paquete listo: Build\Books-1.0.0.zip
echo Descomprime el contenido en la carpeta Mods configurada en MSCLoader (por defecto Documents\MySummerCar\Mods)
pause
