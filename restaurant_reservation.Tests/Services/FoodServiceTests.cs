using Microsoft.Extensions.Caching.Distributed;
using Moq;
using restaurant_reservation.Data.Abstract;
using restaurant_reservation.Models;
using restaurant_reservation.Services.Concrete;
using restaurant_reservation_api.Dto;

namespace restaurant_reservation.Tests.Services;

public class FoodServiceTests
{
    private readonly Mock<IFoodRepository> _foodRepositoryMock;
    private readonly Mock<IMenuRepository> _menuRepositoryMock;
    private readonly Mock<IDistributedCache> _distributedCacheMock;
    private readonly FoodService _service;

    public FoodServiceTests()
    {
        _foodRepositoryMock = new Mock<IFoodRepository>();
        _menuRepositoryMock = new Mock<IMenuRepository>();
        _distributedCacheMock = new Mock<IDistributedCache>();

        _service = new FoodService(
        _foodRepositoryMock.Object,
        _menuRepositoryMock.Object,
        _distributedCacheMock.Object);
    }

    [Fact]
    public void GetFoodById_Found_ReturnsFoodDto()
    {
        // Arrange
        var food = new Food { Id = 1, Name = "Pizza", Description = "Italian", Price = 15 };

        _foodRepositoryMock.Setup(r => r.GetById(1)).Returns(food);

        // Act
        var result = _service.GetFoodById(1);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(food.Name, result!.Name);
        Assert.Equal(food.Price, result.Price);
    }

    [Fact]
    public void GetFoodById_NotFound_ThrowsKeyNotFoundException()
    {
        // Arrange
        _foodRepositoryMock.Setup(r => r.GetById(It.IsAny<int>())).Throws(new KeyNotFoundException());

        // Act & Assert
        Assert.Throws<KeyNotFoundException>(() => _service.GetFoodById(1));
    }

    [Fact]
    public async Task CreateFoodAsync_ValidDto_CreatesAndReturnsFood()
    {
        // Arrange
        var foodDto = new FoodDto { Name = "Burger", Description = "American", Price = 12, MenuId = 1 };
        var menu = new Menu { Id = 1, Name = "Main" };

        _menuRepositoryMock.Setup(r => r.GetById(1)).Returns(menu);

        // Act
        var result = await _service.CreateFoodAsync(foodDto);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(foodDto.Name, result.Name);
        _foodRepositoryMock.Verify(r => r.Add(It.Is<Food>(f => f.Name == foodDto.Name && f.Price == foodDto.Price && f.Menu == menu)), Times.Once);
    }

    [Fact]
    public async Task UpdateFoodAsync_NotFound_ThrowsKeyNotFoundException()
    {
        // Arrange
        _foodRepositoryMock.Setup(r => r.GetById(It.IsAny<int>())).Throws(new KeyNotFoundException());
        var foodDto = new FoodDto { Name = "Updated", Description = "Desc", Price = 10, MenuId = 1 };

        // Act & Assert
        await Assert.ThrowsAsync<KeyNotFoundException>(() => _service.UpdateFoodAsync(1, foodDto));
        _foodRepositoryMock.Verify(r => r.Update(It.IsAny<Food>()), Times.Never);
    }

    [Fact]
    public async Task UpdateFoodAsync_ValidData_UpdatesFood()
    {
        // Arrange
        var existing = new Food { Id = 1, Name = "Old", Description = "Old Desc", Price = 5, MenuId = 1 };
        var foodDto = new FoodDto { Name = "New", Description = "New Desc", Price = 10, MenuId = 2 };
        var menu = new Menu { Id = 2, Name = "Desserts" };

        _foodRepositoryMock.Setup(r => r.GetById(1)).Returns(existing);
        _menuRepositoryMock.Setup(r => r.GetById(2)).Returns(menu);

        // Act
        await _service.UpdateFoodAsync(1, foodDto);

        // Assert
        Assert.Equal(1, existing.Id);
        Assert.Equal("New", existing.Name);
        Assert.Equal(10, existing.Price);
        Assert.Equal(menu, existing.Menu);
        _foodRepositoryMock.Verify(r => r.Update(existing), Times.Once);
    }

    [Fact]
    public async Task DeleteFoodAsync_CallsRepository()
    {
        // Act
        await _service.DeleteFoodAsync(1);

        // Assert
        _foodRepositoryMock.Verify(r => r.Delete(1), Times.Once);
    }
}
