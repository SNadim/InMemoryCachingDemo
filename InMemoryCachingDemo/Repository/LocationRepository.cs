using InMemoryCachingDemo.Data;
using InMemoryCachingDemo.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace InMemoryCachingDemo.Repository;

public class LocationRepository
{
    // ApplicationDbContext instance for interacting with the database.
    private readonly ApplicationDbContext _context;

    // IMemoryCache instance for implementing in-memory caching.
    private readonly IMemoryCache _cache;

    // Cache expiration durations.
    private readonly int _CacheAbsoluteDurationMinutes;
    private readonly int _CacheSlidingDurationMinutes;

    // Configuration for reading settings from appsettings.json.
    private readonly IConfiguration _configuration;

    // Constructor to initialize the ApplicationDbContext and IMemoryCache via DI.

    public LocationRepository(ApplicationDbContext context, IMemoryCache cache, IConfiguration configuration)
    {
        _context = context;
        _cache = cache;
        _configuration = configuration;
        // Read the cache expiration durations with default fallbacks.
        _CacheAbsoluteDurationMinutes =
            _configuration.GetValue<int?>("CacheSettings:CacheAbsoluteDurationMinutes") ?? 30;
        _CacheSlidingDurationMinutes = _configuration.GetValue<int?>("CacheSettings:CacheSlidingDurationMinutes") ?? 30;
    }

    // 1. Manual Eviction for Countries
    public async Task<List<Country>> GetCountriesAsync()
    {
        var cacheKey = "Countries";
        if (!_cache.TryGetValue(cacheKey, out List<Country>? countries))
        {
            // Set cache entry options with high priority.
            var cacheEntryOptions = new MemoryCacheEntryOptions()
                .SetPriority(CacheItemPriority.High); // Countries are considered critical data.

            // Cache the countries without explicit expiration.
            _cache.Set(cacheKey, countries, cacheEntryOptions);
        }

        return countries ?? new List<Country>();
    }

    // Method to remove countries from the cache manually
    public void RemoveCountriesFromCache()
    {
        var cacheKey = "Countries";
        _cache.Remove(cacheKey);
    }

// Adds a new country to the database and clears the corresponding cache.
    public async Task AddCountry(Country country)
    {
        _context.Countries.Add(country);
        await _context.SaveChangesAsync();
        // Clear cache so that subsequent reads get fresh data.
        RemoveCountriesFromCache();
    }

    // Update a Country and then clear the cache
    public async Task UpdateCountry(Country updatedCountry)
    {
        _context.Countries.Update(updatedCountry);
        await _context.SaveChangesAsync();
        
        // Clear cache after update.
        RemoveCountriesFromCache();
    }

    // Retrieves states for a given country with sliding expiration caching.
    public async Task<List<State>> GetStatesAsync(int countryId)
    {
        string cacheKey = $"States_{countryId}";
        if (!_cache.TryGetValue(cacheKey, out List<State>? states))
        {
            states = await _context.States
                .Where(s => s.CountryId == countryId)
                .AsNoTracking()
                .ToListAsync();
            // Set cache entry options with sliding expiration.
            var cacheEntryOptions = new MemoryCacheEntryOptions()
                .SetSlidingExpiration(TimeSpan.FromMinutes(_CacheSlidingDurationMinutes))
                .SetPriority(CacheItemPriority.Normal);
            _cache.Set(cacheKey, states, cacheEntryOptions);
        }

        return states ?? new List<State>();
    }

    // Retrieves cities for a given state with absolute expiration caching.
    public async Task<List<City>> GetCitiesAsync(int stateId)
    {
        string cacheKey = $"Cities_{stateId}";
        if (!_cache.TryGetValue(cacheKey, out List<City>? cities))	
        {
            // Fetch cities from the database for the specified state.
            cities = await _context.Cities.Where(c => c.StateId == stateId)
                .AsNoTracking().ToListAsync();
            // Set cache entry options with absolute expiration.
            var cacheEntryOptions = new MemoryCacheEntryOptions()
                .SetAbsoluteExpiration(TimeSpan.FromMinutes(_CacheAbsoluteDurationMinutes))
                .SetPriority(CacheItemPriority.Low);
            _cache.Set(cacheKey, cities, cacheEntryOptions);
        }
        return cities ?? new List<City>();
    }
}