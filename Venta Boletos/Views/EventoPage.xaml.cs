using Venta_Boletos.Models;
using Venta_Boletos.Controllers;
namespace Venta_Boletos.Views;

public partial class EventoPage : ContentPage
{
    private readonly EstadiosController _estadiosCtrl;
    private readonly JuegosController _juegosCtrl;

    // 1. Agregamos el proveedor de servicios de MAUI
    private readonly IServiceProvider _serviceProvider;

    // 2. Solicitamos el IServiceProvider en el constructor
    public EventoPage(EstadiosController estadiosCtrl, JuegosController juegosCtrl, IServiceProvider serviceProvider)
    {
        InitializeComponent();
        _estadiosCtrl = estadiosCtrl;
        _juegosCtrl = juegosCtrl;
        _serviceProvider = serviceProvider; // Guardamos la referencia
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        var lista = await _estadiosCtrl.ObtenerTodos();
        lista.Insert(0, new Estadio { Id = "NUEVO", Nombre = "+ Agregar uno nuevo" });
        pickerEstadios.ItemsSource = lista;
    }

    private async void OnEstadioSelected(object sender, EventArgs e)
    {
        var seleccionado = (Estadio)pickerEstadios.SelectedItem;
        if (seleccionado != null && seleccionado.Id == "NUEVO")
        {
            pickerEstadios.SelectedIndex = -1;

            // 3. En lugar de usar "new", usamos el ServiceProvider para evitar el crash
            var pantallaNuevoEstadio = _serviceProvider.GetService<NuevoEstadioMapPage>();

            if (pantallaNuevoEstadio != null)
            {
                await Navigation.PushAsync(pantallaNuevoEstadio);
            }
        }
    }

    private async void OnGuardarEventoClicked(object sender, EventArgs e)
    {
        var estadioSeleccionado = (Estadio)pickerEstadios.SelectedItem;
        if (estadioSeleccionado == null || estadioSeleccionado.Id == "NUEVO") return;

        var juego = new Juego
        {
            EquipoLocal = txtLocal.Text,
            EquipoVisita = txtVisita.Text,
            BoletosTotales = int.Parse(txtBoletos.Text),
            Precio = double.Parse(txtPrecio.Text),
            FechaHora = dpFecha.Date.Add(tpHora.Time),
            EstadioId = estadioSeleccionado.Id,
            EstadioNombre = estadioSeleccionado.Nombre
        };

        await _juegosCtrl.Guardar(juego);
        await DisplayAlert("Éxito", "Juego Programado", "OK");

        // Un buen detalle de UX: Limpiar el formulario después de guardar
        txtLocal.Text = "";
        txtVisita.Text = "";
        txtBoletos.Text = "";
        txtPrecio.Text = "";
        pickerEstadios.SelectedIndex = -1;
    }
}