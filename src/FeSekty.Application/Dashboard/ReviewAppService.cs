using System;
using System.Linq;
using System.Threading.Tasks;
using FeSekty.Permissions;
using FeSekty.Reviews;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Identity;

namespace FeSekty.Dashboard;

[Authorize(FeSektyPermissions.Reviews.Default)]
public class ReviewAppService : FeSektyAppService, IReviewAppService
{
    private readonly IRepository<Review, Guid> _reviews;
    private readonly IRepository<IdentityUser, Guid> _users;

    public ReviewAppService(IRepository<Review, Guid> reviews, IRepository<IdentityUser, Guid> users)
    {
        _reviews = reviews;
        _users = users;
    }

    public async Task<PagedResultDto<ReviewDto>> GetListAsync(ReviewListInput input)
    {
        var query = await CreateQueryAsync();

        switch (input.Status?.Trim().ToLowerInvariant())
        {
            case "driver":
                query = query.Where(x => x.TargetRole == ReviewTargetRole.Driver);
                break;
            case "rider":
                query = query.Where(x => x.TargetRole == ReviewTargetRole.Rider);
                break;
            case "5":
            case "4":
            case "3":
            case "2":
            case "1":
                var stars = int.Parse(input.Status.Trim());
                query = query.Where(x => x.Stars == stars);
                break;
            case "low":
                query = query.Where(x => x.Stars <= 2);
                break;
            case "flagged":
                query = query.Where(x => x.IsFlagged);
                break;
        }

        if (!string.IsNullOrWhiteSpace(input.Filter))
        {
            var f = input.Filter.Trim();
            query = query.Where(x => x.Comment!.Contains(f) || x.ReviewerName!.Contains(f) || x.TargetName!.Contains(f));
        }

        var total = await AsyncExecuter.CountAsync(query);
        query = (input.Sorting ?? string.Empty).Trim().ToLowerInvariant() switch
        {
            "creationtime asc" or "creationtime" => query.OrderBy(x => x.CreationTime),
            "stars desc" => query.OrderByDescending(x => x.Stars).ThenByDescending(x => x.CreationTime),
            "stars asc" or "stars" => query.OrderBy(x => x.Stars).ThenByDescending(x => x.CreationTime),
            _ => query.OrderByDescending(x => x.CreationTime)
        };

        var items = await AsyncExecuter.ToListAsync(query
            .Skip(input.SkipCount)
            .Take(input.MaxResultCount));

        return new PagedResultDto<ReviewDto>(total, items);
    }

    public async Task<ReviewStatsDto> GetStatsAsync()
    {
        var query = await _reviews.GetQueryableAsync();
        var counts = await AsyncExecuter.ToListAsync(query
            .GroupBy(x => x.Stars)
            .Select(g => new { Stars = g.Key, Count = g.Count() }));
        var flagged = await AsyncExecuter.CountAsync(query.Where(x => x.IsFlagged));

        var total = counts.Sum(c => c.Count);
        var result = new ReviewStatsDto
        {
            Total = total,
            Flagged = flagged,
            Average = total == 0 ? 0 : Math.Round((double)counts.Sum(c => c.Stars * c.Count) / total, 1)
        };
        for (var s = ReviewConsts.MinStars; s <= ReviewConsts.MaxStars; s++)
        {
            result.Distribution[s] = counts.FirstOrDefault(c => c.Stars == s)?.Count ?? 0;
        }

        return result;
    }

    [Authorize(FeSektyPermissions.Reviews.Manage)]
    public async Task FlagAsync(Guid id)
    {
        var review = await _reviews.GetAsync(id);
        review.Flag();
        await _reviews.UpdateAsync(review);
    }

    [Authorize(FeSektyPermissions.Reviews.Manage)]
    public async Task UnflagAsync(Guid id)
    {
        var review = await _reviews.GetAsync(id);
        review.Unflag();
        await _reviews.UpdateAsync(review);
    }

    private async Task<IQueryable<ReviewDto>> CreateQueryAsync()
    {
        var reviews = await _reviews.GetQueryableAsync();
        var users = await _users.GetQueryableAsync();

        return from r in reviews
            join u in users on r.ReviewerUserId equals u.Id
            join t in users on r.TargetUserId equals t.Id
            select new ReviewDto
            {
                Id = r.Id,
                RideId = r.RideId,
                ReviewerUserId = r.ReviewerUserId,
                ReviewerName = u.Name != null && u.Name != "" ? u.Name + " " + u.Surname : u.UserName,
                TargetUserId = r.TargetUserId,
                TargetName = t.Name != null && t.Name != "" ? t.Name + " " + t.Surname : t.UserName,
                TargetRole = r.TargetRole,
                Stars = r.Stars,
                Comment = r.Comment,
                IsFlagged = r.IsFlagged,
                CreationTime = r.CreationTime
            };
    }
}
