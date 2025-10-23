#See https://aka.ms/containerfastmode to understand how Visual Studio uses this Dockerfile to build your images for faster debugging.

FROM mcr.microsoft.com/dotnet/aspnet:7.0 AS base
RUN apt-get update && apt-get install -y libgdiplus libc6-dev && ln -s /usr/lib/libgdiplus.so /usr/lib/gdiplus.dll
WORKDIR /app

FROM mcr.microsoft.com/dotnet/sdk:7.0 AS build
WORKDIR /src
COPY ["HumHum.Backend/HumHum.Backend.csproj", "HumHum.Backend/"]
RUN dotnet restore "HumHum.Backend/HumHum.Backend.csproj"
COPY . .
WORKDIR "/src/HumHum.Backend"
RUN dotnet build "HumHum.Backend.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "HumHum.Backend.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
#RUN apt-get update
#RUN apt-get -qq -y install bzip2
ENTRYPOINT ["dotnet", "HumHum.Backend.dll"]