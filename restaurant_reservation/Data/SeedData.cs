using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using restaurant_reservation.Models;

namespace restaurant_reservation_api.Data
{
    public static class SeedData
    {
        public static async Task InitializeAsync(
            RestaurantContext context,
            UserManager<AppUser> userManager,
            string adminEmail,
            string adminPassword)
        {
            if (!await context.Tables.AnyAsync())
            {
                context.Tables.AddRange(
                    new Table { Number = 1, Seats = 2 },
                    new Table { Number = 2, Seats = 2 },
                    new Table { Number = 3, Seats = 4 },
                    new Table { Number = 4, Seats = 4 },
                    new Table { Number = 5, Seats = 6 },
                    new Table { Number = 6, Seats = 10 });
            }

            if (!await context.Menus.AnyAsync())
            {
                context.Menus.AddRange(
                    new Menu
                    {
                        Name = "Classic Menu",
                        Description = "Traditional meals and drinks.",
                        Foods =
                        {
                            new Food { Name = "Cheeseburger", Description = "Beef patty with cheese", Calories = 650, Price = 75, ContainsGluten = true },
                            new Food { Name = "Mozzarella Sticks", Description = "Fried cheese sticks", Calories = 400, Price = 45, ContainsGluten = true }
                        },
                        Drinks =
                        {
                            new Drink { Name = "Iced Coffee", Description = "Cold brewed coffee with milk", Calories = 120, Price = 22, ContainsCaffeine = true, ContainsSugar = true },
                            new Drink { Name = "Ayran", Description = "Traditional Turkish yogurt-based drink", Calories = 90, Price = 20 }
                        }
                    },
                    new Menu
                    {
                        Name = "Vegan Delight",
                        Description = "100% plant-based meals and drinks.",
                        Foods =
                        {
                            new Food { Name = "Quinoa Salad", Description = "Fresh greens with quinoa, avocado, and lemon dressing", Calories = 320, Price = 65, IsVegan = true },
                            new Food { Name = "Lentil Soup", Description = "Hearty lentil soup with spices and herbs", Calories = 290, Price = 40, IsVegan = true }
                        },
                        Drinks =
                        {
                            new Drink { Name = "Fresh Orange Juice", Description = "100% pure orange juice with no added sugar", Calories = 110, Price = 25 },
                            new Drink { Name = "Herbal Tea", Description = "Caffeine-free calming chamomile tea", Calories = 5, Price = 20 }
                        }
                    });
            }

            await context.SaveChangesAsync();

            if ((await userManager.GetUsersInRoleAsync("Admin")).Count == 0)
            {
                var admin = new AppUser
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    FirstName = "Demo",
                    LastName = "Admin",
                    PhoneNumber = "5550000000"
                };

                ThrowIfFailed(await userManager.CreateAsync(admin, adminPassword));
                ThrowIfFailed(await userManager.AddToRoleAsync(admin, "Admin"));
            }
        }

        private static void ThrowIfFailed(IdentityResult result)
        {
            if (!result.Succeeded)
            {
                throw new InvalidOperationException(
                    "Demo admin could not be created: " + string.Join(" ", result.Errors.Select(e => e.Description)));
            }
        }
    }
}
