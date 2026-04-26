using Venta_Boletos.Models;
using Venta_Boletos.Services;
using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Venta_Boletos.Controllers
{
    public class JuegosController
    {
        private readonly IMongoCollection<Juego> _juegosCollection;

        public JuegosController(MongoService mongoService)
        {
            _juegosCollection = mongoService.Database.GetCollection<Juego>("Juegos");
        }

        public async Task Guardar(Juego juego)
        {
            juego.EsActivo = true;
            await _juegosCollection.InsertOneAsync(juego);
        }

        public async Task<List<Juego>> ObtenerTodos()
        {
            return await _juegosCollection.Find(_ => true).ToListAsync();
        }

        public async Task<List<Juego>> ObtenerPorEstadio(string estadioNombre)
        {
            return await _juegosCollection
                .Find(j => j.EstadioNombre == estadioNombre)
                .ToListAsync();
        }

        public async Task<List<Juego>> ObtenerPorEstadioId(string estadioId)
        {
            return await _juegosCollection
                .Find(j => j.EstadioId == estadioId)
                .ToListAsync();
        }

        public async Task<List<Juego>> ObtenerActivos()
        {
            return await _juegosCollection
                .Find(j => j.EsActivo == true)
                .ToListAsync();
        }

        
        public async Task Actualizar(Juego juego)
        {
            await _juegosCollection.ReplaceOneAsync(j => j.Id == juego.Id, juego);
        }

        
        public async Task Eliminar(string id)
        {
            await _juegosCollection.DeleteOneAsync(j => j.Id == id);
        }

        public async Task Desactivar(string juegoId)
        {
            var update = Builders<Juego>.Update.Set(j => j.EsActivo, false);
            await _juegosCollection.UpdateOneAsync(j => j.Id == juegoId, update);
        }

        public async Task Desactivar(Juego juego)
        {
            if (!string.IsNullOrEmpty(juego.Id))
            {
                var update = Builders<Juego>.Update.Set(j => j.EsActivo, false);
                await _juegosCollection.UpdateOneAsync(j => j.Id == juego.Id, update);
            }
        }
    }
}
