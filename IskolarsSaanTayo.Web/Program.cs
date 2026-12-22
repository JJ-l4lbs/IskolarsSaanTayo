using IskolarsSaanTayo.Web;
using IskolarsSaanTayo.Web.Services.Admin;
using IskolarsSaanTayo.Web.Services.Auth;
using IskolarsSaanTayo.Web.Services.Map;
using IskolarsSaanTayo.Web.Services.Places;
using IskolarsSaanTayo.Web.Services.Profile;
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

GoogleMapsOptions googleMapsOptions = new()
{
    ApiKey = builder.Configuration["GoogleMaps:ApiKey"] ?? string.Empty,
    MapId = builder.Configuration["GoogleMaps:MapId"] ?? string.Empty
};

builder.Services.AddSingleton(googleMapsOptions);
builder.Services.AddScoped<IAdminPlaceService, SupabaseAdminPlaceService>();
builder.Services.AddScoped<IPlaceService, SupabasePlaceService>();
builder.Services.AddScoped<IProfileService, SupabaseProfileService>();
builder.Services.AddScoped<IRatingService, SupabaseRatingService>();
builder.Services.AddScoped<ISavedPlaceService, SupabaseSavedPlaceService>();
builder.Services.AddScoped<ISessionStorage, BrowserSessionStorage>();
builder.Services.AddScoped<ISupabaseAuthService, SupabaseAuthService>();
builder.Services.AddScoped<IToastService, ToastService>();
builder.Services.AddScoped<SupabaseAuthStateProvider>();
builder.Services.AddScoped<AuthenticationStateProvider>(sp => sp.GetRequiredService<SupabaseAuthStateProvider>());
builder.Services.AddAuthorizationCore();

await builder.Build().RunAsync();
