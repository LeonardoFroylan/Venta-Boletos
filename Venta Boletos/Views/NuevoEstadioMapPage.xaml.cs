using Venta_Boletos.Controllers;
using Mapsui.Projections;
using Mapsui.Tiling;
using Mapsui.Layers;
using Mapsui.Nts;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace Venta_Boletos.Views;


public partial class NuevoEstadioMapPage : ContentPage
{
    private readonly EstadiosController _estadiosCtrl;
    private double _lat, _lon;

    // CRÍTICO: IsMapInfoLayer = true para que respondan al dedo
    private readonly WritableLayer _capaExistentes = new WritableLayer { Name = "Existentes", IsMapInfoLayer = true };
    private readonly WritableLayer _capaNuevo = new WritableLayer { Name = "Nuevo", IsMapInfoLayer = false };

    public NuevoEstadioMapPage(EstadiosController estadiosCtrl)
    {
        InitializeComponent();
        _estadiosCtrl = estadiosCtrl;

        var map = new Mapsui.Map();
        map.Layers.Add(OpenStreetMap.CreateTileLayer());

        map.Layers.Add(_capaExistentes);
        map.Layers.Add(_capaNuevo);

        mapaNuevoControl.Map = map;

        mapaNuevoControl.Info += (s, e) =>
        {
            if (e.MapInfo?.Feature != null && e.MapInfo.Layer?.Name == "Existentes")
            {
                e.Handled = true;
                txtNombreEstadio.Text = e.MapInfo.Feature["Nombre"]?.ToString();

                var geoPos = SphericalMercator.ToLonLat(e.MapInfo.WorldPosition.X, e.MapInfo.WorldPosition.Y);
                _lat = geoPos.lat;
                _lon = geoPos.lon;

                lblLat.Text = _lat.ToString("F6");
                lblLon.Text = _lon.ToString("F6");
                cardCrear.IsVisible = true;
            }
            else if (e.MapInfo?.WorldPosition != null)
            {
                e.Handled = true;

                _capaNuevo.Clear();

                var featureVerde = new GeometryFeature { Geometry = new NetTopologySuite.Geometries.Point(e.MapInfo.WorldPosition.X, e.MapInfo.WorldPosition.Y) };
                featureVerde.Styles.Add(new Mapsui.Styles.SymbolStyle
                {
                    SymbolScale = 0.9,
                    Fill = new Mapsui.Styles.Brush(Mapsui.Styles.Color.Green),
                    Outline = new Mapsui.Styles.Pen(Mapsui.Styles.Color.Black, 2),
                    SymbolType = Mapsui.Styles.SymbolType.Ellipse
                });

                _capaNuevo.Add(featureVerde);
                _capaNuevo.DataHasChanged();
                mapaNuevoControl.Refresh();

                var geoPos = SphericalMercator.ToLonLat(e.MapInfo.WorldPosition.X, e.MapInfo.WorldPosition.Y);
                _lat = geoPos.lat;
                _lon = geoPos.lon;

                lblLat.Text = _lat.ToString("F6");
                lblLon.Text = _lon.ToString("F6");
                txtNombreEstadio.Text = "";
                cardCrear.IsVisible = true;
            }
        };
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        while (mapaNuevoControl.Width <= 0 || mapaNuevoControl.Height <= 0) { await Task.Delay(100); }

        var existentes = await _estadiosCtrl.ObtenerTodos();

        Dispatcher.Dispatch(() =>
        {
            _capaExistentes.Clear();

            foreach (var est in existentes)
            {
                if (est.Latitud == 0 && est.Longitud == 0) continue;
                var mercator = SphericalMercator.FromLonLat(est.Longitud, est.Latitud);
                var feature = new GeometryFeature { Geometry = new NetTopologySuite.Geometries.Point(mercator.x, mercator.y) };
                feature["Nombre"] = est.Nombre;

                // Estilo directo al feature para la pantalla de Oppo
                feature.Styles.Add(new Mapsui.Styles.SymbolStyle
                {
                    SymbolScale = 0.8,
                    Fill = new Mapsui.Styles.Brush(Mapsui.Styles.Color.DarkBlue),
                    Outline = new Mapsui.Styles.Pen(Mapsui.Styles.Color.White, 2),
                    SymbolType = Mapsui.Styles.SymbolType.Ellipse
                });

                _capaExistentes.Add(feature);
            }

            _capaExistentes.DataHasChanged();
            mapaNuevoControl.Refresh();

            if (existentes.Any())
            {
                var centroMercator = SphericalMercator.FromLonLat(existentes[0].Longitud, existentes[0].Latitud);
                mapaNuevoControl.Map?.Navigator.CenterOn(new Mapsui.MPoint(centroMercator.x, centroMercator.y));
                mapaNuevoControl.Map?.Navigator.ZoomTo(200);
            }
        });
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
        else await DisplayAlert("Error", resultado.Mensaje, "OK");
    }

    private void OnCancelarClicked(object sender, EventArgs e)
    {
        cardCrear.IsVisible = false;
        txtNombreEstadio.Text = "";
    }
}