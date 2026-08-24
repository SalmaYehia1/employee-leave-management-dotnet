# Stage 1: Build the application using the heavy .NET SDK
#for compiling c# code {sdk}
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /app

# Copy all project files into the container's workspace
COPY . .

# Publish the API project to an output folder
#compiling and no need for debugging in production {Release}
RUN dotnet publish src/app1/app1.csproj -c Release -o /out

# Stage 2: Create a lightweight runtime image for production
#then after compiling i actually dont need sdk i need runtime only {aspnet}
FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /out .

# Expose port 8080 so the container can receive traffic
EXPOSE 8080

# Command to run your API when the container starts
ENTRYPOINT ["dotnet", "app1.dll"]