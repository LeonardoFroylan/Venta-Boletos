using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Venta_Boletos.Models;
using Venta_Boletos.Services;
using MongoDB.Driver;

namespace Venta_Boletos.Controllers
{
    public class EstadiosController
    {
        private readonly IMongoCollection<Estadio> _estadiosCollection;

        public EstadiosController(MongoService mongoService)
        {
            _estadiosCollection = mongoService.Database.GetCollection<Estadio>("Estadios");
        }

        public async Task<List<Estadio>> ObtenerTodos()
        {
            return await _estadiosCollection.Find(_ => true).ToListAsync();
        }

        public async Task<(bool Exito, string Mensaje)> Guardar(string nombre, double lat, double lon)
        {
            var estadio = new Estadio
            {
                Nombre = nombre,
                Latitud = lat,
                Longitud = lon
            };

            await _estadiosCollection.InsertOneAsync(estadio);
            return (true, "Estadio guardado");
        }

        public async Task Actualizar(string id, string nuevoNombre, double lat, double lon)
        {
            var update = Builders<Estadio>.Update
                .Set(e => e.Nombre, nuevoNombre)
                .Set(e => e.Latitud, lat)
                .Set(e => e.Longitud, lon);

            await _estadiosCollection.UpdateOneAsync(e => e.Id == id, update);
        }
    }
}
