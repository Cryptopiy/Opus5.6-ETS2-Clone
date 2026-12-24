@echo off
setlocal
cd /d "%~dp0"
if not exist vendor\claude mkdir vendor\claude
set "TEMP=%CD%\tmp"
set "TMP=%TEMP%"
if not exist tmp\claude mkdir tmp\claude
where cl.exe >nul || (echo Run from an x64 Visual Studio developer prompt. & exit /b 1)
if not defined NODE_HEADERS set "NODE_HEADERS=%LOCALAPPDATA%\node-gyp\Cache\24.20.0"
if not exist "%NODE_HEADERS%\x64\node.lib" (echo Set NODE_HEADERS to the Node 24.20.0 SDK directory. & exit /b 1)
cl /nologo /std:c++20 /EHsc /O2 /MT /LD /I"%NODE_HEADERS%\include\node" src\platform.cpp /Fo:tmp\claude\ /link "%NODE_HEADERS%\x64\node.lib" /OUT:vendor\claude\platform.node /IMPLIB:tmp\claude\platform.lib
if errorlevel 1 exit /b 1
cl /nologo /std:c++20 /EHsc /O2 /MT src\start.cpp /Fo:tmp\claude\ /link user32.lib /SUBSYSTEM:WINDOWS /OUT:vendor\claude\Nordspur.exe
