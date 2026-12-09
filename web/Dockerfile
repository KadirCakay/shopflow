# Stage 1: build the static bundle with Node.
FROM node:22-alpine AS build
WORKDIR /app

# Copy the lockfile first so the dependency layer is cached until dependencies change.
COPY package.json package-lock.json ./
RUN npm ci

COPY . .
RUN npm run build

# Stage 2: serve the files with nginx; Node is not part of the final image.
FROM nginx:1.29-alpine AS final
COPY nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /app/dist /usr/share/nginx/html
EXPOSE 80
