using Venta_Boletos.Controllers;
using Venta_Boletos.Models;
using Mapsui.Projections;
using Mapsui.Tiling;
using Mapsui.Layers;
using Mapsui.Nts;
using Microsoft.Maui.Devices;
using Microsoft.Maui.ApplicationModel;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace Venta_Boletos.Views;

public partial class MapsPage : ContentPage
{
    private readonly EstadiosController _estadiosCtrl;
    private readonly JuegosController _juegosCtrl;
    private readonly VentasController _ventasCtrl;
    private bool _isTracking = false;
    private Mapsui.MPoint? _destinoSeleccionado;

    // EL SECRETO REVELADO: IsMapInfoLayer = true hace que los pines sean "tocables"
    private readonly WritableLayer _capaConJuegos = new WritableLayer { Name = "CapaConJuegos", IsMapInfoLayer = true };
    private readonly WritableLayer _capaSinJuegos = new WritableLayer { Name = "CapaSinJuegos", IsMapInfoLayer = true };
    private readonly WritableLayer _capaGPS = new WritableLayer { Name = "CapaGPS", IsMapInfoLayer = false }; // El GPS no se toca

    public MapsPage(EstadiosController estadiosCtrl, JuegosController juegosCtrl, VentasController ventasCtrl)
    {
        InitializeComponent();
        _estadiosCtrl = estadiosCtrl;
        _juegosCtrl = juegosCtrl;
        _ventasCtrl = ventasCtrl;

        var map = new Mapsui.Map();
        map.Layers.Add(OpenStreetMap.CreateTileLayer());

        map.Layers.Add(_capaSinJuegos);
        map.Layers.Add(_capaConJuegos);
        map.Layers.Add(_capaGPS);

        mapaControl.Map = map;

        mapaControl.Info += async (s, e) =>
        {
            if (e.MapInfo?.Feature != null)
            {
                e.Handled = true;
                string estadioNombre = e.MapInfo.Feature["Nombre"]?.ToString() ?? "Estadio";
                var proximoJuego = e.MapInfo.Feature["Juego"] as Juego;
                _destinoSeleccionado = e.MapInfo.WorldPosition;

                if (proximoJuego != null)
                {
                    Dispatcher.Dispatch(() =>
                    {
                        cardSinEventos.IsVisible = false;
                        cardReporte.IsVisible = true;
                        lblNombreEstadio.Text = estadioNombre;
                        lblEquipos.Text = $"{proximoJuego.EquipoLocal} VS {proximoJuego.EquipoVisita}";
                        lblFechaHora.Text = proximoJuego.FechaHora.ToString("f");
                    });

                    if (!string.IsNullOrEmpty(proximoJuego.Id))
                    {
                        var vendidos = await _ventasCtrl.TotalBoletosVendidos(proximoJuego.Id);
                        var recaudado = await _ventasCtrl.TotalRecaudado(proximoJuego.Id);

                        Dispatcher.Dispatch(() =>
                        {
                            lblBoletosVendidos.Text = vendidos.ToString();
                            lblRecaudado.Text = recaudado.ToString("C");
                        });
                    }
                }
                else
                {
                    Dispatcher.Dispatch(() =>
                    {
                        cardReporte.IsVisible = false;
                        cardSinEventos.IsVisible = true;
                        lblEstadioSinEventos.Text = estadioNombre;
                    });
                }
            }
        };
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        while (mapaControl.Width <= 0 || mapaControl.Height <= 0) { await Task.Delay(100); }
        await CargarEstadiosConEventos();
    }

    private async Task CargarEstadiosConEventos()
    {
        try
        {
            var estadios = await _estadiosCtrl.ObtenerTodos();
            var ahora = DateTime.Now;

            Dispatcher.Dispatch(async () =>
            {
                _capaConJuegos.Clear();
                _capaSinJuegos.Clear();

                foreach (var est in estadios)
                {
                    if (string.IsNullOrEmpty(est.Id) || (est.Latitud == 0 && est.Longitud == 0)) continue;

                    var juegos = await _juegosCtrl.ObtenerPorEstadioId(est.Id);
                    var proximo = juegos
                        .Where(j => j.FechaHora > ahora && j.EsActivo)
                        .OrderBy(j => j.FechaHora)
                        .FirstOrDefault();

                    var mercator = SphericalMercator.FromLonLat(est.Longitud, est.Latitud);
                    var feature = new GeometryFeature { Geometry = new NetTopologySuite.Geometries.Point(mercator.x, mercator.y) };

                    feature["Nombre"] = est.Nombre;
                    feature["Juego"] = proximo;

                    // INYECCIÓN DE HITBOX: Le damos el estilo directamente al feature para que tu Oppo lo reconozca al tocar
                    feature.Styles.Add(new Mapsui.Styles.SymbolStyle
                    {
                        SymbolScale = 0.8,
                        Fill = new Mapsui.Styles.Brush(proximo != null ? Mapsui.Styles.Color.Red : Mapsui.Styles.Color.Gray),
                        Outline = new Mapsui.Styles.Pen(Mapsui.Styles.Color.White, 2),
                        SymbolType = Mapsui.Styles.SymbolType.Ellipse
                    });

                    if (proximo != null) _capaConJuegos.Add(feature);
                    else _capaSinJuegos.Add(feature);
                }

                _capaConJuegos.DataHasChanged();
                _capaSinJuegos.DataHasChanged();
                mapaControl.Refresh();

                if (estadios.Count > 0)
                {
                    var centroMercator = SphericalMercator.FromLonLat(estadios[0].Longitud, estadios[0].Latitud);
                    mapaControl.Map?.Navigator.CenterOn(new Mapsui.MPoint(centroMercator.x, centroMercator.y));
                    mapaControl.Map?.Navigator.ZoomTo(200);
                }
            });
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error", ex.Message, "OK");
        }
    }

    private async void OnNavegarClicked(object sender, EventArgs e)
    {
        if (_destinoSeleccionado != null)
        {
            var geoPos = SphericalMercator.ToLonLat(_destinoSeleccionado.X, _destinoSeleccionado.Y);
            await Map.OpenAsync(geoPos.lat, geoPos.lon, new MapLaunchOptions { Name = "Destino", NavigationMode = NavigationMode.Driving });
        }
    }

    private async void OnIrMiUbicacionClicked(object sender, EventArgs e)
    {
        try
        {
            var status = await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>();
            if (status != PermissionStatus.Granted) status = await Permissions.RequestAsync<Permissions.LocationWhenInUse>();

            if (status == PermissionStatus.Granted)
            {
                _isTracking = !_isTracking;
                if (_isTracking)
                {
                    Task.Run(async () =>
                    {
                        while (_isTracking)
                        {
                            var location = await Geolocation.GetLocationAsync(new GeolocationRequest(GeolocationAccuracy.High, TimeSpan.FromSeconds(5)));
                            if (location != null)
                            {
                                Dispatcher.Dispatch(() =>
                                {
                                    var gpsMercator = SphericalMercator.FromLonLat(location.Longitude, location.Latitude);

                                    _capaGPS.Clear();

                                    var miFeature = new GeometryFeature { Geometry = new NetTopologySuite.Geometries.Point(gpsMercator.x, gpsMercator.y) };
                                    miFeature.Styles.Add(new Mapsui.Styles.SymbolStyle
                                    {
                                        SymbolScale = 0.8,
                                        Fill = new Mapsui.Styles.Brush(Mapsui.Styles.Color.Blue),
                                        Outline = new Mapsui.Styles.Pen(Mapsui.Styles.Color.White, 2),
                                        SymbolType = Mapsui.Styles.SymbolType.Ellipse
                                    });

                                    _capaGPS.Add(miFeature);
                                    _capaGPS.DataHasChanged();

                                    mapaControl.Map?.Navigator.CenterOn(new Mapsui.MPoint(gpsMercator.x, gpsMercator.y));
                                    mapaControl.Map?.Navigator.ZoomTo(50);
                                    mapaControl.Refresh();
                                });
                            }
                            await Task.Delay(5000);
                        }
                    });
                }
            }
        }
        catch (Exception ex) { await DisplayAlert("Error GPS", ex.Message, "OK"); }
    }

    private void OnCerrarReporteClicked(object sender, EventArgs e)
    {
        cardReporte.IsVisible = false;
        cardSinEventos.IsVisible = false;
    }
}