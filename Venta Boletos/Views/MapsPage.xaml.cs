using Venta_Boletos.Controllers;
using Venta_Boletos.Models;
using Mapsui.Projections;
using Mapsui.Tiling;
using Mapsui.UI.Maui;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace Venta_Boletos.Views;

public partial class MapsPage : ContentPage
{
    private readonly EstadiosController _estadiosCtrl;
    private readonly JuegosController _juegosCtrl;
    private readonly VentasController _ventasCtrl;
    private bool _isGpsActive = false;
    private Pin? _userLocationPin;

    public MapsPage(EstadiosController estadiosCtrl, JuegosController juegosCtrl, VentasController ventasCtrl)
    {
        InitializeComponent();
        _estadiosCtrl = estadiosCtrl;
        _juegosCtrl = juegosCtrl;
        _ventasCtrl = ventasCtrl;

        mapaView.Map = new Mapsui.Map();
        mapaView.Map.Layers.Add(OpenStreetMap.CreateTileLayer());
        mapaView.PinClicked += OnPinEstadioClicked;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await CargarEstadiosConEventos();
    }

    private async Task CargarEstadiosConEventos()
    {
        mapaView.Pins.Clear();
        var estadios = await _estadiosCtrl.ObtenerTodos();
        var ahora = DateTime.Now;

        foreach (var est in estadios)
        {
            var juegos = await _juegosCtrl.ObtenerPorEstadio(est.Nombre);
            var proximo = juegos
                .Where(j => j.FechaHora > ahora && j.EsActivo)
                .OrderBy(j => j.FechaHora)
                .FirstOrDefault();

            var pin = new Pin(mapaView)
            {
                Label = est.Nombre ?? "Estadio",
                Position = new Position(est.Latitud, est.Longitud),
                Type = PinType.Pin,
                Color = proximo != null ? Colors.Red : Colors.Gray,
                Tag = proximo
            };
            mapaView.Pins.Add(pin);
        }

        if (estadios.Count > 0)
        {
            var primer = estadios[0];
            var (x, y) = SphericalMercator.FromLonLat(primer.Longitud, primer.Latitud);
            mapaView.Map?.Navigator.CenterOn(new Mapsui.MPoint(x, y));
            mapaView.Map?.Navigator.ZoomTo(200);
        }
    }

    private async void OnPinEstadioClicked(object? sender, PinClickedEventArgs e)
    {
        if (e.Pin == null) return;
        e.Handled = true;

        string estadioNombre = e.Pin.Label;
        var proximoJuego = e.Pin.Tag as Juego;

        if (proximoJuego != null)
        {
            cardSinEventos.IsVisible = false;
            cardReporte.IsVisible = true;
            lblNombreEstadio.Text = estadioNombre;
            lblEquipos.Text = $"{proximoJuego.EquipoLocal} VS {proximoJuego.EquipoVisita}";
            lblFechaHora.Text = proximoJuego.FechaHora.ToString("f");

            if (!string.IsNullOrEmpty(proximoJuego.Id))
            {
                lblBoletosVendidos.Text = (await _ventasCtrl.TotalBoletosVendidos(proximoJuego.Id)).ToString();
                lblRecaudado.Text = (await _ventasCtrl.TotalRecaudado(proximoJuego.Id)).ToString("C");
            }
        }
    }

    private async void OnIrMiUbicacionClicked(object sender, EventArgs e)
    {
        try
        {
            var status = await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>();
            if (status != PermissionStatus.Granted)
            {
                status = await Permissions.RequestAsync<Permissions.LocationWhenInUse>();
            }

            if (status == PermissionStatus.Granted)
            {
                _isGpsActive = !_isGpsActive;

                if (_isGpsActive)
                {
                    Device.StartTimer(TimeSpan.FromSeconds(5), () => {
                        ActualizarGpsTask();
                        return _isGpsActive;
                    });
                }
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error GPS", ex.Message, "OK");
        }
    }

    private async void ActualizarGpsTask()
    {
        var request = new GeolocationRequest(GeolocationAccuracy.High, TimeSpan.FromSeconds(5));
        var location = await Geolocation.GetLocationAsync(request);
        if (location != null)
        {
            if (_userLocationPin == null)
            {
                _userLocationPin = new Pin(mapaView) { Label = "Mi Ubicación", Color = Colors.Blue, Type = PinType.Pin };
                mapaView.Pins.Add(_userLocationPin);
            }
            _userLocationPin.Position = new Position(location.Latitude, location.Longitude);

            var (miX, miY) = SphericalMercator.FromLonLat(location.Longitude, location.Latitude);
            mapaView.Map?.Navigator.CenterOn(new Mapsui.MPoint(miX, miY));
            mapaView.Map?.Navigator.ZoomTo(50);
        }
    }

    private void OnCerrarReporteClicked(object sender, EventArgs e)
    {
        cardReporte.IsVisible = false;
        cardSinEventos.IsVisible = false;
    }
}