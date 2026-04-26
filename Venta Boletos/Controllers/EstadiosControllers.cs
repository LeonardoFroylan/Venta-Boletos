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
        private readonly MongoService _db;

        public EstadiosController(MongoService dbService)
        {
            _db = dbService;
        }

        public async Task<List<Estadio>> ObtenerTodos() => await _db.Estadios.Find(_ => true).ToListAsync();

        public async Task<(bool Exito, string Mensaje)> Guardar(string nombre, double lat, double lon)
        {
            var existe = await _db.Estadios.Find(e => e.Nombre.ToLower() == nombre.ToLower()).AnyAsync();
            if (existe) return (false, "El estadio ya está registrado.");

            var nuevo = new Estadio { Nombre = nombre, Latitud = lat, Longitud = lon };
            await _db.Estadios.InsertOneAsync(nuevo);
            return (true, "Estadio guardado con éxito.");
        }
    }
}
