using System;
using System.Collections.Generic;
using System.Linq;

namespace SpaceMeteorDodge.Models
{
    public static class FruitFactory
    {
        private static readonly Random random = new();

        public static List<FruitType> GetFruits()
        {
            return new List<FruitType>
            {
                new FruitType { Name = "Blue Meteor", Image = "meteor.png", RottenImage = "meteor.png", Point = -2, Speed = 10.8, SpawnProbability = 0.16, IsGolden = false, IsRotten = true },
                new FruitType { Name = "Iron Asteroid", Image = "asteroid.png", RottenImage = "asteroid.png", Point = -3, Speed = 11.6, SpawnProbability = 0.14, IsGolden = false, IsRotten = true },
                new FruitType { Name = "Fire Comet", Image = "comet.png", RottenImage = "comet.png", Point = -4, Speed = 12.6, SpawnProbability = 0.10, IsGolden = false, IsRotten = true },

                new FruitType { Name = "Energy Crystal", Image = "energy_crystal.png", RottenImage = "energy_crystal.png", Point = 2, Speed = 10.5, SpawnProbability = 0.34, IsGolden = false, IsRotten = false },
                new FruitType { Name = "Plasma Cell", Image = "energy_crystal.png", RottenImage = "energy_crystal.png", Point = 3, Speed = 11.2, SpawnProbability = 0.20, IsGolden = false, IsRotten = false },
                new FruitType { Name = "Warp Core", Image = "warp_core.png", RottenImage = "warp_core.png", Point = 8, Speed = 14.0, SpawnProbability = 0.06, IsGolden = true, IsRotten = false }
            };
        }

        public static FruitType GetRandomFruit()
        {
            var fruits = GetFruits();
            var totalWeight = fruits.Sum(f => f.SpawnProbability);
            var choice = random.NextDouble() * totalWeight;

            double cumulative = 0.0;
            foreach (var fruit in fruits)
            {
                cumulative += fruit.SpawnProbability;
                if (choice <= cumulative)
                {
                    return fruit;
                }
            }

            return fruits.First();
        }
    }
}
