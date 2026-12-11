@echo off
setlocal
rem This file lives in <game>\mods\SpireDuelAIBridge\. Resolve the game root
rem from its own location so Steam library/install paths do not matter.
for %%I in ("%~dp0..\..") do set "GAME_DIR=%%~fI"
if not exist "%GAME_DIR%\SlayTheSpire2.exe" (
    echo Could not find SlayTheSpire2.exe beside this mod installation.
    echo Expected: ^<game^>\mods\SpireDuelAIBridge\Run-SpireDuel-AI.cmd
    pause
    exit /b 1
)
cd /d "%GAME_DIR%" || exit /b 1
echo 2868840> steam_appid.txt
start "SpireDuel Host" "SlayTheSpire2.exe" -fastmp host_standard
timeout /t 3 /nobreak >nul
start "SpireDuel AI" /d "%GAME_DIR%" cmd /c "set SPIRE_DUEL_AI_CLIENT=1&& set SPIRE_ADVISOR_LOCAL_MULTIPLAYER_AI=1&& SlayTheSpire2.exe -fastmp join -clientId 1000"
echo Choose the AI character and PvP team manually once. The AI then plays its map, rewards, events and combat turns.
echo Close both games, then press any key to remove steam_appid.txt.
pause >nul
del steam_appid.txt 2>nul
