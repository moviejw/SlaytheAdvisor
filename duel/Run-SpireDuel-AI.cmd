@echo off
setlocal
set "GAME_DIR=C:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2"
cd /d "%GAME_DIR%" || exit /b 1
echo 2868840> steam_appid.txt
start "SpireDuel Host" "SlayTheSpire2.exe" -fastmp host_standard
timeout /t 3 /nobreak >nul
start "SpireDuel AI" /d "%GAME_DIR%" cmd /c "set SPIRE_DUEL_AI_CLIENT=1&& set SPIRE_ADVISOR_LOCAL_MULTIPLAYER_AI=1&& SlayTheSpire2.exe -fastmp join -clientId 1000"
echo Choose the AI character and PvP team manually once. The AI then plays its map, rewards, events and combat turns.
echo Close both games, then press any key to remove steam_appid.txt.
pause >nul
del steam_appid.txt 2>nul
