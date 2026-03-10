using OrderProcessor.Models;

namespace OrderProcessor.Interfaces
{
    public interface IDatabase
    {
        bool IsConnected { get; }
        void Connect();
        void Save(Order order);
        Order GetOrder(int id);
    }
}