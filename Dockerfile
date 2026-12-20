# React app
FROM node:22-alpine AS client
WORKDIR /client
COPY src/seatbooking.client/package.json src/seatbooking.client/package-lock.json ./
RUN npm ci
COPY src/seatbooking.client/ ./
RUN npm run build

# API
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY src/SeatBooking.Domain/SeatBooking.Domain.csproj SeatBooking.Domain/
COPY src/SeatBooking.Application/SeatBooking.Application.csproj SeatBooking.Application/
COPY src/SeatBooking.Infrastructure/SeatBooking.Infrastructure.csproj SeatBooking.Infrastructure/
COPY src/SeatBooking.Server/SeatBooking.Server.csproj SeatBooking.Server/
RUN dotnet restore SeatBooking.Server/SeatBooking.Server.csproj -p:SkipClientBuild=true
COPY src/SeatBooking.Domain/ SeatBooking.Domain/
COPY src/SeatBooking.Application/ SeatBooking.Application/
COPY src/SeatBooking.Infrastructure/ SeatBooking.Infrastructure/
COPY src/SeatBooking.Server/ SeatBooking.Server/
RUN dotnet publish SeatBooking.Server/SeatBooking.Server.csproj -c Release -o /app --no-restore -p:SkipClientBuild=true

FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app ./
COPY --from=client /client/dist ./wwwroot

RUN mkdir -p uploads emails && chown -R app:app uploads emails
USER app

ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "SeatBooking.Server.dll"]
