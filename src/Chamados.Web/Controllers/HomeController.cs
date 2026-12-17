using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Chamados.Web.Models;

namespace Chamados.Web.Controllers;

// Só sobrou a página de erro. A página inicial ("/") agora é a lista de chamados:
// veja a rota padrão no Program.cs.
public class HomeController : Controller
{
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
