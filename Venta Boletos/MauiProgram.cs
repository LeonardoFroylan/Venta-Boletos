using Microsoft.Extensions.Logging;
using Venta_Boletos.Services;
using Venta_Boletos.Controllers;
using Venta_Boletos.Views;
using SkiaSharp.Views.Maui.Controls.Hosting;

namespace Venta_Boletos
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .UseSkiaSharp()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                });

            // 1. Servicio de Base de Datos (Singleton = 1 sola conexión para toda la app)
            builder.Services.AddSingleton<MongoService>();

            // 2. Controladores (Transient = se crea una instancia nueva cuando se necesita)
            builder.Services.AddTransient<EstadiosController>();
            builder.Services.AddTransient<JuegosController>();
            builder.Services.AddTransient<VentasController>();

            // 3. Vistas / Pantallas (Transient = se inyectan los controladores al abrirlas)
            builder.Services.AddTransient<EventoPage>();
            builder.Services.AddTransient<VentaPage>();
            builder.Services.AddTransient<MapsPage>();
            builder.Services.AddTransient<NuevoEstadioMapPage>();

            builder.Services.AddTransient<MainTabbedPage>();

#if DEBUG
            builder.Logging.AddDebug();
#endif

            return builder.Build();
        }
    }
}
