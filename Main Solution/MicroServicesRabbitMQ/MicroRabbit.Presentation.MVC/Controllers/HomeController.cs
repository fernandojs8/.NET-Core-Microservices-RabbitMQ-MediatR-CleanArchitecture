using MicroRabbit.Presentation.MVC.Models;
using MicroRabbit.Presentation.MVC.Models.DTO;
using MicroRabbit.Presentation.MVC.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using System;
using System.Diagnostics;
using System.Threading.Tasks;

namespace MicroRabbit.Presentation.MVC.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly ITransferService _service;

        public HomeController(ILogger<HomeController> logger, ITransferService service)
        {
            _logger = logger;
            _service = service;
        }

        public async Task<IActionResult> Index()
        {
            var model = await BuildDashboard();
            model.StatusMessage = TempData["StatusMessage"] as string;
            model.ErrorMessage = TempData["ErrorMessage"] as string;
            return View(model);
        }

        public IActionResult About()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Transfer([Bind(Prefix = "Transfer")] TransferViewModel transfer)
        {
            if (!ModelState.IsValid)
            {
                var invalid = await BuildDashboard();
                invalid.Transfer = transfer;
                invalid.ErrorMessage = "Check the source account, destination account, and amount.";
                return View("Index", invalid);
            }

            try
            {
                await _service.Transfer(new TransferDTO
                {
                    FromAccount = transfer.FromAccount,
                    ToAccount = transfer.ToAccount,
                    TransferAmount = transfer.TransferAmount.GetValueOrDefault()
                });
                TempData["StatusMessage"] = "Transfer stored. The audit log updates asynchronously after RabbitMQ delivers the event.";
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Transfer request failed");
                TempData["ErrorMessage"] = ex.Message;
            }

            return RedirectToAction(nameof(Index));
        }

        private async Task<DashboardViewModel> BuildDashboard()
        {
            var model = new DashboardViewModel();

            try
            {
                model.Accounts = await _service.GetAccounts();
                model.BankingAvailable = true;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Banking API is unavailable");
                model.ErrorMessage ??= "Banking API is unavailable. Start the local stack and refresh.";
            }

            try
            {
                model.TransferLogs = await _service.GetTransferLogs();
                model.TransferApiAvailable = true;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Transfer API is unavailable");
                model.ErrorMessage ??= "Transfer API is unavailable. The audit log will appear after the consumer is running.";
            }

            return model;
        }
    }
}
