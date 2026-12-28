using restaurant_reservation_api.Dto;
using restaurant_reservation.Models;

namespace restaurant_reservation.Services.Abstract
{
    public interface IFoodService
    {
        Task<List<FoodDto>> GetAllFoodsAsync();
        FoodDto? GetFoodById(int id);
        Task<FoodDto> CreateFoodAsync(FoodDto foodDto);
        Task UpdateFoodAsync(int id, FoodDto foodDto);
        Task DeleteFoodAsync(int id);
    }
}
