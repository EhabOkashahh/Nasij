using System.Linq.Expressions;

namespace NasijGradProject.Domain.Contracts;

public interface IBackgroundJobs
{
    string Enqueue<T>(Expression<Action<T>> methodCall);
}
