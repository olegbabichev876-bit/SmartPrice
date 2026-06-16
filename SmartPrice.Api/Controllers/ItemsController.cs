using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartPrice.Api.Application.Services;
using SmartPrice.Api.Domain.Entities;
using SmartPrice.Api.Domain.Enums;
using SmartPrice.Api.Infrastructure.Kafka;
using SmartPrice.Api.Infrastructure.Persistence;

namespace SmartPrice.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class ItemsController(
    AppDbContext db,
    KafkaProducer kafka,
    ProductMatchingService matching) : ControllerBase
{
    // GET /api/items
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var items = await db.TrackedItems
            .Where(x => x.IsActive)
            .Select(x => new
            {
                x.Id, x.Title, x.Sub, x.Url, x.TargetPrice, x.ProductGroupId,
                store = x.Store.ToString().Replace("VekDvadtsetOdin", "21vek").ToLower(),
                x.CreatedAt,
                currentPrice = x.Snapshots
                    .OrderByDescending(s => s.RecordedAt)
                    .Select(s => (decimal?)s.Price)
                    .FirstOrDefault()
            })
            .ToListAsync();

        return Ok(items);
    }

    // GET /api/items/{id}/history?days=90
    [HttpGet("{id:int}/history")]
    public async Task<IActionResult> GetHistory(int id, [FromQuery] int days = 90)
    {
        var cutoff = DateTime.UtcNow.AddDays(-days);
        var snapshots = await db.PriceSnapshots
            .Where(s => s.TrackedItemId == id && s.RecordedAt >= cutoff)
            .OrderBy(s => s.RecordedAt)
            .Select(s => new { t = ((DateTimeOffset)s.RecordedAt).ToUnixTimeMilliseconds(), s.Price })
            .ToListAsync();

        return Ok(snapshots);
    }

    // POST /api/items
    // Saves the item, then auto-discovers the same product on the other store and tracks it too.
    [HttpPost]
    public async Task<IActionResult> Add([FromBody] AddItemRequest req)
    {
        var store = req.Url switch
        {
            var u when u.Contains("21vek")   => StoreType.VekDvadtsetOdin,
            var u when u.Contains("onliner") => StoreType.Onliner,
            _                                => StoreType.Onliner
        };

        var groupId = Guid.NewGuid();
        var original = CreateItem(req.Url, store, req.Title, req.Sub, req.TargetPrice, groupId);

        db.TrackedItems.Add(original);
        await db.SaveChangesAsync();
        await DispatchParseRequest(original);

        // Find the same product on the complementary store (5-second budget per search)
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var matchUrl = store == StoreType.VekDvadtsetOdin
            ? await matching.FindOnOnlinerAsync(req.Title, cts.Token)
            : await matching.FindOn21vekAsync(req.Title, cts.Token);

        TrackedItem? linked = null;
        if (matchUrl is not null)
        {
            var matchStore = matchUrl.Contains("21vek") ? StoreType.VekDvadtsetOdin : StoreType.Onliner;
            linked = CreateItem(matchUrl, matchStore, req.Title, req.Sub, req.TargetPrice, groupId);
            db.TrackedItems.Add(linked);
            await db.SaveChangesAsync();
            await DispatchParseRequest(linked);
        }

        return CreatedAtAction(nameof(GetAll), new { id = original.Id }, new
        {
            original = original.Id,
            linked   = linked?.Id,
            groupId
        });
    }

    // DELETE /api/items/{id}
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Remove(int id)
    {
        var item = await db.TrackedItems.FindAsync(id);
        if (item is null) return NotFound();
        item.IsActive = false;
        await db.SaveChangesAsync();
        return NoContent();
    }

    private static TrackedItem CreateItem(
        string url, StoreType store, string title, string? sub, decimal targetPrice, Guid groupId) =>
        new()
        {
            Store          = store,
            Title          = title,
            Sub            = sub ?? string.Empty,
            Url            = url,
            TargetPrice    = targetPrice,
            ProductGroupId = groupId
        };

    private async Task DispatchParseRequest(TrackedItem item)
    {
        var storeName = item.Store switch
        {
            StoreType.VekDvadtsetOdin => "21vek",
            StoreType.Onliner         => "onliner",
            _                         => item.Store.ToString().ToLower()
        };

        await kafka.PublishAsync(
            KafkaTopics.ParseRequests,
            item.Id.ToString(),
            new ParseRequest(item.Id, item.Url, storeName));
    }
}

public record AddItemRequest(string Url, string Title, string? Sub, decimal TargetPrice);
