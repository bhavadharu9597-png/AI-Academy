#!/bin/sh
set -eu
cd "$(dirname "$0")"
umask 077
if [ ! -f .env ];then
 for key in DB_PASS JWT_KEY RUNNER_KEY;do echo "$key=$(openssl rand -hex 32)";done >.env
fi
docker pull python:3.12-alpine
docker compose up --build --wait --wait-timeout 240
echo 'Open http://localhost:8080'
