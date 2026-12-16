#!/bin/bash

# Запускаем виртуальный дисплей
Xvfb :99 -screen 0 1920x1080x24 &
export DISPLAY=:99

# Запускаем Unity
/app/builds.x86_64 &

# Запускаем VNC сервер
x11vnc -display :99 -forever -nopw -listen 0.0.0.0 -rfbport 5900 &

# Запускаем noVNC (доступ через браузер)
websockify --web=/usr/share/novnc/ 6080 localhost:5900
