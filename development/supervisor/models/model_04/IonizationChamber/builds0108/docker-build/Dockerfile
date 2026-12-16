FROM nginx:alpine

# Копируем конфигурацию
COPY nginx.conf /etc/nginx/nginx.conf

# Копируем билд в корневую директорию Nginx
# ВАЖНО: Убедись, что внутри папки build лежит index.html, а не еще одна вложенная папка
COPY bibi/ /usr/share/nginx/html/

# Открываем порт
EXPOSE 80

# Запускаем Nginx в foreground режиме
CMD ["nginx", "-g", "daemon off;"]
