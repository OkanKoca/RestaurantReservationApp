using Microsoft.Extensions.Caching.Distributed;
using restaurant_reservation.Data.Abstract;
using restaurant_reservation.Models;
using restaurant_reservation.Services.Abstract;
using restaurant_reservation_api.Dto;
using restaurant_reservation_api.Mapping;
using System.Text.Json;

namespace restaurant_reservation.Services.Concrete
{
    public class DrinkService : IDrinkService
    {
        private readonly IDrinkRepository _drinkRepository;
        private readonly IMenuRepository _menuRepository;
        private readonly IDistributedCache _distributedCache;

        private const string DrinksCacheKey = "drinks_list";

        public DrinkService(IDrinkRepository drinkRepository,IMenuRepository menuRepository,IDistributedCache distributedCache)
        {
            _drinkRepository = drinkRepository;
            _menuRepository = menuRepository;
            _distributedCache = distributedCache;
        }

        public async Task<List<DrinkDto>> GetAllDrinksAsync()
        {
            var cachedData = await _distributedCache.GetStringAsync(DrinksCacheKey);

            if (cachedData != null)
            {
                return JsonSerializer.Deserialize<List<DrinkDto>>(cachedData) ?? new List<DrinkDto>();
            }

            var drinkDtos = _drinkRepository.Drinks()
                .AsEnumerable()
                .Select(drink => drink.ToDto())
                .ToList();

            await _distributedCache.SetStringAsync(DrinksCacheKey,
                JsonSerializer.Serialize(drinkDtos),
                new DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(6)
                });

            return drinkDtos;
        }

        public DrinkDto? GetDrinkById(int id)
        {
            var drink = _drinkRepository.GetById(id);
            if (drink == null)
            {
                return null;
            }

            return drink.ToDto();
        }

        public async Task<DrinkDto> CreateDrinkAsync(DrinkDto drinkDto)
        {
            var drink = new Drink();
            drinkDto.CopyTo(drink);
            drink.Menu = _menuRepository.GetById(drinkDto.MenuId);

            _drinkRepository.Add(drink);
            await _distributedCache.RemoveAsync(DrinksCacheKey);

            return drink.ToDto();
        }

        public async Task UpdateDrinkAsync(int id, DrinkDto drinkDto)
        {
            var drinkToUpdate = _drinkRepository.GetById(id);
            if (drinkToUpdate == null)
            {
                throw new KeyNotFoundException($"Drink with ID {id} not found.");
            }

            drinkDto.CopyTo(drinkToUpdate);
            drinkToUpdate.Menu = _menuRepository.GetById(drinkDto.MenuId) ?? null;

            _drinkRepository.Update(drinkToUpdate);
            await _distributedCache.RemoveAsync(DrinksCacheKey);
        }

        public async Task DeleteDrinkAsync(int id)
        {
            _drinkRepository.Delete(id);
            await _distributedCache.RemoveAsync(DrinksCacheKey);
        }
    }
}
