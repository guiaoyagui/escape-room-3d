@echo off
rem Monta a cena, roda os testes PlayMode e gera o executavel do Escape Room 3D.
rem Feche o Unity Editor deste projeto antes de rodar.
setlocal
set UNITY="C:\Program Files\Unity\Hub\Editor\6000.6.3f1\Editor\Unity.exe"
cd /d "%~dp0.."
set PROJ=%CD%
if not exist Logs mkdir Logs
echo [1/3] Montando a cena...
start "" /wait %UNITY% -batchmode -quit -projectPath "%PROJ%" -executeMethod EscapeRoom.EditorTools.MontadorEscapeRoom.MontarEmLote -logFile "%PROJ%\Logs\escape_1_montar.log"
echo montar=%ERRORLEVEL%> "%PROJ%\Logs\escape_status.txt"
echo [2/3] Rodando testes PlayMode...
start "" /wait %UNITY% -batchmode -projectPath "%PROJ%" -runTests -testPlatform PlayMode -testResults "%PROJ%\Logs\escape_testes.xml" -logFile "%PROJ%\Logs\escape_2_testes.log"
echo testes=%ERRORLEVEL%>> "%PROJ%\Logs\escape_status.txt"
echo [3/3] Gerando executavel Windows...
start "" /wait %UNITY% -batchmode -quit -projectPath "%PROJ%" -buildTarget Win64 -buildWindows64Player "%PROJ%\Builds\EscapeRoom3D\EscapeRoom3D.exe" -logFile "%PROJ%\Logs\escape_3_build.log"
echo build=%ERRORLEVEL%>> "%PROJ%\Logs\escape_status.txt"
echo fim>> "%PROJ%\Logs\escape_status.txt"
type "%PROJ%\Logs\escape_status.txt"
echo Concluido. Veja os logs em Logs\escape_*.log
timeout /t 15
