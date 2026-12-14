@echo off
REM ============================================================
REM  Levanta TODO el sistema TiendaCliente al mismo tiempo:
REM    1) Web service REST (Python/Flask)  -> puerto 5000
REM    2) Servidor de sockets (Python)     -> puerto 6000
REM    3) Cliente C# (Avalonia)
REM  Se abre una ventana por cada parte. Cierra cada ventana
REM  (o presiona Ctrl+C en ella) para detener esa parte.
REM ============================================================

cd /d "%~dp0"

echo [1/3] Iniciando web service REST (puerto 5000)...
start "Tienda - REST" cmd /k "cd /d %~dp0ServidorPython && python servidor_rest.py"

echo [2/3] Iniciando servidor de sockets (puerto 6000)...
start "Tienda - Sockets" cmd /k "cd /d %~dp0ServidorPython && python servidor_socket.py"

echo Esperando 3 segundos a que arranque el backend...
timeout /t 3 /nobreak >nul

echo [3/3] Iniciando cliente C# (Avalonia)...
start "Tienda - Cliente" cmd /k "cd /d %~dp0 && dotnet run"

echo.
echo Listo: se abrieron 3 ventanas (REST, Sockets y Cliente).
