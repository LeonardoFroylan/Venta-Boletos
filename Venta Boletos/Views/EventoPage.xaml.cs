using Venta_Boletos.Models;
using Venta_Boletos.Controllers;
using System;
using Microsoft.Maui.Controls;
using Microsoft.Extensions.DependencyInjection;

namespace Venta_Boletos.Views;

public partial class EventoPage : ContentPage
{
    private readonly EstadiosController _estadiosCtrl;
    private readonly JuegosController _juegosCtrl;
    private readonly IServiceProvider _serviceProvider;

    public EventoPage(EstadiosController estadiosCtrl, JuegosController juegosCtrl, IServiceProvider serviceProvider)
    {
        InitializeComponent();
        _estadiosCtrl = estadiosCtrl;
        _juegosCtrl = juegosCtrl;
        _serviceProvider = serviceProvider;
        pickerEstadio.SelectedIndexChanged += OnEstadioSelected;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        var lista = await _estadiosCtrl.ObtenerTodos();
        lista.Insert(0, new Estadio { Id = "NUEVO", Nombre = "+ Agregar uno nuevo" });
        pickerEstadio.ItemsSource = lista;
    }

    private async void OnEstadioSelected(object sender, EventArgs e)
    {
        var seleccionado = pickerEstadio.SelectedItem as Estadio;
        if (seleccionado != null && seleccionado.Id == "NUEVO")
        {
            pickerEstadio.SelectedIndex = -1;
            var pantallaNuevoEstadio = _serviceProvider.GetService<NuevoEstadioMapPage>();
            if (pantallaNuevoEstadio != null) await Navigation.PushAsync(pantallaNuevoEstadio);
        }
    }

    private async void OnGuardarEventoClicked(object sender, EventArgs e)
    {
        var estadioSeleccionado = pickerEstadio.SelectedItem as Estadio;

        // Validaciones estrictas
        if (estadioSeleccionado == null || estadioSeleccionado.Id == "NUEVO") { await DisplayAlert("Error", "Seleccione un estadio válido.", "OK"); return; }
        if (string.IsNullOrEmpty(txtEquipoLocal.Text?.Trim()) || string.IsNullOrEmpty(txtEquipoVisita.Text?.Trim())) { await DisplayAlert("Error", "Ingrese los nombres de ambos equipos.", "OK"); return; }
        if (!int.TryParse(txtBoletos.Text, out int boletos) || boletos <= 0) { await DisplayAlert("Error", "Boletaje inválido.", "OK"); return; }
        if (!double.TryParse(txtPrecio.Text, out double precio) || precio < 0) { await DisplayAlert("Error", "Precio inválido.", "OK"); return; }

        var juego = new Juego
        {
            EquipoLocal = txtEquipoLocal.Text.Trim(),
            EquipoVisita = txtEquipoVisita.Text.Trim(),
            BoletosTotales = boletos,
            Precio = precio,
            FechaHora = dateFecha.Date.Add(timeHora.Time),
            EstadioId = estadioSeleccionado.Id,
            EstadioNombre = estadioSeleccionado.Nombre,
            EsActivo = true // Por defecto inicia activo
        };

        await _juegosCtrl.Guardar(juego);
        await DisplayAlert("Éxito", "Juego programado correctamente.", "OK");

        txtEquipoLocal.Text = "";
        txtEquipoVisita.Text = "";
        txtBoletos.Text = "";
        txtPrecio.Text = "";
        pickerEstadio.SelectedIndex = -1;
    }
}