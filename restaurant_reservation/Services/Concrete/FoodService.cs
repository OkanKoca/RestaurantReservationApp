using Microsoft.Extensions.Caching.Distributed;
using restaurant_reservation.Data.Abstract;
using restaurant_reservation.Models;
using restaurant_reservation.Services.Abstract;
using restaurant_reservation_api.Dto;
using restaurant_reservation_api.Mapping;
using System.Text.Json;

namespace restaurant_reservation.Services.Concrete
{
    public class FoodService : IFoodService
    {
        private readonly IFoodRepository _foodRepository;
        private readonly IMenuRepository _menuRepository;
        private readonly IDistributedCache _distributedCache;

        private const string FoodsCacheKey = "foods_list";

        public FoodService(
            IFoodRepository foodRepository,
            IMenuRepository menuRepository,
            IDistributedCache distributedCache)
        {
            _foodRepository = foodRepository;
            _menuRepository = menuRepository;
            _distributedCache = distributedCache;
        }

        public async Task<List<FoodDto>> GetAllFoodsAsync()
        {
            var cachedData = await _distributedCache.GetStringAsync(FoodsCacheKey);

            if (cachedData != null)
            {
                return JsonSerializer.Deserialize<List<FoodDto>>(cachedData) ?? new List<FoodDto>();
            }

            var foodDtos = _foodRepository.Foods()
                .AsEnumerable()
                .Select(food => food.ToDto())
                .ToList();

            await _distributedCache.SetStringAsync(FoodsCacheKey,
                JsonSerializer.Serialize(foodDtos),
                new DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(6)
                });

            return foodDtos;
        }

        public FoodDto? GetFoodById(int id)
        {
            var food = _foodRepository.GetById(id);
            if (food == null)
            {
                return null;
            }

            return food.ToDto();
        }

        public async Task<FoodDto> CreateFoodAsync(FoodDto foodDto)
        {
            var food = new Food();
            foodDto.CopyTo(food);
            food.Menu = _menuRepository.GetById(foodDto.MenuId);

            _foodRepository.Add(food);
            await _distributedCache.RemoveAsync(FoodsCacheKey);

            return food.ToDto();
        }

        public async Task UpdateFoodAsync(int id, FoodDto foodDto)
        {
            var foodToUpdate = _foodRepository.GetById(id);
            if (foodToUpdate == null)
            {
                throw new KeyNotFoundException($"Food with ID {id} not found.");
            }

            foodDto.CopyTo(foodToUpdate);
            foodToUpdate.Menu = _menuRepository.GetById(foodDto.MenuId) ?? null;

            _foodRepository.Update(foodToUpdate);
            await _distributedCache.RemoveAsync(FoodsCacheKey);
        }

        public async Task DeleteFoodAsync(int id)
        {
            _foodRepository.Delete(id);
            await _distributedCache.RemoveAsync(FoodsCacheKey);
        }
    }
}
