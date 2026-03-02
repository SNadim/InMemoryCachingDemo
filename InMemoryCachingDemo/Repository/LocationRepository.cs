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
    
    // Cache expiration time set to 30 minutes.
    private readonly TimeSpan _cacheExpiration = TimeSpan.FromMinutes(30);
    
    // Constructor to initialize the ApplicationDbContext and IMemoryCache via DI.
    
    public LocationRepository(ApplicationDbContext context, IMemoryCache cache)
    {
        _context = context;
        _cache = cache;
    }
    
    // Countries: Manual eviction + High Priority
    public async Task<List<Country>> GetCountriesAsync()
    {
        var cacheKey = "Countries";
        if (!_cache.TryGetValue(cacheKey, out List<Country>? countries))
        {
            countries = await _context.Countries.AsNoTracking().ToListAsync();
            // Set high priority and no expiration
            var cacheEntryOptions = new MemoryCacheEntryOptions()
                .SetPriority(CacheItemPriority.High);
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
    
    // Add a Country and then clear the cache
    public async Task AddCountry(Country country)
    {
        _context.Countries.Add(country);
        await _context.SaveChangesAsync();
        RemoveCountriesFromCache();
    }
    
    // Update a Country and then clear the cache
    public async Task UpdateCountry(Country updatedCountry)
    {
        _context.Countries.Update(updatedCountry);
        await _context.SaveChangesAsync();
        RemoveCountriesFromCache();
    }
    
    // States: Sliding expiration + Normal priority
    public async Task<List<State>> GetStatesAsync(int countryId)
    {
        string cacheKey = $"States_{countryId}";
        if (!_cache.TryGetValue(cacheKey, out List<State>? states))
        {
            states = await _context.States
                .Where(s => s.CountryId == countryId)
                .AsNoTracking()
                .ToListAsync();
            // Configure sliding expiration
            var cacheEntryOptions = new MemoryCacheEntryOptions()
                .SetSlidingExpiration(TimeSpan.FromSeconds(30))
                .SetPriority(CacheItemPriority.Normal);
            _cache.Set(cacheKey, states, cacheEntryOptions);
        }
        return states ?? new List<State>();
    }

    // Cities: Absolute expiration + Low priority
    public async Task<List<City>> GetCitiesAsync(int stateId)
    {
        string cacheKey = $"Cities_{stateId}";
        if (!_cache.TryGetValue(cacheKey, out List<City>? cities))
        {
            cities = await _context.Cities
                .Where(c => c.StateId == stateId)
                .AsNoTracking()
                .ToListAsync();
            // Configure absolute expiration
            var cacheEntryOptions = new MemoryCacheEntryOptions()
                .SetAbsoluteExpiration(TimeSpan.FromSeconds(30))
                .SetPriority(CacheItemPriority.Low);
            
            _cache.Set(cacheKey, cities, cacheEntryOptions);
        }
        return cities ?? new List<City>();
    }
            
}