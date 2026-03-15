FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /app

# 複製必要的 Nuget 與相依檔案
COPY Nuget.Config ./
COPY DonglePackage ./DonglePackage
COPY TryDongle.API/TryDongle.csproj ./
RUN dotnet restore --configfile Nuget.Config

COPY . ./
RUN dotnet publish -c Release -o out --self-contained false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

COPY --from=build /app/out ./

# 設定 Native Library 路徑
ENV LD_LIBRARY_PATH=/app:$LD_LIBRARY_PATH

EXPOSE 12300

ENTRYPOINT ["dotnet", "TryDongle.dll"]