using DriveNow.Components;
using DriveNow.Services;
using DriveNow.Services.Auth;
using Microsoft.AspNetCore.Components.Authorization;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// All API services share the same base URL and timeout (see appsettings.json).
var apiBaseUrl = builder.Configuration["Api:BaseUrl"] ?? "http://localhost:5200/api/";
void ConfigureApiClient(HttpClient client)
{
    client.BaseAddress = new Uri(apiBaseUrl);
    client.Timeout = TimeSpan.FromSeconds(15);
}

builder.Services.AddScoped<AppState>();

// Authentication: the API checks the password and issues a token, which a custom
// provider keeps in encrypted session storage.
builder.Services.AddAuthorizationCore();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddScoped<DriveNowAuthStateProvider>();
builder.Services.AddScoped<AuthenticationStateProvider>(sp => sp.GetRequiredService<DriveNowAuthStateProvider>());

builder.Services.AddHttpClient<AuthService>(ConfigureApiClient);
builder.Services.AddHttpClient<CarService>(ConfigureApiClient);
builder.Services.AddHttpClient<BookingService>(ConfigureApiClient);
builder.Services.AddHttpClient<LocationService>(ConfigureApiClient);

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
