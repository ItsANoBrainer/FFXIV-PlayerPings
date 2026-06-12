FROM node:24-alpine3.23

LABEL name="PlayerPingsServer"
LABEL description="WSServer for networking pings between players and the server from FFXIV-PlayerPings Dalamud plugin."
LABEL version="1.0.0"
LABEL author="ItsANoBrainer"
LABEL maintainer="ItsANoBrainer"

WORKDIR /src
COPY /src/package*.json ./
RUN npm install
COPY ./src ./

CMD [ "npm", "run", "prod" ]