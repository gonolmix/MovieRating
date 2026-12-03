@echo off
cd /d %~dp0

echo Starting UserService...
start "UserService" cmd /k dotnet run --project "src\Services\UserService"

timeout /t 2 /nobreak >nul

echo Starting MovieService...
start "MovieService" cmd /k dotnet run --project "src\Services\MovieService"

timeout /t 2 /nobreak >nul

echo Starting ReviewService...
start "ReviewService" cmd /k dotnet run --project "src\Services\ReviewService"

timeout /t 2 /nobreak >nul

echo Starting Resolver...
start "Resolver" cmd /k dotnet run --project "src\Resolver"

timeout /t 3 /nobreak >nul

echo Starting Web...
start "Web" cmd /k dotnet run --project "src\Web"

echo Done.