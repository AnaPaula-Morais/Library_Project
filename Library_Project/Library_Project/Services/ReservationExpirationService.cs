using Library_Project.Data;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Library_Project.Services
{
    public class ReservationExpirationService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<ReservationExpirationService> _logger;
        private readonly TimeSpan _checkInterval = TimeSpan.FromSeconds(15);

        public ReservationExpirationService(
            IServiceScopeFactory scopeFactory,
            ILogger<ReservationExpirationService> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("ReservationExpirationService started.");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using (var scope = _scopeFactory.CreateScope())
                    {
                        var reservationRepository = scope.ServiceProvider
                            .GetRequiredService<IReservationRepository>();

                        await reservationRepository.ExpireOverdueReservationsAsync();
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error while expiring overdue reservations.");
                }

                await Task.Delay(_checkInterval, stoppingToken);
            }
        }
    }
}