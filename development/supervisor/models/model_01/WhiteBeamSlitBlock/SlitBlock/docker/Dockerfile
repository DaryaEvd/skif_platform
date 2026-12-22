FROM nginx:alpine

# Копируем конфиг
COPY nginx.conf /etc/nginx/nginx.conf

# Копируем ВСЮ структуру папки build_data в корень веб-сервера
# Это сохранит папку Build внутри контейнера
COPY build_data/ /usr/share/nginx/html/

# Исправляем права доступа для всех файлов и папок
RUN chmod -R 755 /usr/share/nginx/html/

EXPOSE 80
CMD ["nginx", "-g", "daemon off;"]
