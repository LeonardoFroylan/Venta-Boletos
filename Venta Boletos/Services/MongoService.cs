using Venta_Boletos.Models;
using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Venta_Boletos.Services
{
    public class MongoService
    {
        public IMongoCollection<Estadio> Estadios { get; }
        public IMongoCollection<Juego> Juegos { get; }
        public IMongoCollection<VentaBoleto> Ventas { get; }

        public IMongoDatabase Database { get; }

        public MongoService()
        {
            // ¡Corregido! Sin los símbolos < y >
            string conexion = "mongodb://adminLMP:Beisbol2026@ac-rbsk6q1-shard-00-00.a3hm4wh.mongodb.net:27017,ac-rbsk6q1-shard-00-01.a3hm4wh.mongodb.net:27017,ac-rbsk6q1-shard-00-02.a3hm4wh.mongodb.net:27017/?ssl=true&replicaSet=atlas-14feja-shard-0&authSource=admin&appName=Boletos";

            var settings = MongoClientSettings.FromConnectionString(conexion);
            settings.ServerSelectionTimeout = TimeSpan.FromSeconds(10);

            var client = new MongoClient(settings);
            var database = client.GetDatabase("Boletos");

            Estadios = database.GetCollection<Estadio>("Estadios");
            Juegos = database.GetCollection<Juego>("Juegos");
            Ventas = database.GetCollection<VentaBoleto>("Ventas");
            Database = database;
        }
    }
}
