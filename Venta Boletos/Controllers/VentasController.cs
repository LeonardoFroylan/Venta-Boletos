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
    public class VentasController
    {
        private readonly MongoService _db;

        public VentasController(MongoService dbService)
        {
            _db = dbService;
        }

        public async Task Procesar(VentaBoleto venta) => await _db.Ventas.InsertOneAsync(venta);

        public async Task<int> TotalBoletosVendidos(string juegoId)
        {
            var ventas = await _db.Ventas.Find(v => v.JuegoId == juegoId).ToListAsync();
            return ventas.Sum(v => v.Cantidad);
        }

        public async Task<decimal> TotalRecaudado(string juegoId)
        {
            var ventas = await _db.Ventas.Find(v => v.JuegoId == juegoId).ToListAsync();
            return ventas.Sum(v => v.TotalPagado);
        }
    }
}
