using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.AspNetCore.Components.Authorization;
using AuthManagement;
using AuthManagement.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// Configure logging for better diagnostics
builder.Logging.SetMinimumLevel(LogLevel.Information);
builder.Logging.AddFilter("AuthManagement.Services", LogLevel.Debug);

// Register authentication services first
builder.Services.AddAuthorizationCore();
builder.Services.AddScoped<JwtAuthenticationStateProvider>();
builder.Services.AddScoped<AuthenticationStateProvider>(sp =>
    sp.GetRequiredService<JwtAuthenticationStateProvider>());

// Register the authentication message handler
builder.Services.AddScoped<AuthenticationMessageHandler>();

// Configure HttpClient for Blazor WebAssembly
// Note: In WASM, HttpClient uses BrowserHttpHandler which doesn't support
// many HttpClientHandler properties like MaxConnectionsPerServer
builder.Services.AddScoped(sp =>
{
    var handler = sp.GetRequiredService<AuthenticationMessageHandler>();
    handler.InnerHandler = new HttpClientHandler();
    
    var httpClient = new HttpClient(handler)
    {
        BaseAddress = new Uri("https://localhost:1850"), // Ocelot gateway
        Timeout = TimeSpan.FromSeconds(30)
    };
    
    // Configure default request headers for better performance
    httpClient.DefaultRequestHeaders.Add("Accept", "application/json");
    httpClient.DefaultRequestHeaders.Add("User-Agent", "AuthManagement-Blazor/1.0");
    
    return httpClient;
});

// Register MudBlazor Services
//builder.Services.AddMudServices();

// Register RBAC Service
builder.Services.AddScoped<RBACService>();

// Register Permission Service for page-level permission checking
builder.Services.AddScoped<PermissionService>();

// Register Menu Service for dynamic menu generation
builder.Services.AddScoped<MenuService>();

// Register Navigation Service for hierarchical TreeView menu
builder.Services.AddScoped<NavigationService>();

// Register Bootstrap UI Services
builder.Services.AddScoped<ToastService>();
builder.Services.AddScoped<BootstrapDialogService>();
// Register SweetAlert Service for confirmations and toasts
builder.Services.AddScoped<SweetAlertService>();

var host = builder.Build();

// Preload critical services to improve startup performance
var serviceProvider = host.Services;
using (var scope = serviceProvider.CreateScope())
{
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    logger.LogInformation("Application starting - Blazor WebAssembly Auth Management System");
    
    // Services will be lazy-loaded on first use
    // This avoids blocking startup while still allowing efficient initialization
}

await host.RunAsync();
