using System;
using Venta_Boletos.Controllers;
using Venta_Boletos.Models;
using Microsoft.Maui.Controls;
using System.Threading.Tasks;


namespace Venta_Boletos.Views;

public partial class VentaPage : ContentPage
{
    private readonly JuegosController _juegosCtrl;
    private readonly VentasController _ventasCtrl;
    private Juego? _juegoActual;
    private int _boletosDisponibles;

    public VentaPage(JuegosController juegosCtrl, VentasController ventasCtrl)
    {
        InitializeComponent();
        _juegosCtrl = juegosCtrl;
        _ventasCtrl = ventasCtrl;
    }
    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        LimpiarFormulario();
        panelControlVentas.IsVisible = false;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await CargarJuegosActivos();
    }

    private async Task CargarJuegosActivos()
    {
        pickerJuegos.ItemsSource = await _juegosCtrl.ObtenerActivos();
        panelControlVentas.IsVisible = false;
        LimpiarFormulario();
    }

    // Evento al seleccionar un juego en el Picker
    private async void OnJuegoSeleccionado(object sender, EventArgs e)
    {
        _juegoActual = pickerJuegos.SelectedItem as Juego;
        if (_juegoActual == null)
        {
            panelControlVentas.IsVisible = false;
            return;
        }

        int vendidos = await _ventasCtrl.TotalBoletosVendidos(_juegoActual.Id);
        decimal recaudado = await _ventasCtrl.TotalRecaudado(_juegoActual.Id);
        _boletosDisponibles = _juegoActual.BoletosTotales - vendidos;

        lblBoletosAsignados.Text = _juegoActual.BoletosTotales.ToString();
        lblBoletosDisponibles.Text = _boletosDisponibles.ToString();
        lblTotalRecaudado.Text = recaudado.ToString("C");

        panelControlVentas.IsVisible = true;
        txtCantidadBoletos.Text = "";
        lblTotalPagar.Text = "$0.00";
    }

    // Cálculo dinámico del total a pagar
    private void OnCantidadChanged(object sender, TextChangedEventArgs e)
    {
        if (_juegoActual != null && int.TryParse(e.NewTextValue, out int cantidad))
        {
            lblTotalPagar.Text = (cantidad * (decimal)_juegoActual.Precio).ToString("C");
        }
        else
        {
            lblTotalPagar.Text = "$0.00";
        }
    }

    // BOTÓN 1: Guardar Venta
    private async void OnGuardarVentaClicked(object sender, EventArgs e)
    {
        if (_juegoActual == null) return;

        string comprador = txtNombreCliente.Text?.Trim() ?? "";
        string telefono = txtTelefonoCliente.Text?.Trim() ?? "";

        // Validaciones estrictas
        if (string.IsNullOrEmpty(comprador)) { await DisplayAlert("Error", "Ingrese el nombre del cliente.", "OK"); return; }
        if (telefono.Length != 10 || !long.TryParse(telefono, out _)) { await DisplayAlert("Error", "El teléfono debe tener 10 dígitos numéricos.", "OK"); return; }
        if (!int.TryParse(txtCantidadBoletos.Text, out int cantidad) || cantidad <= 0) { await DisplayAlert("Error", "Cantidad de boletos inválida.", "OK"); return; }
        if (cantidad > _boletosDisponibles) { await DisplayAlert("Error", $"Solo quedan {_boletosDisponibles} boletos disponibles.", "OK"); return; }

        var nuevaVenta = new VentaBoleto
        {
            JuegoId = _juegoActual.Id,
            Cantidad = cantidad,
            TotalPagado = cantidad * (decimal)_juegoActual.Precio,
            NombreCliente = comprador,
            TelefonoCliente = telefono,
            FechaVenta = DateTime.Now
        };

        await _ventasCtrl.RegistrarVenta(nuevaVenta);
        await DisplayAlert("Éxito", "Venta registrada exitosamente.", "OK");

        // Refrescar estado
        OnJuegoSeleccionado(null, EventArgs.Empty);
        LimpiarFormulario();
    }

    // BOTÓN 2: Inactivar (Cancelar Evento)
    private async void OnInactivarEventoClicked(object sender, EventArgs e)
    {
        if (_juegoActual == null) return;

        bool confirma = await DisplayAlert("Cancelar Evento", "¿Desea inactivar este evento? Las ventas previas se conservarán.", "Sí, inactivar", "No");
        if (confirma)
        {
            _juegoActual.EsActivo = false;
            await _juegosCtrl.Actualizar(_juegoActual);
            await DisplayAlert("Éxito", "El evento ha sido cancelado (inactivo).", "OK");
            await CargarJuegosActivos();
        }
    }

    // BOTÓN 3: Eliminar Evento (Destrucción total)
    private async void OnEliminarEventoClicked(object sender, EventArgs e)
    {
        if (_juegoActual == null) return;

        bool confirma = await DisplayAlert("PELIGRO: Eliminar Evento", $"¿Está absolutamente seguro de eliminar {_juegoActual.EquipoLocal} VS {_juegoActual.EquipoVisita}? Esta acción borrará el juego de la base de datos.", "ELIMINAR", "CANCELAR");
        if (confirma)
        {
            await _juegosCtrl.Eliminar(_juegoActual.Id);
            await DisplayAlert("Éxito", "El evento fue eliminado del sistema.", "OK");
            await CargarJuegosActivos();
        }
    }

    private void LimpiarFormulario()
    {
        txtNombreCliente.Text = "";
        txtTelefonoCliente.Text = "";
        txtCantidadBoletos.Text = "";
        pickerJuegos.SelectedIndex = -1;
        pickerJuegos.SelectedItem = null;
        _juegoActual = null;
    }
}