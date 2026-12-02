FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/CustomerService/CustomerService.csproj src/CustomerService/
RUN dotnet restore src/CustomerService/CustomerService.csproj
COPY src/ src/
RUN dotnet publish src/CustomerService/CustomerService.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
RUN mkdir /data && chown app:app /data
COPY --from=build /app .
USER app
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "CustomerService.dll"]
