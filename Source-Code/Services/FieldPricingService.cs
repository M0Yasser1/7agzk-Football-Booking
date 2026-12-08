using Microsoft.Extensions.Options;
using Project_MVC.Models;

namespace Project_MVC.Services
{
    /// <summary>
    /// Default hourly prices per field type, from the "FieldPricing" section of appsettings.json.
    /// The real price of a field is <see cref="Field.Price"/>, which the admin edits on the field form.
    /// These defaults are only used to pre-fill the price of a new field and to fill the price
    /// of existing fields once, after the database upgrade that added the Price column.
    /// </summary>
    public class FieldPricingService
    {
        private readonly Dictionary<string, double> _defaults;

        public FieldPricingService(IOptions<Dictionary<string, double>> options)
        {
            _defaults = new Dictionary<string, double>(options.Value, StringComparer.OrdinalIgnoreCase);

            foreach (var type in FieldTypes.All)
            {
                if (!_defaults.TryGetValue(type, out var price) || price <= 0)
                    throw new InvalidOperationException(
                        $"appsettings.json → FieldPricing is missing a positive default price for \"{type}\".");
            }
        }

        public double GetDefaultPrice(string fieldType) =>
            _defaults.TryGetValue(fieldType, out var price) ? price : _defaults[FieldTypes.FiveASide];

        public IReadOnlyDictionary<string, double> Defaults =>
            FieldTypes.All.ToDictionary(t => t, t => _defaults[t]);
    }
}
