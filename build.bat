@echo off
echo Setting environment variables...
set "PATH=C:\Program Files\Microsoft Visual Studio\2022\Community\VC\Tools\MSVC\14.44.35207\bin\Hostx64\x64;%PATH%"
set "LIB=C:\Program Files\Microsoft Visual Studio\2022\Community\VC\Tools\MSVC\14.44.35207\lib\x64"
set "INCLUDE=C:\Program Files\Microsoft Visual Studio\2022\Community\VC\Tools\MSVC\14.44.35207\include"
echo.
echo PATH set to: %PATH%
echo LIB set to: %LIB%
echo INCLUDE set to: %INCLUDE%
echo.
echo Building project...
cd /d "C:\Users\Ashim\Desktop\FluxCorp"
dotnet publish -r win-x64 -c Release --self-contained
echo.
echo Build complete!
pause