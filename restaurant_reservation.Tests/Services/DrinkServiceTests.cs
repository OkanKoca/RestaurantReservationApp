using Microsoft.Extensions.Caching.Distributed;
using Moq;
using restaurant_reservation.Data.Abstract;
using restaurant_reservation.Models;
using restaurant_reservation.Services.Concrete;
using restaurant_reservation_api.Dto;

namespace restaurant_reservation.Tests.Services;

public class DrinkServiceTests
{
    private readonly Mock<IDrinkRepository> _drinkRepositoryMock;
    private readonly Mock<IMenuRepository> _menuRepositoryMock;
    private readonly Mock<IDistributedCache> _distributedCacheMock;
    private readonly DrinkService _service;

    public DrinkServiceTests()
    {
        _drinkRepositoryMock = new Mock<IDrinkRepository>();
        _menuRepositoryMock = new Mock<IMenuRepository>();
        _distributedCacheMock = new Mock<IDistributedCache>();

        _service = new DrinkService(
            _drinkRepositoryMock.Object,
            _menuRepositoryMock.Object,
            _distributedCacheMock.Object);
    }

    [Fact]
    public void GetDrinkById_Found_ReturnsDrinkDto()
    {
        // Arrange
        var drink = new Drink { Id = 1, Name = "Cola", Description = "Soft drink", Price = 3 };

        _drinkRepositoryMock.Setup(r => r.GetById(1)).Returns(drink);

        // Act
        var result = _service.GetDrinkById(1);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(drink.Name, result!.Name);
        Assert.Equal(drink.Price, result.Price);
    }

    [Fact]
    public void GetDrinkById_NotFound_ThrowsKeyNotFoundException()
    {
        // Arrange
        _drinkRepositoryMock.Setup(r => r.GetById(It.IsAny<int>())).Throws(new KeyNotFoundException());

        // Act & Assert
        Assert.Throws<KeyNotFoundException>(() => _service.GetDrinkById(1));
    }

    [Fact]
    public async Task CreateDrinkAsync_ValidDto_CreatesAndReturnsDrink()
    {
        // Arrange
        var drinkDto = new DrinkDto { Name = "Lemonade", Description = "Fresh", Price = 5, MenuId = 1 };
        var menu = new Menu { Id = 1, Name = "Beverages" };

        _menuRepositoryMock.Setup(r => r.GetById(1)).Returns(menu);

        // Act
        var result = await _service.CreateDrinkAsync(drinkDto);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(drinkDto.Name, result.Name);
        _drinkRepositoryMock.Verify(r => r.Add(It.Is<Drink>(d => d.Name == drinkDto.Name && d.Price == drinkDto.Price && d.Menu == menu)), Times.Once);
    }

    [Fact]
    public async Task UpdateDrinkAsync_NotFound_ThrowsKeyNotFoundException()
    {
        // Arrange
        _drinkRepositoryMock.Setup(r => r.GetById(It.IsAny<int>())).Throws(new KeyNotFoundException());
        var drinkDto = new DrinkDto { Name = "Updated", Description = "Desc", Price = 10, MenuId = 1 };

        // Act & Assert
        await Assert.ThrowsAsync<KeyNotFoundException>(() => _service.UpdateDrinkAsync(1, drinkDto));
        _drinkRepositoryMock.Verify(r => r.Update(It.IsAny<Drink>()), Times.Never);
    }

    [Fact]
    public async Task UpdateDrinkAsync_ValidData_UpdatesDrink()
    {
        // Arrange
        var existing = new Drink { Id = 1, Name = "Old", Description = "Old Desc", Price = 5, MenuId = 1 };
        var drinkDto = new DrinkDto { Name = "New", Description = "New Desc", Price = 10, MenuId = 2 };
        var menu = new Menu { Id = 2, Name = "Hot Drinks" };

        _drinkRepositoryMock.Setup(r => r.GetById(1)).Returns(existing);
        _menuRepositoryMock.Setup(r => r.GetById(2)).Returns(menu);

        // Act
        await _service.UpdateDrinkAsync(1, drinkDto);

        // Assert
        Assert.Equal(1, existing.Id);
        Assert.Equal("New", existing.Name);
        Assert.Equal(10, existing.Price);
        Assert.Equal(menu, existing.Menu);
        _drinkRepositoryMock.Verify(r => r.Update(existing), Times.Once);
    }

    [Fact]
    public async Task DeleteDrinkAsync_CallsRepository()
    {
        // Act
        await _service.DeleteDrinkAsync(1);

        // Assert
        _drinkRepositoryMock.Verify(r => r.Delete(1), Times.Once);
    }
}
