using Venta_Boletos.Controllers;
using Venta_Boletos.Models;
using Mapsui.Projections;
using Mapsui.Tiling;
using Mapsui.Layers;
using Mapsui.Nts;
using Microsoft.Maui.Devices;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Graphics; 
using System;
using System.Linq;
using System.Threading.Tasks;
using System.Net.Http;
using System.Text.Json;

namespace Venta_Boletos.Views;

public partial class MapsPage : ContentPage
{
    private readonly EstadiosController _estadiosCtrl;
    private readonly JuegosController _juegosCtrl;
    private readonly VentasController _ventasCtrl;

    private bool _isTracking = false;
    private bool _modoRutaActivo = false;
    private Mapsui.MPoint? _origenRutaSeleccionado;

    private readonly WritableLayer _capaConJuegos = new WritableLayer { Name = "CapaConJuegos", IsMapInfoLayer = true };
    private readonly WritableLayer _capaGPS = new WritableLayer { Name = "CapaGPS", IsMapInfoLayer = true };
    private readonly WritableLayer _capaRuta = new WritableLayer { Name = "CapaRuta", IsMapInfoLayer = false };

    public MapsPage(EstadiosController estadiosCtrl, JuegosController juegosCtrl, VentasController ventasCtrl)
    {
        InitializeComponent();
        _estadiosCtrl = estadiosCtrl;
        _juegosCtrl = juegosCtrl;
        _ventasCtrl = ventasCtrl;

        var map = new Mapsui.Map();
        map.Layers.Add(OpenStreetMap.CreateTileLayer());

        map.Layers.Add(_capaRuta);
        map.Layers.Add(_capaConJuegos);
        map.Layers.Add(_capaGPS);

        mapaControl.Map = map;

        
        mapaControl.Info += async (s, e) =>
        {
            if (e.MapInfo?.Feature != null)
            {
                e.Handled = true;
                var destinoActual = e.MapInfo.WorldPosition;

                if (_modoRutaActivo && _origenRutaSeleccionado != null)
                {
                    await TrazarRutaNativa(_origenRutaSeleccionado, destinoActual);
                    _modoRutaActivo = false;
                    btnActivarRuta.Text = "?? INICIAR RUTA";
                    btnActivarRuta.BackgroundColor = Color.FromArgb("#0C2340");
                    btnActivarRutaUbicacion.Text = "?? INICIAR RUTA";
                    btnActivarRutaUbicacion.BackgroundColor = Color.FromArgb("#0C2340");
                    return;
                }

                _origenRutaSeleccionado = destinoActual;
                string nombreFeature = e.MapInfo.Feature["Nombre"]?.ToString() ?? "Ubicación";

                if (nombreFeature == "Ubicación")
                {
                    Dispatcher.Dispatch(() =>
                    {
                        cardReporte.IsVisible = false;
                        cardUbicacion.IsVisible = true;
                    });
                }
                else
                {
                    var proximoJuego = e.MapInfo.Feature["Juego"] as Juego;
                    if (proximoJuego != null)
                    {
                        Dispatcher.Dispatch(() =>
                        {
                            cardUbicacion.IsVisible = false;
                            cardReporte.IsVisible = true;
                            lblNombreEstadio.Text = nombreFeature;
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

    // Dibujo de pines
    private async Task CargarEstadiosConEventos()
    {
        try
        {
            var estadios = await _estadiosCtrl.ObtenerTodos();
            var ahora = DateTime.Now;

            Dispatcher.Dispatch(async () =>
            {
                _capaConJuegos.Clear();

                foreach (var est in estadios)
                {
                    if (string.IsNullOrEmpty(est.Id) || (est.Latitud == 0 && est.Longitud == 0)) continue;

                    var juegos = await _juegosCtrl.ObtenerPorEstadioId(est.Id);
                    var proximo = juegos
                        .Where(j => j.FechaHora > ahora && j.EsActivo)
                        .OrderBy(j => j.FechaHora)
                        .FirstOrDefault();

                    
                    if (proximo != null)
                    {
                        var mercator = SphericalMercator.FromLonLat(est.Longitud, est.Latitud);
                        var feature = new GeometryFeature { Geometry = new NetTopologySuite.Geometries.Point(mercator.x, mercator.y) };

                        feature["Nombre"] = est.Nombre;
                        feature["Juego"] = proximo;

                        feature.Styles.Add(new Mapsui.Styles.SymbolStyle
                        {
                            SymbolScale = 0.8,
                            Fill = new Mapsui.Styles.Brush(Mapsui.Styles.Color.FromArgb(255, 227, 24, 55)),
                            Outline = new Mapsui.Styles.Pen(Mapsui.Styles.Color.White, 3),
                            SymbolType = Mapsui.Styles.SymbolType.Ellipse
                        });

                        _capaConJuegos.Add(feature);
                    }
                }

                _capaConJuegos.DataHasChanged();
                mapaControl.Refresh();

                if (estadios.Count > 0)
                {
                    var centroMercator = SphericalMercator.FromLonLat(estadios[0].Longitud, estadios[0].Latitud);
                    mapaControl.Map?.Navigator.CenterOn(new Mapsui.MPoint(centroMercator.x, centroMercator.y));
                    mapaControl.Map?.Navigator.ZoomTo(200);
                }
            });
        }
        catch (Exception ex) { await DisplayAlert("Error", ex.Message, "OK"); }
    }

    // Dibujo de Ruta 
    private async Task TrazarRutaNativa(Mapsui.MPoint origen, Mapsui.MPoint destino)
    {
        try
        {
            var p1 = SphericalMercator.ToLonLat(origen.X, origen.Y);
            var p2 = SphericalMercator.ToLonLat(destino.X, destino.Y);

            string lon1 = p1.lon.ToString(System.Globalization.CultureInfo.InvariantCulture);
            string lat1 = p1.lat.ToString(System.Globalization.CultureInfo.InvariantCulture);
            string lon2 = p2.lon.ToString(System.Globalization.CultureInfo.InvariantCulture);
            string lat2 = p2.lat.ToString(System.Globalization.CultureInfo.InvariantCulture);

            string url = $"https://router.project-osrm.org/route/v1/driving/{lon1},{lat1};{lon2},{lat2}?geometries=geojson";

            using var client = new HttpClient();
            var response = await client.GetStringAsync(url);
            using var doc = JsonDocument.Parse(response);

            var routes = doc.RootElement.GetProperty("routes");
            if (routes.GetArrayLength() > 0)
            {
                var coords = routes[0].GetProperty("geometry").GetProperty("coordinates");
                var coordArray = coords.EnumerateArray().Select(c =>
                {
                    var lon = c[0].GetDouble();
                    var lat = c[1].GetDouble();
                    var merc = SphericalMercator.FromLonLat(lon, lat);
                    return new NetTopologySuite.Geometries.Coordinate(merc.x, merc.y);
                }).ToArray();

                var lineString = new NetTopologySuite.Geometries.LineString(coordArray);
                var featureRuta = new GeometryFeature { Geometry = lineString };
                featureRuta.Styles.Add(new Mapsui.Styles.VectorStyle
                {
                    Line = new Mapsui.Styles.Pen(Mapsui.Styles.Color.FromArgb(200, 12, 35, 64), 8)
                });

                Dispatcher.Dispatch(() =>
                {
                    _capaRuta.Clear();
                    _capaRuta.Add(featureRuta);
                    _capaRuta.DataHasChanged();
                    mapaControl.Refresh();
                });
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("Ruta", "Error de servidor al calcular ruta.", "OK");
        }
    }

    private async void OnActivarRutaClicked(object sender, EventArgs e)
    {
        _modoRutaActivo = true;

        btnActivarRuta.Text = "TOCA DESTINO...";
        btnActivarRutaUbicacion.Text = "TOCA DESTINO...";

        btnActivarRuta.BackgroundColor = Color.FromArgb("#E31837");
        btnActivarRuta.TextColor = Colors.White;

        btnActivarRutaUbicacion.BackgroundColor = Color.FromArgb("#E31837");
        btnActivarRutaUbicacion.TextColor = Colors.White;

        await DisplayAlert("Modo Ruta", "Selecciona el estadio al que deseas llegar.", "OK");
    }

    private void OnCerrarReporteClicked(object sender, EventArgs e)
    {
        cardReporte.IsVisible = false;
        cardUbicacion.IsVisible = false;
        _modoRutaActivo = false;
        _origenRutaSeleccionado = null;

        btnActivarRuta.Text = "INICIAR RUTA";
        btnActivarRuta.BackgroundColor = Color.FromArgb("#F8F6F0");
        btnActivarRuta.TextColor = Color.FromArgb("#0C2340");

        btnActivarRutaUbicacion.Text = "INICIAR RUTA";
        btnActivarRutaUbicacion.BackgroundColor = Color.FromArgb("#F8F6F0");
        btnActivarRutaUbicacion.TextColor = Color.FromArgb("#0C2340");

        _capaRuta.Clear();
        _capaRuta.DataHasChanged();
        mapaControl.Refresh();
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
                bool primeraVezCamara = true;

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
                                    miFeature["Nombre"] = "Ubicación";
                                    miFeature.Styles.Add(new Mapsui.Styles.SymbolStyle
                                    {
                                        SymbolScale = 0.8,
                                        Fill = new Mapsui.Styles.Brush(Mapsui.Styles.Color.FromArgb(255, 34, 139, 34)),
                                        Outline = new Mapsui.Styles.Pen(Mapsui.Styles.Color.White, 3),
                                        SymbolType = Mapsui.Styles.SymbolType.Ellipse
                                    });

                                    _capaGPS.Add(miFeature);
                                    _capaGPS.DataHasChanged();

                                    if (primeraVezCamara)
                                    {
                                        mapaControl.Map?.Navigator.CenterOn(new Mapsui.MPoint(gpsMercator.x, gpsMercator.y));
                                        mapaControl.Map?.Navigator.ZoomTo(50);
                                        primeraVezCamara = false;
                                    }

                                    mapaControl.Refresh();
                                });
                            }
                            await Task.Delay(5000);
                        }
                    });
                }
            }
        }
        catch (Exception ex) { await DisplayAlert("Error GPS", "No se pudo obtener la ubicación.", "OK"); }
    }

   
}