using System;
using OrderProcessor.Interfaces;
using OrderProcessor.Models;
using OrderProcessor.Services;

Console.OutputEncoding = System.Text.Encoding.UTF8;
Console.WriteLine("Обработчик заказов\n");

var database = new ConsoleDatabase();
var emailService = new ConsoleEmailService();
var processor = new OrderProcessor.Services.OrderProcessor(database, emailService);

Console.WriteLine("Сценарий 1: Заказ на 250");
var order1 = new Order { Id = 1, CustomerEmail = "alice@example.com", TotalAmount = 250.00m };
var result1 = processor.ProcessOrder(order1);
Console.WriteLine($"Результат: {(result1 ? "Успех" : "Ошибка")}, IsProcessed: {order1.IsProcessed}\n");

Console.WriteLine("Сценарий 2: Заказ на 50");
var order2 = new Order { Id = 2, CustomerEmail = "bob@example.com", TotalAmount = 50.00m };
var result2 = processor.ProcessOrder(order2);
Console.WriteLine($"Результат: {(result2 ? "Успех" : "Ошибка")}, IsProcessed: {order2.IsProcessed}\n");

Console.WriteLine("Сценарий 3: Заказ на 0");
var order3 = new Order { Id = 3, CustomerEmail = "carol@example.com", TotalAmount = 0m };
var result3 = processor.ProcessOrder(order3);
Console.WriteLine($"Результат: {(result3 ? "Успех" : "Ошибка")}, IsProcessed: {order3.IsProcessed}\n");

Console.WriteLine("Сценарий 4: null заказ");
try
{
    processor.ProcessOrder(null!);
}
catch (ArgumentNullException ex)
{
    Console.WriteLine($"Поймано исключение: {ex.GetType().Name} — {ex.ParamName}\n");
}


class ConsoleDatabase : IDatabase
{
    private bool _connected = false;
    public bool IsConnected => _connected;

    public void Connect()
    {
        Console.WriteLine("Подключение к базе данных");
        _connected = true;
    }

    public void Save(Order order)
    {
        Console.WriteLine($"Сохранён заказ #{order.Id} на сумму {order.TotalAmount} руб");
    }

    public Order GetOrder(int id) => new Order { Id = id };
}

class ConsoleEmailService : IEmailService
{
    public void SendOrderConfirmation(string customerEmail, int orderId)
    {
        Console.WriteLine($"Подтверждение заказа #{orderId} отправлено на {customerEmail}");
    }
}