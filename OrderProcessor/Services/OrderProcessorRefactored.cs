using System;
using OrderProcessor.Interfaces;
using OrderProcessor.Models;

namespace OrderProcessor.Services
{
    public class OrderProcessorRefactored
    {
        private const decimal EmailNotificationThreshold = 100m;
        private readonly IDatabase _database;
        private readonly IEmailService _emailService;

        public OrderProcessorRefactored(IDatabase database, IEmailService emailService)
        {
            _database = database;
            _emailService = emailService;
        }

        public bool ProcessOrder(Order order)
        {
            ValidateOrder(order);

            if (!IsOrderAmountValid(order))
                return false;

            EnsureDatabaseConnected();

            return TrySaveAndNotify(order);
        }

        private static void ValidateOrder(Order order)
        {
            if (order == null)
                throw new ArgumentNullException(nameof(order));
        }

        private static bool IsOrderAmountValid(Order order)
        {
            return order.TotalAmount > 0;
        }

        private void EnsureDatabaseConnected()
        {
            if (!_database.IsConnected)
                _database.Connect();
        }

        private bool TrySaveAndNotify(Order order)
        {
            try
            {
                _database.Save(order);

                if (ShouldSendEmailNotification(order))
                    _emailService.SendOrderConfirmation(order.CustomerEmail, order.Id);

                order.IsProcessed = true;
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static bool ShouldSendEmailNotification(Order order)
        {
            return order.TotalAmount > EmailNotificationThreshold;
        }
    }
}