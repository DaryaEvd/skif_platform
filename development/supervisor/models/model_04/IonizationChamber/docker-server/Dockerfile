FROM nginx:alpine

COPY nginx.conf /etc/nginx/nginx.conf
COPY build/ /usr/share/nginx/html/

# ДОБАВЬ ЭТУ СТРОКУ: даем права на чтение всем файлам в папке билда
RUN chmod -R 755 /usr/share/nginx/html/

EXPOSE 80
CMD ["nginx", "-g", "daemon off;"]
