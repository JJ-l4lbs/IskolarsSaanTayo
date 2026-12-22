using IskolarsSaanTayo.Web;
using IskolarsSaanTayo.Web.Services.Auth;
using IskolarsSaanTayo.Web.Services.UI;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });

SupabaseOptions supabaseOptions = new()
{
    Url = builder.Configuration["Supabase:Url"] ?? string.Empty,
    AnonKey = builder.Configuration["Supabase:AnonKey"] ?? string.Empty
};

builder.Services.AddSingleton(supabaseOptions);
builder.Services.AddScoped<ISessionStorage, BrowserSessionStorage>();
builder.Services.AddScoped<ISupabaseAuthService, SupabaseAuthService>();
builder.Services.AddScoped<IToastService, ToastService>();
builder.Services.AddScoped<SupabaseAuthStateProvider>();
builder.Services.AddScoped<AuthenticationStateProvider>(sp => sp.GetRequiredService<SupabaseAuthStateProvider>());
builder.Services.AddAuthorizationCore();

await builder.Build().RunAsync();
