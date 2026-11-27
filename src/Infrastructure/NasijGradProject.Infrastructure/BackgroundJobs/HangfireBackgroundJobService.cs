using System.Linq.Expressions;
using Hangfire;
using NasijGradProject.Domain.Contracts;
namespace NasijGradProject.Infrastructure.BackgroundJobs;

public class HangfireBackgroundJobService : IBackgroundJobs
{
    public string Enqueue<T>(Expression<Action<T>> methodcall)
    {
        return BackgroundJob.Enqueue(methodcall);
    }
}