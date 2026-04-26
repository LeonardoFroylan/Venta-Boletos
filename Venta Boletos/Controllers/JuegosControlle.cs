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
            // Por defecto, todo juego nuevo nace activo
            juego.EsActivo = true;
            await _juegosCollection.InsertOneAsync(juego);
        }

        public async Task<List<Juego>> ObtenerTodos()
        {
            return await _juegosCollection.Find(_ => true).ToListAsync();
        }

        public async Task<List<Juego>> ObtenerPorEstadio(string estadioNombre)
        {
            // Busca todos los juegos que pertenezcan a este estadio
            return await _juegosCollection
                .Find(j => j.EstadioNombre == estadioNombre)
                .ToListAsync();
        }

        public async Task<Juego?> ObtenerProximoPorEstadio(string estadioNombre)
        {
            var ahora = DateTime.Now;

            // Busca el juego de ese estadio, que sea en el futuro, 
            // lo ordena por fecha y te entrega el que sigue inmediatamente.
            return await _juegosCollection
                .Find(j => j.EstadioNombre == estadioNombre && j.FechaHora > ahora && j.EsActivo == true)
                .SortBy(j => j.FechaHora)
                .FirstOrDefaultAsync();
        }

        public async Task<List<Juego>> ObtenerActivos()
        {
            // Trae todos los juegos donde EsActivo sea verdadero
            return await _juegosCollection
                .Find(j => j.EsActivo == true)
                .ToListAsync();
        }

        // Corregirá el error en la línea 67: Apaga un juego en la base de datos pasándole su ID
        public async Task Desactivar(string juegoId)
        {
            // Usamos Builders de Mongo para cambiar solo el campo "EsActivo" a falso sin borrar el documento
            var update = Builders<Juego>.Update.Set(j => j.EsActivo, false);
            await _juegosCollection.UpdateOneAsync(j => j.Id == juegoId, update);
        }

        // (OPCIONAL) Sobrecarga: Por si en tu VentaPage le estás pasando el objeto completo en lugar del ID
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
