using System.Globalization;
using System.Text.Json;
using MeijerProductionApi.Models;
using Microsoft.AspNetCore.Mvc;

namespace MeijerProductionApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ProductsController : ControllerBase
    {
        private readonly IWebHostEnvironment _environment;
        private readonly ILogger<ProductsController> _logger;

        public ProductsController(
            IWebHostEnvironment environment,
            ILogger<ProductsController> logger)
        {
            _environment = environment;
            _logger = logger;
        }

        [HttpGet]
        public ActionResult GetProducts()
        {
            var products = LoadProducts();

            var summaries = products.Select(product => new
            {
                product.Id,
                product.ImageUrl,
                product.Title,
                product.Summary
            });

            return Ok(summaries);
        }

        [HttpGet("{id:int}")]
        public ActionResult<Product> GetProduct(int id)
        {
            var product = LoadProducts()
                .FirstOrDefault(product => product.Id == id);

            if (product == null)
            {
                return NotFound(new
                {
                    Message = $"Product with id {id} was not found."
                });
            }

            return Ok(product);
        }

        [HttpGet("metrics")]
        public ActionResult GetMetrics()
        {
            var products = LoadProducts();

            var productsWithPrices = products
                .Select(product => new
                {
                    Product = product,
                    NumericPrice = ParsePrice(product.Price),
                    PriceUnit = GetPriceUnit(product.Price)
                })
                .ToList();

            var mostExpensive = productsWithPrices
                .OrderByDescending(item => item.NumericPrice)
                .First();

            var leastExpensive = productsWithPrices
                .OrderBy(item => item.NumericPrice)
                .First();

            var metrics = new
            {
                TotalProducts = products.Count,
                AveragePrice = Math.Round(
                    productsWithPrices.Average(item => item.NumericPrice), 2),
                MostExpensive = new
                {
                    mostExpensive.Product.Id,
                    mostExpensive.Product.Title,
                    mostExpensive.Product.Price
                },
                LeastExpensive = new
                {
                    leastExpensive.Product.Id,
                    leastExpensive.Product.Title,
                    leastExpensive.Product.Price
                },
                ByPriceUnit = productsWithPrices
                    .GroupBy(item => item.PriceUnit)
                    .ToDictionary(group => group.Key, group => group.Count())
            };

            return Ok(metrics);
        }

        private List<Product> LoadProducts()
        {
            try
            {
                var filePath = Path.Combine(
                    _environment.ContentRootPath,
                    "Data",
                    "product-details.json");

                var json = System.IO.File.ReadAllText(filePath);

                return JsonSerializer.Deserialize<List<Product>>(
                    json,
                    new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    }) ?? new List<Product>();
            }
            catch (Exception exception)
            {
                _logger.LogError(
                    exception,
                    "An error occurred while loading product data.");

                return new List<Product>();
            }
        }

        private static decimal ParsePrice(string price)
        {
            var numberText = price
                .Replace("$", string.Empty)
                .Split('/')[0];

            return decimal.TryParse(
                numberText,
                NumberStyles.Number,
                CultureInfo.InvariantCulture,
                out var value)
                ? value
                : 0;
        }

        private static string GetPriceUnit(string price)
        {
            var slashPosition = price.IndexOf('/');

            return slashPosition >= 0
                ? price[slashPosition..]
                : "unknown";
        }
    }
}