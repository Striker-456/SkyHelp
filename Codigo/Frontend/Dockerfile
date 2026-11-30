# Frontend de SkyHelp servido por nginx, que además reenvía /api al contenedor de la API.
FROM nginx:1.27-alpine

COPY nginx.conf /etc/nginx/conf.d/default.conf

# Solo lo que el navegador necesita (sin Dockerfile, README ni configuración).
COPY index.html /usr/share/nginx/html/
COPY css /usr/share/nginx/html/css
COPY js /usr/share/nginx/html/js
COPY assets /usr/share/nginx/html/assets

EXPOSE 80

HEALTHCHECK --interval=15s --timeout=5s --retries=5 \
  CMD wget -qO /dev/null http://127.0.0.1/ || exit 1
