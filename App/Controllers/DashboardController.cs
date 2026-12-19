using App.Models;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;
using System.Diagnostics;
using System.Linq;
using VendaERP.Core;
using VendaERP.Core.Models;
using static MongoDB.Driver.WriteConcern;

namespace App.Controllers
{
    public class DashboardController : Controller
    {
        // A mesma página para todas as telas do Angular.
        [Route("/")]
        [Route("/Dia")]
        [Route("/Obra")]
        [Route("/Folha")]
        [Route("/obra/{id:int}")]
        public IActionResult Index()
        {
            return View();
        }
        
        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}