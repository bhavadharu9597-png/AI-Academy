@echo off
cd /d "%~dp0"
docker info >nul 2>&1 || (echo Start Docker Desktop with Linux containers first. & pause & exit /b 1)
if not exist .env powershell -NoProfile -Command "$r=[Security.Cryptography.RandomNumberGenerator]::Create(); @('DB_PASS','JWT_KEY','RUNNER_KEY') | ForEach-Object { $b=New-Object byte[] 32; $r.GetBytes($b); $_+'='+([BitConverter]::ToString($b)).Replace('-','') } | Set-Content -Encoding ASCII .env"
if not exist .env goto failed
docker pull python:3.12-alpine || goto failed
docker compose up --build --wait --wait-timeout 240 || goto failed
start "" http://localhost:8081
exit /b 0
:failed
echo Startup failed. Check the messages above.
docker compose logs --tail=30
pause
exit /b 1
