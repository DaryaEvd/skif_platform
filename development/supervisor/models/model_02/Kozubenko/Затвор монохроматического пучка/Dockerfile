FROM ubuntu:22.04

ENV DEBIAN_FRONTEND=noninteractive

# Устанавливаем Xvfb (виртуальный дисплей), noVNC (доступ через браузер), Unity зависимости
RUN apt-get update && apt-get install -y \
    xvfb \
    x11vnc \
    novnc \
    websockify \
    libgl1-mesa-glx \
    libglib2.0-0 \
    && rm -rf /var/lib/apt/lists/*

# Копируем Unity билд (standalone, не WebGL)
COPY /0729/ /app/
RUN chmod +x /app/builds.x86_64

# Скрипт запуска
COPY start.sh /start.sh
RUN chmod +x /start.sh

EXPOSE 6080

CMD ["/start.sh"]
