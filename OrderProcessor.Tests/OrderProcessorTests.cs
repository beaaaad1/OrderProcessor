using Moq;
using OrderProcessor.Interfaces;
using OrderProcessor.Models;
using OrderProcessor.Services;
using Xunit;

namespace OrderProcessor.Tests
{
    public class OrderProcessorTests
    {
        private static (Mock<IDatabase> db, Mock<IEmailService> email, OrderProcessor.Services.OrderProcessor processor)
            CreateProcessor(bool dbConnected = true)
        {
            var db = new Mock<IDatabase>();
            var email = new Mock<IEmailService>();
            db.Setup(d => d.IsConnected).Returns(dbConnected);
            var processor = new OrderProcessor.Services.OrderProcessor(db.Object, email.Object);
            return (db, email, processor);
        }

        private static Order ValidOrder(decimal amount = 150m) =>
            new Order { Id = 1, CustomerEmail = "test@example.com", TotalAmount = amount };

        [Fact]
        public void ProcessOrder_WhenOrderIsNull_ThrowsArgumentNullException()
        {
            var (_, _, processor) = CreateProcessor();

            Assert.Throws<ArgumentNullException>(() => processor.ProcessOrder(null!));
        }

        [Fact]
        public void ProcessOrder_WhenTotalAmountIsZero_ReturnsFalseAndDoesNotSaveToDatabase()
        {
            var (db, _, processor) = CreateProcessor();
            var order = ValidOrder(amount: 0m);

            var result = processor.ProcessOrder(order);

            Assert.False(result);
            db.Verify(d => d.Save(It.IsAny<Order>()), Times.Never);
        }

        [Fact]
        public void ProcessOrder_WhenTotalAmountIsNegative_ReturnsFalse()
        {
            var (_, _, processor) = CreateProcessor();
            var order = ValidOrder(amount: -50m);

            var result = processor.ProcessOrder(order);

            Assert.False(result);
        }

        [Fact]
        public void ProcessOrder_WhenAmountExceeds100_SendsEmailConfirmation()
        {
            var (_, email, processor) = CreateProcessor();
            var order = ValidOrder(amount: 150m);

            var result = processor.ProcessOrder(order);

            Assert.True(result);
            email.Verify(e => e.SendOrderConfirmation(order.CustomerEmail, order.Id), Times.Once);
        }

        [Fact]
        public void ProcessOrder_WhenAmountIsExactly100_DoesNotSendEmail()
        {
            var (_, email, processor) = CreateProcessor();
            var order = ValidOrder(amount: 100m);

            processor.ProcessOrder(order);

            email.Verify(e => e.SendOrderConfirmation(It.IsAny<string>(), It.IsAny<int>()), Times.Never);
        }

        [Fact]
        public void ProcessOrder_WhenAmountIsBelow100_SavesOrderButDoesNotSendEmail()
        {
            var (db, email, processor) = CreateProcessor();
            var order = ValidOrder(amount: 50m);

            var result = processor.ProcessOrder(order);

            Assert.True(result);
            db.Verify(d => d.Save(order), Times.Once);
            email.Verify(e => e.SendOrderConfirmation(It.IsAny<string>(), It.IsAny<int>()), Times.Never);
        }

        [Fact]
        public void ProcessOrder_WhenDatabaseNotConnected_CallsConnectBeforeSave()
        {
            var (db, _, processor) = CreateProcessor(dbConnected: false);
            var order = ValidOrder();
            var callSequence = new List<string>();
            db.Setup(d => d.Connect()).Callback(() => callSequence.Add("Connect"));
            db.Setup(d => d.Save(It.IsAny<Order>())).Callback<Order>(_ => callSequence.Add("Save"));

            processor.ProcessOrder(order);

            db.Verify(d => d.Connect(), Times.Once);
            Assert.Equal(new[] { "Connect", "Save" }, callSequence);
        }

        [Fact]
        public void ProcessOrder_WhenDatabaseAlreadyConnected_DoesNotCallConnect()
        {
            var (db, _, processor) = CreateProcessor(dbConnected: true);
            var order = ValidOrder();

            processor.ProcessOrder(order);

            db.Verify(d => d.Connect(), Times.Never);
        }

        [Fact]
        public void ProcessOrder_WhenDatabaseSaveThrows_ReturnsFalseAndOrderNotMarkedProcessed()
        {
            var (db, _, processor) = CreateProcessor();
            var order = ValidOrder();
            db.Setup(d => d.Save(It.IsAny<Order>())).Throws<Exception>();

            var result = processor.ProcessOrder(order);

            Assert.False(result);
            Assert.False(order.IsProcessed);
        }

        [Fact]
        public void ProcessOrder_WhenSuccessful_SetsOrderIsProcessedToTrue()
        {
            var (_, _, processor) = CreateProcessor();
            var order = ValidOrder();

            processor.ProcessOrder(order);

            Assert.True(order.IsProcessed);
        }

        [Fact]
        public void ProcessOrder_WhenEmailServiceThrows_ReturnsFalse()
        {
            var (_, email, processor) = CreateProcessor();
            var order = ValidOrder(amount: 200m);
            email.Setup(e => e.SendOrderConfirmation(It.IsAny<string>(), It.IsAny<int>()))
                 .Throws<Exception>();

            var result = processor.ProcessOrder(order);

            Assert.False(result);
        }

        [Fact]
        public void ProcessOrder_WhenTotalAmountIsMinimallyPositive_ReturnsTrue()
        {
            var (_, _, processor) = CreateProcessor();
            var order = ValidOrder(amount: 0.01m);

            var result = processor.ProcessOrder(order);

            Assert.True(result);
        }
    }
}