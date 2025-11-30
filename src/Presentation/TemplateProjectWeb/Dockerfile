FROM node:20 AS base

WORKDIR /usr/src/app
COPY package*.json ./
RUN npm install
RUN npm install -g @angular/cli@20
COPY . .

EXPOSE 4200

ENV CHOKIDAR_USEPOLLING=true

CMD ["npm", "run", "start", "--", "--host=0.0.0.0", "--port=4200"]
