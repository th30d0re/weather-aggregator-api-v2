# Weather Aggregator API Test Script
# Make sure the API is running before executing this script

$baseUrl = "https://localhost:7001"
$apiKey = "dev_api_key_12345"

Write-Host "Weather Aggregator API Test Script" -ForegroundColor Green
Write-Host "==================================" -ForegroundColor Green

# Test Health Check
Write-Host "`n1. Testing Health Check..." -ForegroundColor Yellow
try {
    $response = Invoke-RestMethod -Uri "$baseUrl/health" -Method Get
    Write-Host "Health Check: $($response.status)" -ForegroundColor Green
} catch {
    Write-Host "Health Check Failed: $($_.Exception.Message)" -ForegroundColor Red
}

# Test Get Available Providers
Write-Host "`n2. Testing Get Available Providers..." -ForegroundColor Yellow
try {
    $headers = @{
        "X-Api-Key" = $apiKey
        "Content-Type" = "application/json"
    }
    $response = Invoke-RestMethod -Uri "$baseUrl/api/weather/providers" -Method Get -Headers $headers
    Write-Host "Available Providers: $($response -join ', ')" -ForegroundColor Green
} catch {
    Write-Host "Get Providers Failed: $($_.Exception.Message)" -ForegroundColor Red
}

# Test Get Weather for London
Write-Host "`n3. Testing Get Weather for London..." -ForegroundColor Yellow
try {
    $headers = @{
        "X-Api-Key" = $apiKey
        "Content-Type" = "application/json"
    }
    $response = Invoke-RestMethod -Uri "$baseUrl/api/weather/London" -Method Get -Headers $headers
    Write-Host "Weather for London:" -ForegroundColor Green
    Write-Host "  Location: $($response.location)" -ForegroundColor White
    Write-Host "  Successful Providers: $($response.successfulProviders)/$($response.totalProviders)" -ForegroundColor White
    if ($response.aggregatedData) {
        Write-Host "  Aggregated Temperature: $($response.aggregatedData.temperatureCelsius)°C" -ForegroundColor White
        Write-Host "  Aggregated Conditions: $($response.aggregatedData.conditions)" -ForegroundColor White
    }
} catch {
    Write-Host "Get Weather Failed: $($_.Exception.Message)" -ForegroundColor Red
}

# Test Get Weather from Specific Provider
Write-Host "`n4. Testing Get Weather from OpenWeatherMap..." -ForegroundColor Yellow
try {
    $headers = @{
        "X-Api-Key" = $apiKey
        "Content-Type" = "application/json"
    }
    $response = Invoke-RestMethod -Uri "$baseUrl/api/weather/London/provider/OpenWeatherMap" -Method Get -Headers $headers
    Write-Host "OpenWeatherMap Data:" -ForegroundColor Green
    Write-Host "  Temperature: $($response.temperatureCelsius)°C" -ForegroundColor White
    Write-Host "  Humidity: $($response.humidityPercent)%" -ForegroundColor White
    Write-Host "  Conditions: $($response.conditions)" -ForegroundColor White
} catch {
    Write-Host "Get Provider Weather Failed: $($_.Exception.Message)" -ForegroundColor Red
}

# Test Clear Cache
Write-Host "`n5. Testing Clear Cache..." -ForegroundColor Yellow
try {
    $headers = @{
        "X-Api-Key" = $apiKey
        "Content-Type" = "application/json"
    }
    $response = Invoke-RestMethod -Uri "$baseUrl/api/weather/cache?location=London" -Method Delete -Headers $headers
    Write-Host "Cache Cleared: $($response.message)" -ForegroundColor Green
} catch {
    Write-Host "Clear Cache Failed: $($_.Exception.Message)" -ForegroundColor Red
}

# Test Invalid API Key
Write-Host "`n6. Testing Invalid API Key..." -ForegroundColor Yellow
try {
    $headers = @{
        "X-Api-Key" = "invalid_key"
        "Content-Type" = "application/json"
    }
    $response = Invoke-RestMethod -Uri "$baseUrl/api/weather/London" -Method Get -Headers $headers
} catch {
    if ($_.Exception.Response.StatusCode -eq 401) {
        Write-Host "Invalid API Key Test: PASSED (401 Unauthorized)" -ForegroundColor Green
    } else {
        Write-Host "Invalid API Key Test: FAILED - Unexpected response" -ForegroundColor Red
    }
}

Write-Host "`nTest Script Completed!" -ForegroundColor Green 