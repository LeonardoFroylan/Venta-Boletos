using Venta_Boletos.Controllers;
using Mapsui.Tiling;
using Mapsui.UI.Maui;
using System;

namespace Venta_Boletos.Views;


public partial class NuevoEstadioMapPage : ContentPage
{
    private readonly EstadiosController _estadiosCtrl;
    private double _lat, _lon;

    public NuevoEstadioMapPage(EstadiosController estadiosCtrl)
    {
        InitializeComponent();
        _estadiosCtrl = estadiosCtrl;

        mapaNuevo.Map = new Mapsui.Map();
        mapaNuevo.Map.Layers.Add(OpenStreetMap.CreateTileLayer());
        mapaNuevo.MapClicked += OnMapClicked;
        OnAppearing();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        mapaNuevo.Pins.Clear();

        // Cargamos los estadios de la base de datos para verlos mientras trabajamos
        var existentes = await _estadiosCtrl.ObtenerTodos();
        foreach (var est in existentes)
        {
            mapaNuevo.Pins.Add(new Pin(mapaNuevo)
            {
                Label = est.Nombre,
                Position = new Position(est.Latitud, est.Longitud),
                Color = Colors.Blue, // Los existentes en azul
                Type = PinType.Pin
            });
        }
    }

    private void OnMapClicked(object? sender, Mapsui.UI.Maui.MapClickedEventArgs e)
    {
        mapaNuevo.Pins.Clear();

        var posicion = e.Point;

        var nuevoPin = new Mapsui.UI.Maui.Pin(mapaNuevo)
        {
            Label = "Nueva Sede",
            Position = posicion,
            Type = Mapsui.UI.Maui.PinType.Pin
        };

        mapaNuevo.Pins.Add(nuevoPin);

        _lat = posicion.Latitude;
        _lon = posicion.Longitude;

        lblLat.Text = _lat.ToString("F6");
        lblLon.Text = _lon.ToString("F6");
        cardCrear.IsVisible = true;
    }

    private async void OnGuardarClicked(object sender, EventArgs e)
    {
        string? nombre = txtNombreEstadio.Text?.Trim();
        if (string.IsNullOrEmpty(nombre)) return;

        var resultado = await _estadiosCtrl.Guardar(nombre, _lat, _lon);

        if (resultado.Exito)
        {
            await DisplayAlert("Éxito", resultado.Mensaje, "OK");
            await Navigation.PopAsync();
        }
        else
        {
            await DisplayAlert("Error", resultado.Mensaje, "OK");
        }
    }

    private void OnCancelarClicked(object sender, EventArgs e)
    {
        cardCrear.IsVisible = false;
        mapaNuevo.Pins.Clear();
        txtNombreEstadio.Text = "";
    }
}