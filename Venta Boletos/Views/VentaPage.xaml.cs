using Venta_Boletos.Models;
using Venta_Boletos.Controllers;
namespace Venta_Boletos.Views;

public partial class VentaPage : ContentPage
{
    private readonly JuegosController _juegosCtrl;
    private readonly VentasController _ventasCtrl;
    private Juego _juegoSeleccionado;

    public VentaPage(JuegosController juegosCtrl, VentasController ventasCtrl)
    {
        InitializeComponent();
        _juegosCtrl = juegosCtrl;
        _ventasCtrl = ventasCtrl;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        pickerJuegos.ItemsSource = await _juegosCtrl.ObtenerActivos();
    }

    private async void OnJuegoSelected(object sender, EventArgs e)
    {
        _juegoSeleccionado = (Juego)pickerJuegos.SelectedItem;
        if (_juegoSeleccionado == null) return;

        var diferencia = _juegoSeleccionado.FechaHora - DateTime.Now;
        if (diferencia.TotalDays < 2)
        {
            frmAlertaFecha.IsVisible = true;
            btnVender.IsEnabled = false;
        }
        else
        {
            frmAlertaFecha.IsVisible = false;
            btnVender.IsEnabled = true;
        }

        int vendidos = await _ventasCtrl.TotalBoletosVendidos(_juegoSeleccionado.Id);
        lblDisponibles.Text = (_juegoSeleccionado.BoletosTotales - vendidos).ToString();
        lblRecaudado.Text = (await _ventasCtrl.TotalRecaudado(_juegoSeleccionado.Id)).ToString("C");
    }

    private async void OnProcesarVentaClicked(object sender, EventArgs e)
    {
        if (_juegoSeleccionado == null) return;

        var venta = new VentaBoleto
        {
            JuegoId = _juegoSeleccionado.Id,
            Cantidad = int.Parse(txtCantidad.Text),
            TotalPagado = int.Parse(txtCantidad.Text) * (decimal)_juegoSeleccionado.Precio,
            ClienteTelefono = txtTelefono.Text,
            FechaVenta = DateTime.Now
        };

        await _ventasCtrl.Procesar(venta);
        await DisplayAlert("Éxito", "Venta Registrada", "OK");
        OnJuegoSelected(null, null);
    }

    private async void OnDesactivarEventoClicked(object sender, EventArgs e)
    {
        if (_juegoSeleccionado == null) return;
        await _juegosCtrl.Desactivar(_juegoSeleccionado.Id);
        await DisplayAlert("Info", "Juego retirado de cartelera", "OK");
        OnAppearing();
    }
}