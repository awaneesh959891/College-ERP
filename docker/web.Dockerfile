FROM node:24-alpine AS build
WORKDIR /app

COPY web/college-erp-web/package*.json ./
RUN npm ci

COPY web/college-erp-web/ ./
RUN npm run build

FROM nginx:1.27-alpine AS runtime
COPY docker/nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /app/dist/college-erp-web/browser /usr/share/nginx/html

EXPOSE 8080
CMD ["nginx", "-g", "daemon off;"]
