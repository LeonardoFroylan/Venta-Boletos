using Microsoft.Maui.Controls.PlatformConfiguration.AndroidSpecific; // Necesario para apagar el Swipe
using TabbedPage = Microsoft.Maui.Controls.TabbedPage;

namespace Venta_Boletos.Views;

public partial class MainTabbedPage : TabbedPage
{
    public MainTabbedPage(EventoPage eventoPage, VentaPage ventaPage, MapsPage mapsPage)
    {
        InitializeComponent();

        eventoPage.Title = "Eventos";
        ventaPage.Title = "Boletos";
        mapsPage.Title = "Ubicaciones";

        Children.Add(eventoPage);
        Children.Add(ventaPage);
        Children.Add(mapsPage);

        // Activamos el escuchador que detecta cuando el usuario cambia de pestaña
        this.CurrentPageChanged += OnTabChanged;
    }

    private void OnTabChanged(object? sender, EventArgs e)
    {
        // Evaluamos en qué pantalla estamos parados actualmente
        if (this.CurrentPage is MapsPage)
        {
            // Si es el mapa, apagamos el Swipe de Android para poder movernos por Sinaloa
            this.On<Microsoft.Maui.Controls.PlatformConfiguration.Android>().SetIsSwipePagingEnabled(false);
        }
        else
        {
            // Si es Eventos o Boletos, encendemos el Swipe
            this.On<Microsoft.Maui.Controls.PlatformConfiguration.Android>().SetIsSwipePagingEnabled(true);
        }
    }
}