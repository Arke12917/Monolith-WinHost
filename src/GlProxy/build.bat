@echo off
rem Builds the GL proxy (opengl32.dll) into runtime\ next to BBWinHost.exe. Needs Visual Studio 2022 with the C++ workload (ml64 + cl).
rem Intermediate files go to %TEMP% so the source folder stays clean; the output is the only file that is kept.
call "C:\Program Files\Microsoft Visual Studio\2022\Community\VC\Auxiliary\Build\vcvars64.bat" >nul 2>&1
set OBJ=%TEMP%\glproxy_build
if not exist "%OBJ%" mkdir "%OBJ%"
cd /d "%~dp0"
ml64 /nologo /c /Fo"%OBJ%\thunks.obj" thunks.asm || exit /b 1
cl /nologo /LD /O2 /W3 /Fo"%OBJ%/" glproxy.c "%OBJ%\thunks.obj" /link /DEF:glproxy.def /IMPLIB:"%OBJ%\glproxy.lib" /OUT:..\..\runtime\opengl32.dll || exit /b 1
del "%OBJ%\glproxy.exp" 2>nul
