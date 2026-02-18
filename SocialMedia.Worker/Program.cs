using Quartz;
using SocialMedia.Infrastructure.Persistence;
using SocialMedia.Infrastructure.Repositories;
using SocialMedia.Domain.Interfaces;
using SocialMedia.Worker.Jobs;
using Microsoft.EntityFrameworkCore;

var builder = Host.CreateApplicationBuilder(args);

// Add Infrastructure
builder.Services.AddDbContext<SocialMediaDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped<IPostRepository, PostRepository>();
builder.Services.AddScoped<IUserRepository, UserRepository>(); // Needed if we used it, but added for completeness

// Add Quartz
builder.Services.AddQuartz(q =>
{
    // Define the Job
    var jobKey = new JobKey("RecommendationJob");
    q.AddJob<RecommendationJob>(opts => opts.WithIdentity(jobKey));

    // Create 5 Triggers with different identities
    for (int i = 1; i <= 5; i++)
    {
        q.AddTrigger(opts => opts
            .ForJob(jobKey)
            .WithIdentity($"Trigger_{i}")
            .StartAt(DateTimeOffset.Now.AddSeconds(i * 5)) // Stagger by 5 seconds
            .WithSimpleSchedule(x => x
                .WithIntervalInSeconds(30)
                .RepeatForever()));
    }
});

builder.Services.AddQuartzHostedService(q => q.WaitForJobsToComplete = true);

var host = builder.Build();
host.Run();
