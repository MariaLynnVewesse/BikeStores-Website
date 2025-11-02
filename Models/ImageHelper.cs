using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace BikeStores_Website.Models
{
    public static class ImageHelper
    {
        private static readonly Dictionary<string, string> _productImageMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            // Map product names to image files with .jpeg extension
            {"Electra Cruiser 1", "Electra_Cruiser1.jpeg"},
            {"Electra Cruiser", "Electra_Cruiser.jpeg"},
            {"Haro Bikes 1", "Haro_Bikes1.jpeg"},
            {"Haro Mountain Bike", "Haro_mountain_bike.jpeg"},
            {"Heler Bike 2", "Heler_bike2.jpeg"},
            {"Heller Bike 1", "Heller_bike1.jpeg"},
            {"Pure Cycles 1", "Pure_Cycles1.jpeg"},
            {"Pure Cycles 2", "Pure_Cycles2.jpeg"},
            {"Ritchey Bike 2", "Ritchey_bike2.jpeg"},
            {"Riychey Bike 1", "Riychey_bike1.jpeg"},
            {"Strider Balance Bike 1", "Strider_balance_bike1.jpeg"},
            {"Strider Sport Bike", "Strider_sport_bike.jpeg"},
            {"Sun Bicycles Retro", "Sun_bicycles_retro.jpeg"},
            {"Sun Bicycles 1", "Sun_Bicycles1.jpeg"},
            {"Surly Bike", "Surly_bike.jpeg"},
            {"Surly Preamble Bike", "Surly_preamble_bike.jpeg"},
            {"Trek Marlin Bike", "Trek_Marlin_bike.jpeg"},
            {"Trek Xcaliber Bike", "Trek_Xcaliber_bike.jpeg"},
            
            // Add fallbacks for common patterns
            {"Electra", "Electra_Cruiser.jpeg"},
            {"Haro", "Haro_Bikes1.jpeg"},
            {"Heller", "Heller_bike1.jpeg"},
            {"Pure Cycles", "Pure_Cycles1.jpeg"},
            {"Ritchey", "Ritchey_bike2.jpeg"},
            {"Strider", "Strider_balance_bike1.jpeg"},
            {"Sun", "Sun_Bicycles1.jpeg"},
            {"Surly", "Surly_bike.jpeg"},
            {"Trek", "Trek_Marlin_bike.jpeg"}
        };

        public static string GetProductImage(string productName)
        {
            if (string.IsNullOrEmpty(productName))
                return null; // Return null if no product name

            // Try exact match first
            if (_productImageMap.ContainsKey(productName))
                return _productImageMap[productName];

            // Try partial match
            foreach (var key in _productImageMap.Keys)
            {
                if (productName.IndexOf(key, StringComparison.OrdinalIgnoreCase) >= 0)
                    return _productImageMap[key];
            }

            return null; // Return null if no match found
        }

        public static string GetImagePath(string imageFileName)
        {
            if (string.IsNullOrEmpty(imageFileName))
                return ""; // Return empty string if no image file name

            return $"/Content/Bike-Images/{imageFileName}";
        }
    }
}